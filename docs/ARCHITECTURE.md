# pet architecture (ChatGPT consulted 2026-12-12, cloud browser)
Chat: https://chatgpt.com/c/6b1d5860-28dc-83e9-b2fc-18026ce60107
Owner PC: .NET SDK 10.0.403, runtime 10.0.14, win-x64, VS Code.

Decision: native WPF .NET 10, local-first, independent engines.
- Character v1: layered 2.5D (picture floats/tilts/breathes, mouse parallax,
  glow + name per emotion, voice bars). True 3D upgrade = VRM character made
  in VRoid Studio, rendered via WebView2 + three.js + three-vrm (v2).
  Assets then: .vrm/.glb model, textures, .vrma animations; record license
  for every asset. Free sources: VRoid Studio, Blender, Sketchfab (check
  each license).
- 7 voices/emotions: Sweet, Teasing, Shy, Excited, Sleepy, Jealous, Devoted
  (Pet.Core/VoicePresets.cs) — TTS rate + AI style + glow/bounce/tilt.
- Voice out: System.Speech (free/offline). Voice in: Windows dictation,
  push-to-talk. Upgrades: Piper TTS, Whisper.net + NAudio STT.
- Brain: Ollama local / Gemini free / Groq free, switchable in Settings,
  keys DPAPI-encrypted. See API-GUIDE.md.
- Computer control: allowlist only (open notepad/calculator/downloads/
  youtube/google/url, volume, mute, screenshot, time). No shell, no delete,
  no shutdown. AI proposes, app enforces.
- Publish: dotnet publish src/Pet.App -c Release -r win-x64
  --self-contained true -p:PublishSingleFile=true
