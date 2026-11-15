# GhostLab

GhostLab is a hands-only Quest workbench for reviewing what a robot arm actually did, whether it was teleoperated or running a learned policy. Choose a timestamp to see a recorded SO-101 joint change direction. Replay that moment slowly, save a range, and reopen it later. The app ships with a real, roughly 60-second run of a learned ACT policy that picks up a cola can and stands it on a coaster, plus two Meta motion notes.

The current source is **0.6.9 (build 26)**, with stabilized finger presses and presentation refinements. See the [Quest 2 acceptance results](docs/PUSH_INPUT_0.6.9.md) and [173-second demo notes](docs/DEMO_VIDEO_0.6.9.md). The older APK and English first-use kit remain available in the [0.6.2 release](https://github.com/goodboychan/GhostLab/releases/tag/v0.6.2); the [37-second 0.6.1 demonstration](https://github.com/goodboychan/GhostLab/releases/download/v0.6.1/GhostLab-0.6.1-Review-and-Pinch.mp4) shows the previous button layout.

## First run

1. Sit facing the workbench. Move the white dot between your thumb and index finger onto **Recenter**. When the button lights up, touch those fingertips together, then open them over the same button.
2. A first launch opens the example run, **Policy run · Can to coaster**, with two English notes beside the arm. Pinch either note, or point with your index finger, press it from the front and withdraw. The card identifies the joint and the original clip time. Later launches reopen where you left off, and **Try motion notes** brings the notes back.
3. Use the green **Replay moment** button at the front of the bench. It shows **Pause** during the slow replay. The selected joint pulses at the event.
4. When the replay ends, pinch **Save this moment** in the same spot. The shelf opens on a card named for the joint, event and original time. Reopen it to return to the event at 0.25×. For a custom interval use **Review tools → Set start / Set end**, then **Saved reviews → Save range**.

The example, review tools and saved cards work offline. A paired GX10 can request new English notes from Meta. The company kit uses the offline example and on-device analysis for new ranges.

## Live and simulated motion

- **Live monitor** appears only on a headset paired with the lab GX10. It shows the desk through passthrough and the measured Follower pose beside it. On a configured GX10, **Record 20s** captures a clip and **Wrist camera** shows the OpenMV feed. The live connection reads telemetry.
- **Recorded run** opens a local clip or the bundled SO-101 recording. The model estimates the fixed-jaw tip. The amber skeleton shows the logged target channel when one exists.
- **More** on the front row of a recording opens **Simulation**, the virtual DemoArm exercises, and **Meta loop**, a 12-second simulated stroke.

## Build and test

Open the repository root in **Unity 6000.3.28f1** with Android Build Support, its SDK/NDK and OpenJDK. Use the scene `Assets/GhostLab/Scenes/GhostLabMain.unity`. On Windows, run `.\tools\Verify.ps1 -Action EditTests`, then `PlayTests` and `Build`. The Android output is `Builds/GhostLab.apk`. Current source version **0.6.9**, Android version code **26**.

[Setup](docs/SETUP_WINDOWS.md) · [Recording and review](docs/SO101_CLIPS.md) · [Motion notes and deployment](docs/MOTION_NOTES.md) · [First use](docs/JUDGE_FIRST_RUN.md) · [Test results](docs/TEST_RESULTS.md) · [Third-party notices](THIRD_PARTY_NOTICES.md)

[Devpost draft](docs/DEVPOST_SUBMISSION.md) · [YouTube description](docs/YOUTUBE_DESCRIPTION.md)
