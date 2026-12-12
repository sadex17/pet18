namespace Pet.Core;

public interface IAiProvider
{
    string Name { get; } // "Ollama (free local)" / "Gemini (free tier)" / "Groq (free tier)"
    Task<string> ChatAsync(string userText, CancellationToken ct = default);
}

public interface ISpeechToText
{
    Task<string> ListenAsync(CancellationToken ct = default);
}

public interface ITextToSpeech
{
    Task SpeakAsync(string text, CancellationToken ct = default);
    void Stop();
}

public interface IComputerTools
{
    // AI proposes, app enforces. Dangerous actions need owner approval first.
    Task OpenAppAsync(string appName);
    Task OpenUrlAsync(string url);
    Task OpenFolderAsync(string path);
}
