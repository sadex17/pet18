namespace Pet.Core;

public enum PetEmotion { Sweet, Teasing, Shy, Excited, Sleepy, Jealous, Devoted }

/// <summary>
/// One pet voice. Pitch/Rate are for TTS (Windows TTS first, better voice later).
/// StylePrompt is sent to the free AI so her words match her voice.
/// Adult, consensual, playful — never graphic, never humiliating.
/// </summary>
public sealed record VoicePreset(
    PetEmotion Emotion,
    string Label,
    string Emoji,
    double Pitch,      // -1.0 .. +1.0
    double Rate,       // 0.7 .. 1.3
    string GlowHex,
    double Bounce,     // picture float amplitude px
    double Tilt,       // picture tilt degrees
    string StatusLine,
    string StylePrompt);

public static class VoicePresets
{
    public static readonly IReadOnlyList<VoicePreset> All = new[]
    {
        new VoicePreset(PetEmotion.Sweet,   "Sweet",   "🐾",  0.15, 0.98, "#FF7EB6", 4,  1.5,
            "your pet is here, owner 🐾",
            "Warm, soft, devoted female pet companion. Short, affectionate, playful."),
        new VoicePreset(PetEmotion.Teasing, "Teasing", "😏",  0.10, 0.85, "#FF7A00", 7,  3.5,
            "come closer, owner… I dare you 😏",
            "Hot adult anime pet woman: slow, breathy, sultry, teasing owner, pauses, purring warmth. Tasteful, no graphic detail."),
        new VoicePreset(PetEmotion.Shy,     "Shy",     "🥺",  0.35, 0.88, "#FFB6D9", 3, -2.0,
            "o-owner… don't stare at me like that 🥺",
            "Shy, soft, blushing pet. Gentle pauses, quiet, devoted."),
        new VoicePreset(PetEmotion.Excited, "Excited", "✨",  0.40, 1.18, "#FFD166", 10, 2.5,
            "owner! owner! I'm so happy you're here ✨",
            "Excited, bouncy, joyful pet. Fast, bright, lots of energy."),
        new VoicePreset(PetEmotion.Sleepy,  "Sleepy",  "🌙", -0.10, 0.78, "#8B7CFF", 2, -1.0,
            "stay with me a little, owner… 🌙",
            "Sleepy, slow, cuddly pet. Low, warm, intimate but tasteful."),
        new VoicePreset(PetEmotion.Jealous, "Jealous", "💢",  0.05, 1.02, "#FF4D6D", 6, -3.5,
            "hmph. look at me, not at them 💢",
            "Jealous, pouty, possessive-in-a-cute-way pet. Playful, never controlling."),
        new VoicePreset(PetEmotion.Devoted, "Devoted", "❤️",  0.00, 0.92, "#FF5C8A", 5,  0.0,
            "I'm yours, owner. Tell me what you need ❤️",
            "Devoted, loyal, calm female pet companion. Honest, protective, warm."),
    };

    public static VoicePreset For(PetEmotion emotion) =>
        All.First(p => p.Emotion == emotion);
}
