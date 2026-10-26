using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Microphone capture plus offline Whisper ONNX speech recognition.</summary>
public class OfflineOnnxSpeech : MonoBehaviour, ISpeechToTextProvider
{
    public event Action<string> RecognizedText;
    public event Action<string> TranscriptReady;
    public event Action<string> StatusChanged;
    public bool IsRecording => clip != null && !busy;
    public bool IsProcessing => busy;

    [SerializeField] private TMP_Text resultText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button startButton;
    [SerializeField] private Button stopButton;
    [Tooltip("Preferred folder under StreamingAssets. Default: Models/whisper_typhoon_isan_v1.")]
    [SerializeField] private string modelFolder = "Models/whisper_typhoon_isan_v1";
    [SerializeField, Min(1)] private int maxRecordingSeconds = 10;
    [Tooltip("Normally off. Enable only while debugging captured audio.")]
    [SerializeField] private bool playPreviewAfterRecord;

    private WhisperOnnx engine;
    private AudioClip clip;
    private string device;
    private bool busy;
    private float startedAt;
    private int lastPosition;
    private int recordingRate;
    private int version;
    private CancellationTokenSource request;
    private Task<string> runningTask;
    private string currentStatus = string.Empty;

    /// <summary>Allows a runtime-built UI to provide its own result and status labels.</summary>
    public void Configure(TMP_Text transcriptLabel, TMP_Text statusLabel)
    {
        resultText = transcriptLabel;
        statusText = statusLabel;
        if (resultText != null && string.IsNullOrEmpty(resultText.text)) resultText.text = string.Empty;
        if (statusText != null && !string.IsNullOrEmpty(currentStatus)) statusText.text = currentStatus;
        RefreshButtons();
    }

    private async void Start()
    {
        SetStatus("กำลังโหลดโมเดลเสียงออฟไลน์...");
        RefreshButtons();
        string folder = ResolveModelFolder();
        try
        {
            WhisperOnnx loaded = await Task.Run(() => new WhisperOnnx(folder));
            if (this == null) { loaded.Dispose(); return; }
            engine = loaded;
            SetStatus(engine.ExportNotice + (Microphone.devices.Length == 0
                ? " — ไม่พบไมโครโฟน"
                : " — พร้อมรับเสียง"));
        }
        catch (Exception error)
        {
            if (this == null) return;
            Debug.LogError("Offline Whisper setup failed: " + error);
            SetStatus("โหลดโมเดลไม่สำเร็จ: " + error.Message);
        }
        RefreshButtons();
    }

    private string ResolveModelFolder()
    {
        if (string.IsNullOrWhiteSpace(modelFolder))
            throw new InvalidOperationException("ไม่ได้กำหนดโฟลเดอร์ Speech-to-Text model");
        return Path.Combine(Application.streamingAssetsPath, modelFolder);
    }

    public void StartRecording()
    {
        if (!isActiveAndEnabled || engine == null || busy || clip != null) return;
        if (Microphone.devices == null || Microphone.devices.Length == 0)
        {
            SetStatus("ไม่พบไมโครโฟน ตรวจสอบอุปกรณ์และสิทธิ์ไมโครโฟน");
            return;
        }

        try
        {
            device = Microphone.devices[0];
            Microphone.GetDeviceCaps(device, out int minFrequency, out int maxFrequency);
            // Many Windows microphones do not expose 16 kHz. Record at a supported native rate,
            // then resample the captured mono PCM to Whisper's required 16 kHz.
            recordingRate = maxFrequency > 0
                ? (maxFrequency >= 48000 ? 48000 : maxFrequency)
                : 44100;
            if (minFrequency > 0 && recordingRate < minFrequency) recordingRate = minFrequency;
            clip = Microphone.Start(device, false, maxRecordingSeconds, recordingRate);
            if (clip == null) throw new InvalidOperationException("Unity เปิดไมโครโฟนไม่ได้");
            recordingRate = clip.frequency;
            lastPosition = 0;
            startedAt = Time.realtimeSinceStartup;
            if (resultText != null) resultText.text = string.Empty;
            SetStatus("กำลังฟัง... กดปุ่มหยุดเมื่อพูดเสร็จ");
        }
        catch (Exception error)
        {
            ReleaseClip();
            Debug.LogException(error);
            SetStatus("เปิดไมโครโฟนไม่ได้: " + error.Message);
        }
        RefreshButtons();
    }

    private void Update()
    {
        if (clip == null || busy) return;
        int position = Microphone.GetPosition(device);
        if (position > 0) lastPosition = position;
        float elapsed = Time.realtimeSinceStartup - startedAt;
        if (lastPosition == 0 && elapsed > 3f)
        {
            ReleaseClip();
            SetStatus("ไมโครโฟนไม่ส่งเสียง ตรวจสอบอุปกรณ์และสิทธิ์ไมโครโฟน");
            RefreshButtons();
            return;
        }
        if (elapsed >= maxRecordingSeconds || (lastPosition > 0 && !Microphone.IsRecording(device)))
            StopRecording();
    }

    public async void StopRecording()
    {
        if (clip == null || busy) return;
        busy = true;
        int currentVersion = ++version;
        var cancellation = new CancellationTokenSource();
        request = cancellation;
        RefreshButtons();
        try
        {
            int position = Microphone.GetPosition(device);
            bool recording = Microphone.IsRecording(device);
            int frames = position > 0 ? position : lastPosition;
            if (!recording && Time.realtimeSinceStartup - startedAt >= maxRecordingSeconds)
                frames = clip.samples;
            frames = Mathf.Clamp(frames, 0, clip.samples);
            Microphone.End(device);
            if (frames < Mathf.Max(1, recordingRate / 4))
            {
                SetStatus("เสียงสั้นเกินไป กรุณาพูดใหม่");
                return;
            }

            int channels = clip.channels;
            var interleaved = new float[frames * channels];
            if (!clip.GetData(interleaved, 0))
                throw new InvalidOperationException("อ่านข้อมูลจากไมโครโฟนไม่ได้");
            var monoNative = new float[frames];
            double energy = 0;
            float peak = 0f;
            for (int i = 0; i < frames; i++)
            {
                float sum = 0f;
                for (int c = 0; c < channels; c++) sum += interleaved[i * channels + c];
                monoNative[i] = sum / channels;
                energy += monoNative[i] * monoNative[i];
                peak = Mathf.Max(peak, Mathf.Abs(monoNative[i]));
            }
            double rms = Math.Sqrt(energy / frames);
            Debug.LogFormat("Whisper audio capture: {0:F2}s, {1} Hz, RMS={2:F5}, peak={3:F5}",
                frames / (float)recordingRate, recordingRate, rms, peak);
            if (rms < 0.0001)
            {
                SetStatus("เสียงเบามากหรือไม่มีเสียง ลองตรวจสอบไมโครโฟน");
                return;
            }
            float[] mono16k = Resample(monoNative, recordingRate, 16000);
            ReleaseClip();
            if (playPreviewAfterRecord) PlayPreview(mono16k);

            SetStatus("กำลังประมวลผลเสียงบนเครื่อง...");
            WhisperOnnx currentEngine = engine;
            runningTask = Task.Run(() => currentEngine.Transcribe(mono16k, cancellation.Token), cancellation.Token);
            string text = await runningTask;
            if (this == null || !isActiveAndEnabled || currentVersion != version) return;
            Debug.Log("ข้อความจากโมเดล: [" + text + "]");
            if (resultText != null) resultText.text = text;
            if (text.Contains("[ตรวจพบคำซ้ำต่อเนื่อง]") || text.Contains("[ถึงขีดจำกัดข้อความ"))
            {
                SetStatus("โมเดลวนคำซ้ำหรือสร้างข้อความยาวผิดปกติ ลองพูดใหม่อีกครั้ง");
                return; // Never let incomplete/looping model output trigger a purchase.
            }
            RecognizedText?.Invoke(text);
            TranscriptReady?.Invoke(text);
            SetStatus(string.IsNullOrWhiteSpace(text) ? "ไม่พบข้อความ" : "ถอดเสียงเสร็จแล้ว");
        }
        catch (OperationCanceledException) { }
        catch (Exception error)
        {
            Debug.LogError("Offline Whisper inference failed: " + error);
            if (this != null && currentVersion == version)
                SetStatus("ถอดเสียงไม่สำเร็จ: " + error.Message);
        }
        finally
        {
            cancellation.Dispose();
            if (this != null)
            {
                request = null;
                ReleaseClip();
                busy = false;
                RefreshButtons();
            }
        }
    }

    private static float[] Resample(float[] input, int sourceRate, int targetRate)
    {
        if (sourceRate == targetRate) return input;
        int count = Mathf.Max(1, Mathf.RoundToInt(input.Length * targetRate / (float)sourceRate));
        var result = new float[count];
        float scale = sourceRate / (float)targetRate;
        for (int i = 0; i < count; i++)
        {
            float position = i * scale;
            int left = Mathf.Min((int)position, input.Length - 1);
            int right = Mathf.Min(left + 1, input.Length - 1);
            result[i] = Mathf.Lerp(input[left], input[right], position - left);
        }
        return result;
    }

    private void PlayPreview(float[] mono16k)
    {
        AudioClip preview = AudioClip.Create("WhisperDebugPreview", mono16k.Length, 1, 16000, false);
        preview.SetData(mono16k, 0);
        GameObject player = new GameObject("WhisperDebugPreview");
        AudioSource source = player.AddComponent<AudioSource>();
        source.spatialBlend = 0f;
        source.clip = preview;
        source.Play();
        Destroy(player, preview.length + 0.5f);
        Destroy(preview, preview.length + 0.5f);
    }

    private void ReleaseClip()
    {
        if (clip == null) return;
        if (!string.IsNullOrEmpty(device) && Microphone.IsRecording(device)) Microphone.End(device);
        Destroy(clip);
        clip = null;
        device = null;
    }

    private void SetStatus(string message)
    {
        currentStatus = message;
        if (statusText != null) statusText.text = message;
        StatusChanged?.Invoke(message);
    }

    private void RefreshButtons()
    {
        if (startButton != null) startButton.interactable = isActiveAndEnabled && engine != null && !busy && clip == null;
        if (stopButton != null) stopButton.interactable = isActiveAndEnabled && clip != null && !busy;
    }

    private void OnEnable() => RefreshButtons();

    private void OnDisable()
    {
        version++;
        request?.Cancel();
        ReleaseClip();
        RefreshButtons();
    }

    private void OnDestroy()
    {
        WhisperOnnx ownedEngine = engine;
        engine = null;
        if (ownedEngine == null) return;
        if (runningTask != null) _ = runningTask.ContinueWith(_ => ownedEngine.Dispose(), TaskScheduler.Default);
        else ownedEngine.Dispose();
    }
}





