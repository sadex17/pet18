using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Pet.App.Services;
using Pet.Core;
using Forms = System.Windows.Forms;

namespace Pet.App;

/// <summary>
/// pet v2: NO window. Transparent desktop overlay — only the character,
/// her name, and voice bars. Everything else in the tray.
/// Ctrl+Alt+Space = talk. Drag her. Double-click = talk. Right-click = menu.
/// </summary>
public partial class MainWindow : System.Windows.Window
{
    private readonly List<System.Windows.Shapes.Rectangle> _bars = new();
    private readonly DispatcherTimer _timer = new();
    private readonly Random _random = new();
    private readonly SpeechService _speech = new();
    private readonly AiService _ai = new();
    private readonly SettingsService _settings = new();
    private Forms.NotifyIcon? _tray;
    private VoicePreset _preset = VoicePresets.For(PetEmotion.Sweet);
    private bool _listening, _speaking, _working;
    private readonly CharacterAnimator _animator = new();
    private DateTime _start = DateTime.Now;
    private DateTime _lastClick = DateTime.MinValue;
    private DateTime _nextRandom = DateTime.Now.AddSeconds(3);
    private int _randomAction; // 0 sway 1 hop 2 stretch 3 look-around 4 spin-wiggle

    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    private const int HotkeyId = 0x5045; // "PE"

    public MainWindow()
    {
        InitializeComponent();
        var saved = _settings.Load();
        if (Enum.TryParse<PetEmotion>(saved.Emotion, out var emotion))
            _preset = VoicePresets.For(emotion);

        // bottom-right of work area
        var area = SystemParameters.WorkArea;
        Left = area.Right - Width - 24;
        Top = area.Bottom - Height - 12;

        BuildVoiceBars();
        BuildTray();
        BuildContextMenu();
        ApplyPreset(_preset, speak: false, bubble: false);

        _speech.Heard += text => Dispatcher.Invoke(() => { ShowBubble($"owner: {text}"); _ = ReplyAsync(text); });
        _speech.RecognitionFailed += msg => Dispatcher.Invoke(() =>
            ShowBubble($"Owner, my ears failed: {msg} Check mic + Windows speech language."));

        _timer.Interval = TimeSpan.FromMilliseconds(80);
        _timer.Tick += (_, _) => { AnimateBars(); AnimatePet(); };
        _timer.Start();

        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            RegisterHotKey(hwnd, HotkeyId, 0x0002 | 0x0001, 0x20); // Ctrl+Alt+Space
            HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
        };
        Closed += (_, _) =>
        {
            UnregisterHotKey(new WindowInteropHelper(this).Handle, HotkeyId);
            _tray?.Dispose();
            _speech.Dispose();
        };
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x0312 && wParam.ToInt32() == HotkeyId) // WM_HOTKEY
        {
            ToggleListening();
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void BuildTray()
    {
        _tray = new Forms.NotifyIcon
        {
            Text = "pet — Ctrl+Alt+Space to talk",
            Visible = true,
            Icon = SystemIcons.Application
        };
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Talk (Ctrl+Alt+Space)", null, (_, _) => Dispatcher.Invoke(ToggleListening));
        menu.Items.Add("Settings (free AI brain)", null, (_, _) => Dispatcher.Invoke(() => new SettingsWindow().Show()));
        var emotions = new Forms.ToolStripMenuItem("Voice / emotion");
        foreach (var p in VoicePresets.All)
        {
            var preset = p;
            emotions.DropDownItems.Add($"{preset.Emoji} {preset.Label}", null,
                (_, _) => Dispatcher.Invoke(() => ApplyPreset(preset)));
        }
        menu.Items.Add(emotions);
        menu.Items.Add("Hide / show pet", null, (_, _) => Dispatcher.Invoke(() =>
            Visibility = Visibility == Visibility.Visible ? Visibility.Hidden : Visibility.Visible));
        menu.Items.Add("Exit pet", null, (_, _) => Dispatcher.Invoke(() => System.Windows.Application.Current.Shutdown()));
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => Dispatcher.Invoke(ToggleListening);
    }

    private void BuildContextMenu()
    {
        var menu = new ContextMenu();
        var talk = new MenuItem { Header = "🎤 Talk" };
        talk.Click += (_, _) => ToggleListening();
        menu.Items.Add(talk);
        foreach (var p in VoicePresets.All)
        {
            var preset = p;
            var item = new MenuItem { Header = $"{preset.Emoji} {preset.Label}" };
            item.Click += (_, _) => ApplyPreset(preset);
            menu.Items.Add(item);
        }
        var settings = new MenuItem { Header = "⚙ Settings" };
        settings.Click += (_, _) => new SettingsWindow().Show();
        menu.Items.Add(settings);
        var exit = new MenuItem { Header = "Exit pet" };
        exit.Click += (_, _) => System.Windows.Application.Current.Shutdown();
        menu.Items.Add(exit);
        ContextMenu = menu;
    }

    private void Pet_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if ((DateTime.Now - _lastClick).TotalMilliseconds < 350)
        {
            ToggleListening();
            return;
        }
        _lastClick = DateTime.Now;
        DragMove();
    }

    private void ToggleListening()
    {
        _listening = !_listening;
        StatusText.Text = _listening ? "listening, owner…" : "Ctrl+Alt+Space to talk · drag me · right-click menu";
        try
        {
            if (_listening) _speech.StartListening(); else _speech.StopListening();
        }
        catch (Exception ex)
        {
            _listening = false;
            ShowBubble($"Owner, I can't hear yet: {ex.Message} Check mic permission + English speech language.");
        }
    }

    private async Task ReplyAsync(string text)
    {
        _working = true;
        string lower = text.ToLowerInvariant();
        if (lower.Contains("look at") || lower.Contains("what do you see") ||
            lower.Contains("see my screen") || lower.Contains("what is on my screen"))
        {
            StatusText.Text = "pet is looking…";
            var reply = await _ai.DescribeScreenAsync(text, _preset);
            StatusText.Text = "ready, owner";
            ShowBubble(reply);
            await SpeakAsync(reply);
            return;
        }
        if (PlaybookEngine.TryRun(text, out var playbookReply))
        {
            ShowBubble(playbookReply);
            await SpeakAsync(playbookReply);
            return;
        }
        if (ComputerControl.TryExecute(text, out var actionReply))
        {
            ShowBubble(actionReply);
            await SpeakAsync(actionReply);
            return;
        }
        StatusText.Text = "pet is thinking…";
        var answer = await _ai.ChatAsync(text, _preset);
        StatusText.Text = "ready, owner";
        _working = false;
        ShowBubble(answer);
        await SpeakAsync(answer);
    }

    private async Task SpeakAsync(string text)
    {
        try { _speaking = true; await _speech.SpeakAsync(text, _preset); }
        catch { }
        finally { _speaking = false; }
    }

    private void ShowBubble(string text)
    {
        BubbleText.Text = text;
        Bubble.Visibility = Visibility.Visible;
    }

    private void ApplyPreset(VoicePreset preset, bool speak = true, bool bubble = true)
    {
        _preset = preset;
        var glow = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(preset.GlowHex);
        PetPicture.BorderBrush = new SolidColorBrush(glow);
        PetName.Foreground = new SolidColorBrush(glow);
        var saved = _settings.Load(); saved.Emotion = preset.Emotion.ToString(); _settings.Save(saved);
        if (bubble) ShowBubble(preset.StatusLine);
        if (speak) _ = SpeakAsync(preset.StatusLine);
    }

    private void BuildVoiceBars()
    {
        const int count = 23; // ||||i||iii|iiiiiiiiiii
        for (int i = 0; i < count; i++)
        {
            var bar = new System.Windows.Shapes.Rectangle
            {
                Width = 5, Height = 8, RadiusX = 2.5, RadiusY = 2.5,
                Fill = new SolidColorBrush(i % 2 == 0
                    ? System.Windows.Media.Color.FromRgb(0xFF, 0x7A, 0x00)
                    : System.Windows.Media.Color.FromRgb(0xFF, 0x7E, 0xB6))
            };
            Canvas.SetLeft(bar, i * 8);
            Canvas.SetTop(bar, 14);
            VoiceCanvas.Children.Add(bar);
            _bars.Add(bar);
        }
    }

    private void AnimateBars()
    {
        for (int i = 0; i < _bars.Count; i++)
        {
            double centre = 1.0 - Math.Abs(i - 11) / 14.0;
            double h = (_listening || _speaking)
                ? 6 + _random.NextDouble() * 28 * centre
                : 6 + Math.Sin(DateTime.Now.TimeOfDay.TotalSeconds * 2 + i * 0.5) * 3;
            _bars[i].Height = Math.Max(4, h);
            Canvas.SetTop(_bars[i], (36 - _bars[i].Height) / 2);
        }
    }

    private void AnimatePet()
    {
        // State machine: Listening > Speaking > Working > Idle
        var state = _listening ? PetState.Listening
            : _speaking ? PetState.Speaking
            : _working ? PetState.Working
            : PetState.Idle;
        _animator.SetState(state);
        if (_animator.NextFrame() is { } frame) PetImage.Source = frame;

        double t = (DateTime.Now - _start).TotalSeconds;
        if (DateTime.Now > _nextRandom)
        {
            _randomAction = _random.Next(5);
            _nextRandom = DateTime.Now.AddSeconds(3 + _random.NextDouble() * 3);
        }
        switch (state)
        {
            case PetState.Listening:
                // attentive kneel/sit: lower, slight squash, head-up tilt, ears-perked bounce
                PetFloat.Y = Math.Sin(t * 3.2) * 2;
                PetTilt.Angle = -4 + Math.Sin(t * 2.1) * 1.5;
                PetScale.ScaleX = 1.0; PetScale.ScaleY = 1.0;
                break;
            case PetState.Speaking:
                // mouth/voice pulse: quick small scale pops with the bars
                double hot = _preset.Emotion == PetEmotion.Teasing ? 1.8 : 1.0; // hot talk
                double pop = 1.0 + Math.Abs(Math.Sin(t * 9)) * 0.045 * hot;
                PetFloat.Y = Math.Sin(t * 3.2) * _preset.Bounce * hot;
                PetFloat.X = Math.Sin(t * 1.7) * 6 * hot;
                PetTilt.Angle = Math.Sin(t * 2.2) * _preset.Tilt * hot;
                PetScale.ScaleX = pop; PetScale.ScaleY = pop;
                break;
            case PetState.Working:
                PetFloat.Y = Math.Sin(t * 1.6) * 2;
                PetTilt.Angle = Math.Sin(t * 2.6) * 7; // searching: scan left-right
                PetFloat.X = Math.Sin(t * 2.6) * 10;
                PetScale.ScaleX = 0.99; PetScale.ScaleY = 0.99;
                break;
            default: // Idle: breathe, float, blink-squash every ~4s
                double breathe = 1.0 + Math.Sin(t * 1.8) * 0.02;
                double blink = (t % 4.0) > 3.85 ? 0.94 : 1.0;
                PetFloat.Y = Math.Sin(t * 1.4) * _preset.Bounce;
                PetTilt.Angle = Math.Sin(t * 1.0) * _preset.Tilt;
                PetScale.ScaleX = breathe; PetScale.ScaleY = breathe * blink;
                PetFloat.X = 0;
                switch (_randomAction)
                {
                    case 1: PetFloat.Y -= Math.Abs(Math.Sin(t * 5)) * 14; break; // hop
                    case 2: PetScale.ScaleY *= 1.06; PetScale.ScaleX *= 0.97; break; // stretch
                    case 3: PetTilt.Angle += Math.Sin(t * 1.4) * 9; PetFloat.X = Math.Sin(t * 1.4) * 12; break; // look around
                    case 4: PetTilt.Angle += Math.Sin(t * 7) * 5; PetFloat.Y -= Math.Abs(Math.Sin(t * 7)) * 6; break; // wiggle
                    default: PetFloat.X = Math.Sin(t * 0.9) * 8; break; // sway
                }
                break;
        }
    }
}
