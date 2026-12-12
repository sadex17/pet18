using System.Speech.Recognition;
using System.Speech.Synthesis;
using Pet.Core;

namespace Pet.App.Services;

/// <summary>
/// Voice out: Windows TTS (System.Speech), free, offline. 7 presets = rate + style.
/// Voice in: Windows dictation recognition, free, offline, push-to-talk.
/// Upgrade path (documented): Piper neural TTS, Whisper.net STT.
/// </summary>
public sealed class SpeechService : IDisposable
{
    private readonly SpeechSynthesizer _synth = new();
    private SpeechRecognitionEngine? _recognizer;
    public event Action<string>? Heard;
    public event Action<string>? RecognitionFailed;

    public SpeechService()
    {
        try
        {
            var female = _synth.GetInstalledVoices()
                .FirstOrDefault(v => v.VoiceInfo.Gender == VoiceGender.Female);
            if (female is not null) _synth.SelectVoice(female.VoiceInfo.Name);
        }
        catch { /* default voice */ }
    }

    public Task SpeakAsync(string text, VoicePreset preset)
    {
        _synth.SpeakAsyncCancelAll();
        _synth.Rate = Math.Clamp((int)Math.Round((preset.Rate - 1.0) * 12), -6, 6);
        _synth.Volume = 100;
        var tcs = new TaskCompletionSource();
        void Done(object? s, SpeakCompletedEventArgs e)
        {
            _synth.SpeakCompleted -= Done;
            tcs.TrySetResult();
        }
        _synth.SpeakCompleted += Done;
        _synth.SpeakAsync(text);
        return tcs.Task;
    }

    public void StopSpeaking() => _synth.SpeakAsyncCancelAll();

    public void StartListening()
    {
        StopListening();
        _recognizer = new SpeechRecognitionEngine();
        _recognizer.LoadGrammar(new DictationGrammar());
        _recognizer.SetInputToDefaultAudioDevice();
        _recognizer.SpeechRecognized += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Result.Text)) Heard?.Invoke(e.Result.Text);
        };
        _recognizer.RecognizeCompleted += (_, e) =>
        {
            if (e.Error is not null) RecognitionFailed?.Invoke(e.Error.Message);
        };
        _recognizer.RecognizeAsync(RecognizeMode.Multiple);
    }

    public void StopListening()
    {
        try { _recognizer?.RecognizeAsyncStop(); _recognizer?.Dispose(); } catch { }
        _recognizer = null;
    }

    public void Dispose()
    {
        StopListening();
        _synth.Dispose();
    }
}
