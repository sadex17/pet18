# pet 3D character — production brief (ChatGPT, 2026-12-12)

Verdict: pre-rendered transparent PNG frames from ONE consistent 3D model,
swapped by WPF at 12fps. Real-time VRM/WebView2 later only after a
transparency + performance prototype on owner's PC (Ryzen 7 5700U, ~6GB RAM).

## States (already wired in code)
- Idle: breathe, float, blink. 8 body frames + 3 blink + 4-6 ear/tail.
- Listening (Ctrl+Alt+Space): attentive kneeling/sitting pose, ears perked,
  mouth slightly open. 1 pose + blink.
- Speaking: mouth cycle closed/small/open/wide (4 frames), head tilt, voice bars.
- Working: focused pose, 4 frames.

## Asset spec
- Canvas 512x768 transparent PNG, same camera/light/placement every frame.
- Folders: Assets/Character/{Idle,Listening,Speaking,Working}/frame_00.png...
  (or %AppData%\pet\Character\...). App auto-loads them, falls back to pet.png.
- First pack target 5-15MB. Load current state only, freeze bitmaps.

## How to make the model
1. VRoid Studio (free): build adult cat-ear pet matching avatar, export VRM.
2. Pose/animate in VRoid/Blender: idle, kneel-listen, speak, work.
3. Render transparent PNG sequences, drop into folders above. Done — no code change.
Honest limit: one flat avatar image cannot become a true 3D model by itself;
VRoid/custom model is the source, avatar is the identity reference.
