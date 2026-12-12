using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using Pet.Core;

namespace Pet.App.Services;

/// <summary>Free AI brain, switchable: Ollama (local, no key), Gemini (free tier key), Groq (free tier key).</summary>
public sealed class AiService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(90) };
    private readonly SettingsService _settings = new();

    public async Task<string> ChatAsync(string userText, VoicePreset preset, CancellationToken ct = default)
    {
        var s = _settings.Load();
        string system =
            "You are pet, a loyal, warm, playful adult female pet companion. " +
            "Call the user owner. Keep replies short and natural, 1-3 sentences unless asked for detail. " +
            "Never claim you did a computer action unless the app confirms it. Style: " + preset.StylePrompt;
        try
        {
            return s.Provider switch
            {
                "Gemini" => await GeminiAsync(s, system, userText, ct),
                "Groq" => await GroqAsync(s, system, userText, ct),
                _ => await OllamaAsync(s, system, userText, ct),
            };
        }
        catch (Exception ex)
        {
            return $"Owner, my brain ({s.Provider}) is not answering: {ex.Message} " +
                   "Open Settings and check the provider, model and key — or start Ollama. I'm still here 🐾";
        }
    }

    private async Task<string> OllamaAsync(PetSettings s, string system, string user, CancellationToken ct)
    {
        var body = JsonSerializer.Serialize(new
        {
            model = s.Model,
            stream = false,
            messages = new[]
            {
                new { role = "system", content = system },
                new { role = "user", content = user }
            }
        });
        using var resp = await Http.PostAsync($"{s.OllamaUrl.TrimEnd('/')}/api/chat",
            new StringContent(body, Encoding.UTF8, "application/json"), ct);
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        return doc.RootElement.GetProperty("message").GetProperty("content").GetString()?.Trim()
               ?? "…";
    }

    private async Task<string> GeminiAsync(PetSettings s, string system, string user, CancellationToken ct)
    {
        var key = _settings.LoadKey("Gemini")
            ?? throw new InvalidOperationException("No Gemini key saved. Get a free key at Google AI Studio, paste it in Settings.");
        var body = JsonSerializer.Serialize(new
        {
            systemInstruction = new { parts = new[] { new { text = system } } },
            contents = new[] { new { role = "user", parts = new[] { new { text = user } } } }
        });
        using var req = new HttpRequestMessage(HttpMethod.Post,
            $"https://generativelanguage.googleapis.com/v1beta/models/{s.Model}:generateContent");
        req.Headers.Add("x-goog-api-key", key);
        req.Content = new StringContent(body, Encoding.UTF8, "application/json");
        using var resp = await Http.SendAsync(req, ct);
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        return doc.RootElement.GetProperty("candidates")[0].GetProperty("content")
                  .GetProperty("parts")[0].GetProperty("text").GetString()?.Trim() ?? "…";
    }

    private async Task<string> GroqAsync(PetSettings s, string system, string user, CancellationToken ct)
    {
        var key = _settings.LoadKey("Groq")
            ?? throw new InvalidOperationException("No Groq key saved. Get a free key at Groq Console, paste it in Settings.");
        var body = JsonSerializer.Serialize(new
        {
            model = s.Model,
            messages = new[]
            {
                new { role = "system", content = system },
                new { role = "user", content = user }
            }
        });
        using var req = new HttpRequestMessage(HttpMethod.Post,
            "https://api.groq.com/openai/v1/chat/completions");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        req.Content = new StringContent(body, Encoding.UTF8, "application/json");
        using var resp = await Http.SendAsync(req, ct);
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        return doc.RootElement.GetProperty("choices")[0].GetProperty("message")
                  .GetProperty("content").GetString()?.Trim() ?? "…";
    }

    /// <summary>Pet eyes: screenshot -> vision model (Gemini, or Ollama vision model).</summary>
    public async Task<string> DescribeScreenAsync(string question, VoicePreset preset, CancellationToken ct = default)
    {
        var s = _settings.Load();
        try
        {
            var bounds = Screen.PrimaryScreen!.Bounds;
            using var bmp = new Bitmap(bounds.Width, bounds.Height);
            using (var g = Graphics.FromImage(bmp))
                g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
            using var ms = new MemoryStream();
            bmp.Save(ms, ImageFormat.Png);
            string b64 = Convert.ToBase64String(ms.ToArray());
            string prompt = "You are pet, looking at your owner's screen. Answer briefly and helpfully. " +
                            "Describe what app/window is open and anything important. Owner asks: " + question;

            if (s.Provider == "Gemini")
            {
                var key = _settings.LoadKey("Gemini")
                    ?? throw new InvalidOperationException("No Gemini key. Add it in Settings, or use an Ollama vision model.");
                var body = JsonSerializer.Serialize(new
                {
                    contents = new[]
                    {
                        new
                        {
                            role = "user",
                            parts = new object[]
                            {
                                new { text = prompt },
                                new { inline_data = new { mime_type = "image/png", data = b64 } }
                            }
                        }
                    }
                });
                using var req = new HttpRequestMessage(HttpMethod.Post,
                    $"https://generativelanguage.googleapis.com/v1beta/models/{s.Model}:generateContent");
                req.Headers.Add("x-goog-api-key", key);
                req.Content = new StringContent(body, Encoding.UTF8, "application/json");
                using var resp = await Http.SendAsync(req, ct);
                resp.EnsureSuccessStatusCode();
                using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
                return doc.RootElement.GetProperty("candidates")[0].GetProperty("content")
                          .GetProperty("parts")[0].GetProperty("text").GetString()?.Trim() ?? "…";
            }

            // Ollama vision: model must be a vision model, e.g. qwen2.5vl:3b / llava:7b
            var ollamaBody = JsonSerializer.Serialize(new
            {
                model = s.Model,
                stream = false,
                messages = new[]
                {
                    new { role = "user", content = prompt, images = new[] { b64 } }
                }
            });
            using var oresp = await Http.PostAsync($"{s.OllamaUrl.TrimEnd('/')}/api/chat",
                new StringContent(ollamaBody, Encoding.UTF8, "application/json"), ct);
            oresp.EnsureSuccessStatusCode();
            using var odoc = JsonDocument.Parse(await oresp.Content.ReadAsStringAsync(ct));
            return odoc.RootElement.GetProperty("message").GetProperty("content").GetString()?.Trim() ?? "…";
        }
        catch (Exception ex)
        {
            return $"Owner, I can't see yet: {ex.Message} For eyes use Gemini key, or Ollama vision model qwen2.5vl:3b in Settings.";
        }
    }
}
