using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Pet.App.Services;

namespace Pet.App;

public partial class SettingsWindow : Window
{
    private readonly SettingsService _settings = new();

    public SettingsWindow()
    {
        InitializeComponent();
        var s = _settings.Load();
        ProviderBox.SelectedIndex = s.Provider switch { "Gemini" => 1, "Groq" => 2, _ => 0 };
        ModelBox.Text = s.Model;
        RefreshKeyStatus();
    }

    private void RefreshKeyStatus()
    {
        var gemini = _settings.LoadKey("Gemini") is { Length: > 0 };
        var groq = _settings.LoadKey("Groq") is { Length: > 0 };
        KeyStatus.Text =
            $"Saved keys: Gemini {(gemini ? "✓" : "—")} · Groq {(groq ? "✓" : "—")}  (paste a new key to replace)";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var provider = (ProviderBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Ollama";
        var key = KeyBox.Password.Trim();

        // A pasted Gemini key (AIza…) means Gemini, even if the dropdown
        // still says Ollama — never silently throw the key away.
        if ((key.StartsWith("AIza") || key.StartsWith("AQ.")) && provider != "Gemini")
        {
            provider = "Gemini";
            ProviderBox.SelectedIndex = 1;
        }
        if (key.Length > 0 && provider == "Ollama")
        {
            StatusText.Foreground = Brushes.OrangeRed;
            StatusText.Text = "You pasted a key but provider is Ollama (no key needed). " +
                              "Pick Gemini or Groq above, then Save again. Nothing was saved.";
            return;
        }

        try
        {
            var s = _settings.Load();
            s.Provider = provider;
            var model = ModelBox.Text.Trim();
            // Fix: old Ollama model name sent to Gemini = 404, "nothing changes".
            // Auto-correct model to the provider default when it belongs to another provider.
            s.Model = provider switch
            {
                "Gemini" when model.Length == 0 || !model.StartsWith("gemini") => "gemini-2.5-flash",
                "Groq" when model.Length == 0 || model.StartsWith("gemini") || model.Contains(':') => "llama-3.3-70b-versatile",
                "Ollama" when model.Length == 0 || model.StartsWith("gemini") => "llama3.2:3b",
                _ => model
            };
            _settings.Save(s);
            var keySaved = false;
            if (key.Length > 0)
            {
                _settings.SaveKey(provider, key);
                keySaved = true;
                KeyBox.Clear();
            }
            ModelBox.Text = s.Model;
            RefreshKeyStatus();
            StatusText.Foreground = Brushes.LimeGreen;
            StatusText.Text = keySaved
                ? $"Saved ✓ Provider: {provider} · Model: {s.Model} · API key saved encrypted. You can close this window."
                : $"Saved ✓ Provider: {provider} · Model: {s.Model} · No new key pasted, old key kept. You can close this window.";
        }
        catch (Exception ex)
        {
            StatusText.Foreground = Brushes.OrangeRed;
            StatusText.Text = $"Save failed: {ex.Message}";
        }
    }
}
