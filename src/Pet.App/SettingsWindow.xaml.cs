using System.Windows;
using System.Windows.Controls;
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
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var provider = (ProviderBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Ollama";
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
        if (KeyBox.Password.Length > 0 && provider != "Ollama")
            _settings.SaveKey(provider, KeyBox.Password);
        Close();
    }
}
