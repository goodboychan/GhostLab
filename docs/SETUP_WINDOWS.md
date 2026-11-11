# Windows development and Quest installation

Open the repository root in Unity Hub with Editor **6000.3.28f1** (revision **8f082d2fe476**) and Android Build Support, including the bundled NDK, SDK and OpenJDK. Activate a Unity license for the account running the Editor. The Unity package lock is checked in.

| Component | Project setting |
| --- | --- |
| Rendering | URP 17.3.0, Vulkan, Linear, 4× MSAA, render scale 1 |
| XR | OpenXR 1.17.1, XR Hands 1.8.1, XR Management 4.6.0, Unity Meta OpenXR 2.5.1 |
| Other packages | Input System 1.19.0, XR Interaction Toolkit 3.5.1, Newtonsoft JSON 3.2.2, Test Framework 1.6.0 |
| Android | ARM64 IL2CPP, minimum API 32, target API 34, package `com.ghostlab.workbench` |
| Editor toolchain | NDK 27.2.12479018, OpenJDK 17.0.18, SDK build tools 36.0.0 |

Open `Assets/GhostLab/Scenes/GhostLabMain.unity`. **GhostLab → Set up owned scene** updates the project-owned scene root. **GhostLab → Build Android APK** creates `Builds/GhostLab.apk`. For batch mode, run the following commands one at a time from the repository root.

```powershell
.\tools\Verify.ps1 -Action EditTests
.\tools\Verify.ps1 -Action PlayTests
.\tools\Verify.ps1 -Action Build
python tools/quest/package_kit.py Builds
.\tools\quest\Quest-FirstUse.ps1 -Action Install -Apk .\Builds\GhostLab.apk
```

The project opens offline examples and saved cards without a robot. Hand tracking, headset developer mode and USB debugging are needed for hands-on sideload testing. Use **Recenter** to face the bench. The headset saves its drafts, recorded clips, pinned originals and review notes in its app-specific GhostLab folder. An update install preserves them. [Company kit instructions](../tools/quest/START-EN.txt) · [Live observation](SO101_PROTOCOL.md) · [Motion notes](MOTION_NOTES.md)
