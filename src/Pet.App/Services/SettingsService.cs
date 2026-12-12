using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace Pet.App.Services;

public sealed class PetSettings
{
    public string Provider { get; set; } = "Gemini"; // Ollama | Gemini | Groq
    public string Model { get; set; } = "gemini-2.5-flash";
    public string OllamaUrl { get; set; } = "http://localhost:11434";
    public string Emotion { get; set; } = "Sweet";
}

public sealed class SettingsService
{
    private static string Dir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "pet");
    private static string SettingsPath => Path.Combine(Dir, "settings.json");

    public PetSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
                return JsonSerializer.Deserialize<PetSettings>(File.ReadAllText(SettingsPath)) ?? new();
        }
        catch { }
        return new PetSettings();
    }

    public void Save(PetSettings s)
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(SettingsPath,
            JsonSerializer.Serialize(s, new JsonSerializerOptions { WriteIndented = true }));
    }

    // API keys: Windows DPAPI (CurrentUser), never plain text, never in code.
    public void SaveKey(string provider, string key)
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllBytes(KeyPath(provider), Dpapi.Protect(Encoding.UTF8.GetBytes(key)));
    }

    public string? LoadKey(string provider)
    {
        try
        {
            var p = KeyPath(provider);
            if (!File.Exists(p)) return null;
            return Encoding.UTF8.GetString(Dpapi.Unprotect(File.ReadAllBytes(p)));
        }
        catch { return null; }
    }

    private static string KeyPath(string provider) =>
        Path.Combine(Dir, $"key-{provider.ToLowerInvariant()}.dat");
}

internal static class Dpapi
{
    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob { public int cbData; public IntPtr pbData; }

    [DllImport("crypt32.dll", SetLastError = true)]
    private static extern bool CryptProtectData(ref DataBlob pDataIn, string? szDataDescr,
        IntPtr pOptionalEntropy, IntPtr pvReserved, IntPtr pPromptStruct, int dwFlags, out DataBlob pDataOut);

    [DllImport("crypt32.dll", SetLastError = true)]
    private static extern bool CryptUnprotectData(ref DataBlob pDataIn, IntPtr ppszDataDescr,
        IntPtr pOptionalEntropy, IntPtr pvReserved, IntPtr pPromptStruct, int dwFlags, out DataBlob pDataOut);

    [DllImport("kernel32.dll")] private static extern IntPtr LocalFree(IntPtr hMem);

    public static byte[] Protect(byte[] data) => Run(data, encrypt: true);
    public static byte[] Unprotect(byte[] data) => Run(data, encrypt: false);

    private static byte[] Run(byte[] data, bool encrypt)
    {
        var input = new DataBlob { cbData = data.Length };
        input.pbData = Marshal.AllocHGlobal(data.Length);
        try
        {
            Marshal.Copy(data, 0, input.pbData, data.Length);
            bool ok = encrypt
                ? CryptProtectData(ref input, "pet", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, out var output)
                : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, out output);
            if (!ok) throw new InvalidOperationException("DPAPI failed.");
            try
            {
                var result = new byte[output.cbData];
                Marshal.Copy(output.pbData, result, 0, output.cbData);
                return result;
            }
            finally { LocalFree(output.pbData); }
        }
        finally { Marshal.FreeHGlobal(input.pbData); }
    }
}
