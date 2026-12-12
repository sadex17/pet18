# Where to get pet's free brain (API)

Pick ONE in pet → Settings → Save brain. Keys are saved encrypted
(Windows DPAPI, your user only) in %AppData%\pet — never in code.

## 1. Ollama — local, free, no key, private (recommended first)
1. Install Ollama for Windows: https://ollama.com/download
2. In PowerShell:  ollama pull llama3.2:3b
   (small/fast; if your PC is strong try qwen3:4b or llama3.1:8b)
3. pet Settings: Provider=Ollama, Model=llama3.2:3b, no key. Save.
Ollama must be running. Test: http://localhost:11434/api/tags

## 2. Google Gemini — free tier key
1. Google AI Studio: https://aistudio.google.com/apikey
2. Create API key, copy it.
3. pet Settings: Provider=Gemini, Model=gemini-2.5-flash, paste key. Save.
Free limits change; check AI Studio for your quota/model names.

## 3. Groq — free tier key, very fast
1. Groq Console: https://console.groq.com/keys
2. Create API key, copy it.
3. pet Settings: Provider=Groq, Model=llama-3.3-70b-versatile, paste key. Save.
Check the console for current free models/limits.

## Voice (no API, no key)
- Voice OUT: Windows voices via System.Speech. For a better female voice:
  Windows Settings → Time & language → Speech → add voices.
- Voice IN: Windows dictation. Needs mic permission + an English speech
  language installed (Settings → Time & language → Speech).
- Upgrades later: Piper (neural local TTS), Whisper.net (better STT).

## Owner PC verdict (checked 2026-12-12)
Ryzen 7 5700U, ~6GB visible RAM, Radeon iGPU 2GB, Ollama not installed.
=> Use Gemini free as pet's brain+eyes. Ollama vision will choke this PC.
Groq = fast text backup. Pet app stays local: voice, overlay, hands.
