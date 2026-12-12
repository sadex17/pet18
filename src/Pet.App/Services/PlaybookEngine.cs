using System.IO;
using System.Text.Json;

namespace Pet.App.Services;

/// <summary>
/// Playbooks: JSON step files in Playbooks/ next to the exe (or %AppData%\pet\Playbooks).
/// Voice: "run playbook morning" -> executes steps in order, each step validated
/// by the same safe ComputerControl allowlist. No shell, ever.
/// Step actions: command (voice command text), wait (seconds).
/// </summary>
public static class PlaybookEngine
{
    private sealed class Playbook
    {
        public string Id { get; set; } = "";
        public List<Step> Steps { get; set; } = new();
    }
    private sealed class Step
    {
        public string Action { get; set; } = "";
        public string Arg { get; set; } = "";
    }

    public static bool TryRun(string command, out string reply)
    {
        reply = "";
        string c = command.Trim().ToLowerInvariant();
        if (!c.Contains("playbook")) return false;
        string name = c.Replace("run playbook", "").Replace("playbook", "").Trim();
        if (name.Length == 0) { reply = "Which playbook, owner? Say: run playbook morning."; return true; }

        foreach (var dir in new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Playbooks"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "pet", "Playbooks")
        })
        {
            var file = Path.Combine(dir, name + ".json");
            if (!File.Exists(file)) continue;
            try
            {
                var book = JsonSerializer.Deserialize<Playbook>(File.ReadAllText(file),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (book is null) { reply = $"Playbook {name} is broken, owner."; return true; }
                var done = new List<string>();
                foreach (var step in book.Steps)
                {
                    if (step.Action == "wait" && double.TryParse(step.Arg, out var secs))
                        Thread.Sleep(TimeSpan.FromSeconds(Math.Clamp(secs, 0, 10)));
                    else if (step.Action == "command" &&
                             ComputerControl.TryExecute(step.Arg, out var stepReply))
                        done.Add(stepReply);
                    else
                        done.Add($"Skipped unsafe/unknown step: {step.Action} {step.Arg}");
                }
                reply = $"Playbook {name} done, owner 🐾 " + string.Join(" ", done);
                return true;
            }
            catch (Exception ex)
            {
                reply = $"Playbook {name} failed, owner: {ex.Message}";
                return true;
            }
        }
        reply = $"No playbook named {name}, owner. Put {name}.json in the Playbooks folder.";
        return true;
    }
}
