using System.IO;
using System.Windows.Media.Imaging;

namespace Pet.App.Services;

/// <summary>
/// pet animation states. ChatGPT verdict 2026-12-12: pre-rendered transparent
/// PNG frames from one consistent 3D model (VRoid/custom), swapped by WPF at
/// 12fps — real-time VRM/WebView2 is too risky/heavy for owner's PC first.
/// Frames live in Assets/Character/{Idle,Listening,Speaking,Working}/*.png
/// next to the exe, or %AppData%\pet\Character\{state}\*.png.
/// Idle + Working frames are extracted from the avatar animation videos in
/// assets/avatar/ (pet-idle.mp4 / pet-working.mp4, 12fps). Speaking and
/// Listening use the approved pose frames; any state without frames falls
/// back to Idle.
/// No frames at all = overlay falls back to Assets/pet.png + transform motion.
/// </summary>
public enum PetState { Idle, Listening, Speaking, Working }

public sealed class CharacterAnimator
{
    private readonly Dictionary<PetState, List<BitmapImage>> _frames = new();
    private int _index;
    public PetState State { get; private set; } = PetState.Idle;
    public bool HasFrames => FramesFor(State).Count > 0;

    /// <summary>Frames for a state, falling back to Idle when the state has none yet.</summary>
    private List<BitmapImage> FramesFor(PetState state) =>
        _frames.TryGetValue(state, out var f) && f.Count > 0
            ? f
            : _frames.TryGetValue(PetState.Idle, out var idle) ? idle : new List<BitmapImage>();

    public CharacterAnimator() => Load();

    private void Load()
    {
        foreach (var state in Enum.GetValues<PetState>())
        {
            var dirs = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "Assets", "Character", state.ToString()),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "pet", "Character", state.ToString())
            };
            var list = new List<BitmapImage>();
            foreach (var dir in dirs)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var file in Directory.GetFiles(dir, "*.png").OrderBy(f => f))
                {
                    try
                    {
                        var img = new BitmapImage();
                        img.BeginInit();
                        img.UriSource = new Uri(file);
                        img.CacheOption = BitmapCacheOption.OnLoad;
                        img.DecodePixelWidth = 512;
                        img.EndInit();
                        img.Freeze();
                        list.Add(img);
                    }
                    catch { /* skip bad frame, never crash pet */ }
                }
                if (list.Count > 0) break;
            }
            _frames[state] = list;
        }
    }

    public void SetState(PetState state)
    {
        if (State == state) return;
        State = state;
        _index = 0;
    }

    /// <summary>Next frame at 12fps (Idle fallback), or null when no frames exist at all.</summary>
    public BitmapImage? NextFrame()
    {
        var frames = FramesFor(State);
        if (frames.Count == 0) return null;
        var frame = frames[_index % frames.Count];
        _index++;
        return frame;
    }
}
