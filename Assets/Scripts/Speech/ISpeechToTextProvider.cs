using System;

/// <summary>Common microphone-to-transcript contract for interchangeable speech providers.</summary>
public interface ISpeechToTextProvider
{
    event Action<string> TranscriptReady;
    event Action<string> StatusChanged;
    bool IsRecording { get; }
    bool IsProcessing { get; }
    void StartRecording();
    void StopRecording();
}
