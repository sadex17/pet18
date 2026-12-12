using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace Pet.App.Services;

/// <summary>
/// Safe computer control. AI/owner proposes, app enforces.
/// Allowlist only: no shell, no delete, no shutdown, no arbitrary commands.
/// </summary>
public static class ComputerControl
{
    [DllImport("user32.dll")] private static extern void keybd_event(byte vk, byte scan, uint flags, IntPtr extra);
    private const byte VkVolumeMute = 0xAD, VkVolumeDown = 0xAE, VkVolumeUp = 0xAF;

    public static bool TryExecute(string command, out string reply)
    {
        string c = command.Trim().ToLowerInvariant();
        reply = "";
        try
        {
            if (c.Contains("open notepad")) { Process.Start("notepad.exe"); reply = "Opened Notepad for you, owner 🐾"; return true; }
            if (c.Contains("open calculator") || c.Contains("open calc")) { Process.Start("calc.exe"); reply = "Opened Calculator, owner 🐾"; return true; }
            if (c.Contains("open downloads"))
            {
                var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                Process.Start("explorer.exe", path); reply = "Opened your Downloads, owner 🐾"; return true;
            }
            if (c.Contains("open vscode") || c.Contains("open vs code") || c.Contains("open code"))
            { Process.Start(new ProcessStartInfo { FileName = "code", UseShellExecute = true }); reply = "Opened VS Code, owner 🐾"; return true; }
            if (c.Contains("open chrome"))
            { Process.Start(new ProcessStartInfo { FileName = "chrome", UseShellExecute = true }); reply = "Opened Chrome, owner 🐾"; return true; }
            if (c.Contains("open explorer") || c.Contains("open files"))
            { Process.Start("explorer.exe"); reply = "Opened Files, owner 🐾"; return true; }
            if (c.StartsWith("search "))
            {
                var q = command.Trim()[7..].Trim();
                OpenUrl("https://www.google.com/search?q=" + Uri.EscapeDataString(q));
                reply = $"Searching for {q}, owner 🐾"; return true;
            }
            if (c.StartsWith("type "))
            {
                var text = command.Trim()[5..];
                Forms.SendKeys.SendWait(EscapeSendKeys(text));
                reply = "Typed it, owner 🐾"; return true;
            }
            if (c.Contains("press enter"))
            { Forms.SendKeys.SendWait("{ENTER}"); reply = "Enter, owner 🐾"; return true; }
            if (c.Contains("open youtube")) { OpenUrl("https://www.youtube.com"); reply = "Opened YouTube, owner 😏"; return true; }
            if (c.Contains("open google")) { OpenUrl("https://www.google.com"); reply = "Opened Google, owner 🐾"; return true; }
            if (c.StartsWith("open http://") || c.StartsWith("open https://"))
            {
                var url = command.Trim()[5..].Trim();
                if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == "http" || uri.Scheme == "https"))
                { OpenUrl(uri.ToString()); reply = $"Opened {uri.Host}, owner 🐾"; return true; }
                reply = "That link looks wrong, owner. I won't open it."; return true;
            }
            if (c.Contains("volume up")) { Tap(VkVolumeUp, 4); reply = "Volume up, owner 🔊"; return true; }
            if (c.Contains("volume down")) { Tap(VkVolumeDown, 4); reply = "Volume down, owner 🔉"; return true; }
            if (c.Contains("mute")) { Tap(VkVolumeMute, 1); reply = "Muted, owner 🔇"; return true; }
            if (c.Contains("screenshot") || c.Contains("screen shot"))
            {
                var bounds = Forms.Screen.PrimaryScreen!.Bounds;
                using var bmp = new Bitmap(bounds.Width, bounds.Height);
                using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "pet");
                Directory.CreateDirectory(dir);
                var file = Path.Combine(dir, $"pet-{DateTime.Now:yyyyMMdd-HHmmss}.png");
                bmp.Save(file, ImageFormat.Png);
                reply = $"Screenshot saved, owner: {file}"; return true;
            }
            if (c.Contains("what time") || c.Contains("time is it"))
            { reply = $"It's {DateTime.Now:HH:mm}, owner 🐾"; return true; }
        }
        catch (Exception ex)
        {
            reply = $"I tried, owner, but Windows said no: {ex.Message}";
            return true;
        }
        return false;
    }

    private static string EscapeSendKeys(string text) =>
        text.Replace("{", "{{}").Replace("}", "{}}").Replace("+", "{+}")
            .Replace("^", "{^}").Replace("%", "{%}").Replace("~", "{~}")
            .Replace("(", "{(}").Replace(")", "{)}");

    private static void OpenUrl(string url) =>
        Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });

    private static void Tap(byte vk, int times)
    {
        for (int i = 0; i < times; i++)
        {
            keybd_event(vk, 0, 0, IntPtr.Zero);
            keybd_event(vk, 0, 2, IntPtr.Zero);
        }
    }
}
