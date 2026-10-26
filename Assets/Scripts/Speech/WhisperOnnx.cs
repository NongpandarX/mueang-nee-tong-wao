using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.ML.OnnxRuntime;
using Newtonsoft.Json.Linq;

/// <summary>Whisper inference for legacy two-graph and merged-cache ONNX exports, including Tiny and Small quantized models.</summary>
public sealed class WhisperOnnx : IDisposable
{
    private const int Eos = 50257;
    private const int VocabSize = 51865;
    private const int SmallLayers = 12;
    private const int SmallHeads = 12;
    private const int SmallHidden = 768;

    private readonly string modelRoot;
    private readonly bool mergedDecoder;
    private readonly int hiddenSize;
    private readonly int layerCount;
    private readonly int attentionHeads;
    private readonly InferenceSession encoder;
    private readonly InferenceSession decoder;
    private readonly WhisperFeatures features = new WhisperFeatures();
    private readonly Dictionary<int, byte[]> tokenBytes = new Dictionary<int, byte[]>();
    private readonly Dictionary<string, int> tokenIds = new Dictionary<string, int>();
    private readonly Dictionary<string, int> mergeRanks = new Dictionary<string, int>();
    private readonly HashSet<int> suppressed = new HashSet<int>();
    private readonly HashSet<int> beginSuppressed = new HashSet<int>();
    private readonly List<long> prefixTokens = new List<long>();
    private readonly int contextLength;

    public bool IsIsanExport { get; }
    public string ExportNotice { get; }

    public WhisperOnnx(string folder)
    {
        modelRoot = ResolveModelRoot(folder, out string encoderPath, out string decoderPath, out bool isMerged, out bool isIsan);
        mergedDecoder = isMerged;
        IsIsanExport = isIsan;
        JObject modelConfig = File.Exists(Path.Combine(modelRoot, "config.json"))
            ? JObject.Parse(File.ReadAllText(Path.Combine(modelRoot, "config.json")))
            : new JObject();
        hiddenSize = (int?)modelConfig["d_model"] ?? (mergedDecoder ? SmallHidden : 384);
        layerCount = (int?)modelConfig["decoder_layers"] ?? (mergedDecoder ? SmallLayers : 4);
        attentionHeads = (int?)modelConfig["decoder_attention_heads"] ?? (mergedDecoder ? SmallHeads : 6);
        contextLength = 448;
        string modelFolderName = Path.GetFileName(modelRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        ExportNotice = string.Equals(modelFolderName, "whisper_typhoon_isan_v1", StringComparison.OrdinalIgnoreCase)
            ? "กำลังใช้ Typhoon Whisper Isan v1 (Medium INT8)"
            : "กำลังใช้ Whisper ONNX";

        string generationPath = Path.Combine(modelRoot, "generation_config.json");
        string tokenizerPath = Path.Combine(modelRoot, "tokenizer.json");
        if (!File.Exists(generationPath)) throw MissingFile(generationPath, "generation_config.json");
        if (!File.Exists(tokenizerPath)) throw MissingFile(tokenizerPath, "tokenizer.json");

        JObject generation = JObject.Parse(File.ReadAllText(generationPath));
        foreach (JToken value in (generation["suppress_tokens"] as JArray) ?? new JArray()) suppressed.Add((int)value);
        foreach (JToken value in (generation["begin_suppress_tokens"] as JArray) ?? new JArray()) beginSuppressed.Add((int)value);

        JObject dialect = null;
        string dialectPath = Path.Combine(modelRoot, "dialect_config.json");
        if (File.Exists(dialectPath)) dialect = JObject.Parse(File.ReadAllText(dialectPath));
        LoadTokenizer(tokenizerPath);

        string language = (string)(dialect?["language"] ?? "th");
        string task = (string)(dialect?["task"] ?? "transcribe");
        int decoderStart = (int?)generation["decoder_start_token_id"] ?? 50258;
        int languageId = (int?)generation["lang_to_id"]?["<|" + language + "|>"] ?? 50289;
        int taskId = (int?)generation["task_to_id"]?[task] ?? 50359;
        int noTimestampsId = (int?)generation["no_timestamps_token_id"] ?? 50363;
        string initialPrompt = (string)dialect?["initial_prompt"];

        // Whisper's prompt format is <|startofprev|> + prompt tokens before the task prefix.
        // New exports include BPE merges in tokenizer.json, so the dialect prompt does not
        // need an extra sidecar file. If the tokenizer omits merges we skip the optional prompt.
        if (!string.IsNullOrWhiteSpace(initialPrompt) && mergeRanks.Count > 0)
        {
            List<int> promptIds = EncodePrompt(" " + initialPrompt.Trim());
            if (promptIds.Count > 0)
            {
                prefixTokens.Add(50361); // <|startofprev|>
                prefixTokens.AddRange(promptIds.Select(id => (long)id));
            }
        }
        prefixTokens.Add(decoderStart);
        prefixTokens.Add(languageId);
        prefixTokens.Add(taskId);
        prefixTokens.Add(noTimestampsId);

        using var options = new SessionOptions
        {
            GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
            IntraOpNumThreads = Math.Max(1, Math.Min(4, Environment.ProcessorCount - 1))
        };
        InferenceSession loadedEncoder = null;
        InferenceSession loadedDecoder = null;
        try
        {
            loadedEncoder = new InferenceSession(encoderPath, options);
            loadedDecoder = new InferenceSession(decoderPath, options);
            ValidateSessions(loadedEncoder, loadedDecoder);
            encoder = loadedEncoder;
            decoder = loadedDecoder;
        }
        catch
        {
            loadedDecoder?.Dispose();
            loadedEncoder?.Dispose();
            throw;
        }
    }

    private static string ResolveModelRoot(string requested, out string encoderPath, out string decoderPath,
        out bool merged, out bool isan)
    {
        string modelRoot = requested;
        string graphRoot = Directory.Exists(Path.Combine(requested, "onnx"))
            ? Path.Combine(requested, "onnx")
            : requested;
        string[] encoderCandidates =
        {
            "encoder_model_int8.onnx",
            "encoder_model_quantized.onnx",
            "encoder_model.onnx"
        };
        string[] decoderCandidates =
        {
            "decoder_model_merged_int8.onnx",
            "decoder_model_merged_quantized.onnx",
            "decoder_model_merged.onnx",
            "decoder_model.onnx",
            "decoder_model_quantized.onnx",
            "decoder_model_int8.onnx"
        };

        encoderPath = encoderCandidates.Select(name => Path.Combine(graphRoot, name)).FirstOrDefault(File.Exists);
        decoderPath = decoderCandidates.Select(name => Path.Combine(graphRoot, name)).FirstOrDefault(File.Exists);
        merged = decoderPath != null && Path.GetFileName(decoderPath).IndexOf("_merged", StringComparison.OrdinalIgnoreCase) >= 0;
        isan = IsIsanFolder(requested, modelRoot);
        if (encoderPath == null)
            throw MissingFile(Path.Combine(graphRoot, "encoder_model_int8.onnx"), "encoder_model_int8.onnx (หรือ encoder_model.onnx)");
        if (decoderPath == null)
            throw MissingFile(Path.Combine(graphRoot, "decoder_model_merged_quantized.onnx"), "decoder ONNX แบบ merged หรือ legacy");
        return modelRoot;
    }

    private static bool IsIsanFolder(string requested, string root)
    {
        if (requested.IndexOf("whisper_isan", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        string config = Path.Combine(root, "dialect_config.json");
        if (!File.Exists(config)) return false;
        try { return string.Equals((string)JObject.Parse(File.ReadAllText(config))["dialect_mode"], "isan", StringComparison.OrdinalIgnoreCase); }
        catch { return false; }
    }

    private static FileNotFoundException MissingFile(string path, string expected)
    {
        return new FileNotFoundException(
            "ไม่พบ " + expected + " ที่ " + path + ". ตรวจโฟลเดอร์โมเดลใน Assets/StreamingAssets/Models และตรวจชื่อไฟล์ตามโครงสร้าง export ที่เลือก",
            path);
    }

    private static void ValidateSessions(InferenceSession enc, InferenceSession dec)
    {
        if (!enc.InputNames.Contains("input_features") || !enc.OutputNames.Contains("last_hidden_state"))
            throw new InvalidDataException("ชื่อ input/output ของ encoder ONNX ไม่ตรงรูปแบบ Whisper ที่รองรับ");
        if (!dec.InputNames.Contains("input_ids") || !dec.InputNames.Contains("encoder_hidden_states") || !dec.OutputNames.Contains("logits"))
            throw new InvalidDataException("ชื่อ input/output ของ decoder ONNX ไม่ตรงรูปแบบ Whisper ที่รองรับ");
        bool merged = dec.InputNames.Contains("use_cache_branch");
        if (merged && (!dec.InputNames.Contains("past_key_values.0.decoder.key") || !dec.OutputNames.Contains("present.0.decoder.key")))
            throw new InvalidDataException("merged decoder ไม่มี KV-cache inputs/outputs ที่คาดไว้");
    }

    public string Transcribe(float[] mono16k, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        float[] mel = features.Extract(mono16k, cancel);
        using var runOptions = new RunOptions();
        using var melInput = OrtValue.CreateTensorValueFromMemory(mel, new long[] { 1, 80, 3000 });
        using var encoded = encoder.Run(runOptions,
            new Dictionary<string, OrtValue> { { "input_features", melInput } },
            new[] { "last_hidden_state" });
        OrtValue hidden = encoded[0];
        long[] encoderShape = hidden.GetTensorTypeAndShape().Shape;
        if (encoderShape.Length != 3 || encoderShape[0] != 1 || encoderShape[2] != hiddenSize)
            throw new InvalidDataException("Encoder output shape ไม่ตรงกับโมเดลที่เลือก: " + string.Join("x", encoderShape));

        return mergedDecoder
            ? TranscribeMerged(hidden, cancel, runOptions)
            : TranscribeLegacy(hidden, cancel, runOptions);
    }

    private string TranscribeLegacy(OrtValue hidden, CancellationToken cancel, RunOptions runOptions)
    {
        var tokens = new List<long>(prefixTokens);
        var generated = new List<int>();
        bool ended = false;
        bool repetitionStopped = false;
        while (tokens.Count < contextLength)
        {
            cancel.ThrowIfCancellationRequested();
            long[] ids = tokens.ToArray();
            using var tokenInput = OrtValue.CreateTensorValueFromMemory(ids, new long[] { 1, ids.Length });
            var inputs = new Dictionary<string, OrtValue>
            {
                { "input_ids", tokenInput }, { "encoder_hidden_states", hidden }
            };
            using var outputs = decoder.Run(runOptions, inputs, new[] { "logits" });
            int next = SelectToken(outputs[0], generated.Count);
            if (next == Eos) { ended = true; break; }
            if (TrimRepeatedPattern(generated, next)) { repetitionStopped = true; break; }
            generated.Add(next);
            tokens.Add(next);
        }
        return Finish(generated, ended, repetitionStopped);
    }

    private string TranscribeMerged(OrtValue hidden, CancellationToken cancel, RunOptions runOptions)
    {
        var history = new List<long>(prefixTokens);
        var generated = new List<int>();
        string[] outputNames = decoder.OutputNames.ToArray();
        var outputIndices = outputNames.Select((name, index) => new { name, index }).ToDictionary(x => x.name, x => x.index);
        var cacheMap = new List<KeyValuePair<string, string>>();
        for (int layer = 0; layer < layerCount; layer++)
        foreach (string kind in new[] { "decoder.key", "decoder.value", "encoder.key", "encoder.value" })
            cacheMap.Add(new KeyValuePair<string, string>("past_key_values." + layer + "." + kind, "present." + layer + "." + kind));

        var emptyCacheValues = new List<OrtValue>(cacheMap.Count);
        IDisposableReadOnlyCollection<OrtValue> past = null;
        long[] emptyShape = { 1, attentionHeads, 0, 64 };
        try
        {
            for (int i = 0; i < cacheMap.Count; i++)
                emptyCacheValues.Add(OrtValue.CreateTensorValueFromMemory(new float[0], emptyShape));
            bool useCache = false;
            int previousToken = 0;
            bool ended = false;
            bool repetitionStopped = false;
            while (history.Count < contextLength)
            {
                cancel.ThrowIfCancellationRequested();
                long[] ids = useCache ? new[] { (long)previousToken } : history.ToArray();
                using var tokenValue = OrtValue.CreateTensorValueFromMemory(ids, new long[] { 1, ids.Length });
                using var useCacheValue = OrtValue.CreateTensorValueFromMemory(new[] { useCache }, new long[] { 1 });
                var inputs = new Dictionary<string, OrtValue>
                {
                    { "input_ids", tokenValue },
                    { "encoder_hidden_states", hidden },
                    { "use_cache_branch", useCacheValue }
                };
                for (int i = 0; i < cacheMap.Count; i++)
                {
                    var pair = cacheMap[i];
                    if (!decoder.InputNames.Contains(pair.Key))
                        throw new InvalidDataException("merged decoder input หายไป: " + pair.Key);
                    if (useCache)
                    {
                        if (!outputIndices.TryGetValue(pair.Value, out int outputIndex))
                            throw new InvalidDataException("merged decoder output หายไป: " + pair.Value);
                        inputs.Add(pair.Key, past[outputIndex]);
                    }
                    else inputs.Add(pair.Key, emptyCacheValues[i]);
                }
                var outputs = decoder.Run(runOptions, inputs, outputNames);
                past?.Dispose();
                past = outputs;
                int next = SelectToken(past[outputIndices["logits"]], generated.Count);
                if (next == Eos) { ended = true; break; }
                if (TrimRepeatedPattern(generated, next)) { repetitionStopped = true; break; }
                generated.Add(next);
                history.Add(next);
                previousToken = next;
                useCache = true;
            }
            return Finish(generated, ended, repetitionStopped);
        }
        finally
        {
            past?.Dispose();
            foreach (OrtValue value in emptyCacheValues) value.Dispose();
        }
    }

    private int SelectToken(OrtValue logitsValue, int generatedCount)
    {
        long[] shape = logitsValue.GetTensorTypeAndShape().Shape;
        if (shape.Length != 3 || shape[0] != 1 || shape[2] != VocabSize)
            throw new InvalidDataException("decoder logits shape ไม่ถูกต้อง: " + string.Join("x", shape));
        var logits = logitsValue.GetTensorDataAsSpan<float>();
        int offset = logits.Length - VocabSize;
        float bestScore = float.NegativeInfinity;
        int bestToken = -1;
        for (int id = 0; id <= Eos; id++)
        {
            if (suppressed.Contains(id) || (generatedCount == 0 && beginSuppressed.Contains(id))) continue;
            if (logits[offset + id] > bestScore)
            {
                bestScore = logits[offset + id];
                bestToken = id;
            }
        }
        if (bestToken < 0) throw new InvalidDataException("decoder ไม่ส่ง token ข้อความที่ใช้ได้กลับมา");
        return bestToken;
    }

    private string Finish(List<int> generated, bool ended, bool repetitionStopped)
    {
        string text = Decode(generated).Trim();
        if (repetitionStopped) text += "\n[ตรวจพบคำซ้ำต่อเนื่อง]";
        else if (!ended) text += "\n[ถึงขีดจำกัดข้อความ กรุณาอัดเสียงเป็นช่วงสั้นลง]";
        return text;
    }

    /// <summary>Stop greedy decoder loops when a token sequence (including multi-token words) repeats three times.</summary>
    private static bool TrimRepeatedPattern(List<int> generated, int next)
    {
        int total = generated.Count + 1;
        for (int patternLength = 1; patternLength <= 24; patternLength++)
        {
            if (total < patternLength * 3) continue;
            int start = total - patternLength * 3;
            bool repeated = true;
            for (int i = 0; i < patternLength * 2; i++)
            {
                int firstIndex = start + i;
                int secondIndex = firstIndex + patternLength;
                int first = firstIndex == generated.Count ? next : generated[firstIndex];
                int second = secondIndex == generated.Count ? next : generated[secondIndex];
                if (first != second) { repeated = false; break; }
            }
            if (!repeated) continue;

            // Keep one instance of the repeated pattern and discard the looping tail.
            int keepCount = total - patternLength * 2;
            if (generated.Count > keepCount)
                generated.RemoveRange(keepCount, generated.Count - keepCount);
            return true;
        }
        return false;
    }

    private void LoadTokenizer(string path)
    {
        JObject tokenizer = JObject.Parse(File.ReadAllText(path));
        JObject vocab = (JObject)tokenizer["model"]?["vocab"];
        if (vocab == null) throw new InvalidDataException("tokenizer.json ไม่มี model.vocab");
        var byteDecoder = new Dictionary<char, byte>();
        var byteEncoder = new char[256];
        int extra = 0;
        for (int b = 0; b < 256; b++)
        {
            bool direct = (b >= 33 && b <= 126) || (b >= 161 && b <= 172) || (b >= 174 && b <= 255);
            char symbol = direct ? (char)b : (char)(256 + extra++);
            byteDecoder[symbol] = (byte)b;
            byteEncoder[b] = symbol;
        }
        foreach (var entry in vocab.Properties())
        {
            int id = (int)entry.Value;
            tokenIds[entry.Name] = id;
            if (id >= Eos) continue;
            var bytes = new List<byte>();
            foreach (char symbol in entry.Name)
            {
                if (!byteDecoder.TryGetValue(symbol, out byte value))
                    throw new InvalidDataException("tokenizer.json ไม่ใช่รูปแบบ ByteLevel ที่รองรับ");
                bytes.Add(value);
            }
            tokenBytes[id] = bytes.ToArray();
        }
        JArray merges = tokenizer["model"]?["merges"] as JArray;
        if (merges != null)
        {
            int rank = 0;
            foreach (JToken item in merges)
            {
                string left;
                string right;
                if (item.Type == JTokenType.String)
                {
                    string pair = (string)item;
                    int separator = pair.IndexOf(' ');
                    if (separator <= 0 || separator == pair.Length - 1) { rank++; continue; }
                    left = pair.Substring(0, separator);
                    right = pair.Substring(separator + 1);
                }
                else if (item is JArray pairArray && pairArray.Count == 2)
                {
                    left = (string)pairArray[0];
                    right = (string)pairArray[1];
                }
                else { rank++; continue; }
                mergeRanks[left + "\u0001" + right] = rank++;
            }
        }
        // Cache the byte alphabet for the optional initial prompt encoder.
        byteAlphabet = byteEncoder;
    }

    private char[] byteAlphabet;

    private List<int> EncodePrompt(string text)
    {
        var symbols = new List<string>();
        foreach (byte value in Encoding.UTF8.GetBytes(text)) symbols.Add(byteAlphabet[value].ToString());
        while (symbols.Count > 1)
        {
            int bestIndex = -1;
            int bestRank = int.MaxValue;
            for (int i = 0; i < symbols.Count - 1; i++)
            {
                string key = symbols[i] + "\u0001" + symbols[i + 1];
                if (mergeRanks.TryGetValue(key, out int rank) && rank < bestRank)
                { bestRank = rank; bestIndex = i; }
            }
            if (bestIndex < 0) break;
            symbols[bestIndex] += symbols[bestIndex + 1];
            symbols.RemoveAt(bestIndex + 1);
        }
        var ids = new List<int>(symbols.Count);
        foreach (string symbol in symbols)
        {
            if (!tokenIds.TryGetValue(symbol, out int id))
                throw new InvalidDataException("BPE tokenizer ไม่พบ prompt token");
            ids.Add(id);
        }
        return ids;
    }

    private string Decode(IEnumerable<int> ids)
    {
        var bytes = new List<byte>();
        foreach (int id in ids)
        {
            if (!tokenBytes.TryGetValue(id, out byte[] piece)) throw new InvalidDataException("ไม่พบ tokenizer token id " + id);
            bytes.AddRange(piece);
        }
        return Encoding.UTF8.GetString(bytes.ToArray());
    }

    public void Dispose()
    {
        decoder?.Dispose();
        encoder?.Dispose();
    }
}



