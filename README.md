# pet18 — pet desktop assistant (MVP)

Native Windows voice assistant built with .NET 10 + WPF. No window:
a floating 3D-style pet character on the desktop, name + voice bars,
everything else hidden in the system tray.

## MVP features
- Transparent overlay, tray icon, Ctrl+Alt+Space to talk, drag, right-click menu
- 7 switchable voices/emotions (Sweet, Teasing, Shy, Excited, Sleepy, Jealous, Devoted)
- Free AI brain: Gemini (default) / Groq / Ollama, keys stored with Windows DPAPI
- Voice in (Windows dictation) + voice out (Windows TTS)
- Screen vision ("look at my screen") via Gemini
- Safe computer control allowlist + JSON playbooks (Playbooks/)
- Character states: Idle / Listening / Speaking / Working, random body movement

## Run
Requires .NET 10 SDK on Windows.
```
cd src\Pet.App
dotnet run
```
Right-click pet → Settings → Gemini → paste free key from Google AI Studio → Save.
Ctrl+Alt+Space, talk.

## Assets note
Avatar image + animation videos live in `assets/avatar/`. The app itself uses
`src/Pet.App/Assets/pet.png` (still image) and PNG frames in
`src/Pet.App/Assets/Character/{Idle,Working}/` extracted from those videos at
12fps; `Character/{Speaking,Listening}/` hold the approved speaking pose and
loved listening paw pose frames. Any state without frames falls back to Idle.
See docs/CHARACTER-3D.md.

## Docs
- docs/API-GUIDE.md — where to get free API keys
- docs/ARCHITECTURE.md — design decisions
- docs/CHARACTER-3D.md — character production brief
