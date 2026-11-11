# GhostLab

GhostLab is a hands-only Quest workbench for reviewing robot motion after teleoperation. Choose a timestamp to see a recorded SO-101 joint change direction. Replay that moment slowly, save a range, and reopen it later. A real, roughly 60-second recording and two Meta motion notes ship with the app.

Download the APK and English first-use kit from the [0.6.2 release](https://github.com/goodboychan/GhostLab/releases/tag/v0.6.2). The [37-second 0.6.1 demonstration](https://github.com/goodboychan/GhostLab/releases/download/v0.6.1/GhostLab-0.6.1-Review-and-Pinch.mp4) shows the previous button layout.

## First run

1. Sit facing the workbench. Move the white dot between your thumb and index finger onto **Recenter**. When the button lights up, touch those fingertips together, then open them over the same button.
2. Open **Try motion notes** and pinch either English note. The card identifies the joint and the original clip time.
3. Use the green **Replay moment** button at the front of the bench. It shows **Pause** during the slow replay. The selected joint pulses at the event.
4. When the replay ends, pinch **Save this moment** in the same spot. The shelf opens on a card named for the joint, event and original time. Reopen it to return to the event at 0.25×. For a custom interval use **Review tools → Set start / Set end**, then **Saved reviews → Save range**.

The example, review tools and saved cards work offline. A paired GX10 can request new English notes from Meta. The company kit uses the offline example and on-device analysis for new ranges.

## Live and simulated motion

- **Live monitor** shows the desk through passthrough and the measured Follower pose beside it. On a configured GX10, **Record 20s** captures a clip and **Wrist camera** shows the OpenMV feed. The live connection reads telemetry.
- **Recorded run** opens a local clip or the bundled SO-101 recording. The model estimates the fixed-jaw tip. The amber skeleton shows the logged target channel when one exists.
- **Simulation** opens the virtual DemoArm exercises. **Meta loop** draws a 12-second simulated stroke.

## Build and test

Open the repository root in **Unity 6000.3.28f1** with Android Build Support, its SDK/NDK and OpenJDK. Use the scene `Assets/GhostLab/Scenes/GhostLabMain.unity`. On Windows, run `.\tools\Verify.ps1 -Action EditTests`, then `PlayTests` and `Build`. The Android output is `Builds/GhostLab.apk`. Current release **0.6.2**, Android version code **19**.

[Setup](docs/SETUP_WINDOWS.md) · [Recording and review](docs/SO101_CLIPS.md) · [Motion notes and deployment](docs/MOTION_NOTES.md) · [First use](docs/JUDGE_FIRST_RUN.md) · [Test results](docs/TEST_RESULTS.md) · [Third-party notices](THIRD_PARTY_NOTICES.md)
