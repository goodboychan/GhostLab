<p align="center">
  <img src="docs/assets/ghostlab-logo.png" alt="GhostLab: a robot arm and its motion echo inside a G" width="260">
</p>

<p align="center"><strong>Find the moment. Replay it. Keep the review.</strong></p>

<p align="center">
  <a href="docs/REVIEW_POLISH_0.6.10.md"><img alt="Version 0.6.10" src="https://img.shields.io/badge/version-0.6.10-0E7668"></a>
  <a href="docs/REVIEW_POLISH_0.6.10.md"><img alt="Tested on Quest 2" src="https://img.shields.io/badge/Quest_2-tested-0866FF"></a>
  <a href="#hand-controls"><img alt="Hands only" src="https://img.shields.io/badge/input-hands_only-26BFA9"></a>
  <a href="docs/REVIEW_POLISH_0.6.10.md"><img alt="151 Unity tests passed locally" src="https://img.shields.io/badge/Unity_tests-151_passed_locally-2E7D32"></a>
  <br>
  <a href="docs/SETUP_WINDOWS.md"><img alt="Unity 6 and OpenXR" src="https://img.shields.io/badge/Unity_6-OpenXR-11191F"></a>
  <a href="docs/MOTION_NOTES.md"><img alt="Motion notes with Meta Muse Ember" src="https://img.shields.io/badge/motion_notes-Meta_Muse_Ember-4B5AC8"></a>
  <a href="https://huggingface.co/datasets/chans/quantgate-so101-coaster"><img alt="120 public SO-101 demonstrations" src="https://img.shields.io/badge/SO--101-120_public_demos-FFD21E"></a>
  <br>
  <a href="https://youtu.be/N_KHN0hDETw"><img alt="Watch the latest demo: 2 minutes 53 seconds" src="https://img.shields.io/badge/YouTube-2m_53s-FF0000?logo=youtube&amp;logoColor=white"></a>
  <a href="https://devpost.com/software/ghostlab-ximb0c"><img alt="View the GhostLab submission on Devpost" src="https://img.shields.io/badge/Devpost-submission-003E54?logo=devpost&amp;logoColor=white"></a>
</p>

<p align="center">
  <a href="https://www.meta.com/s/caSHme36e">Try on Quest</a> ·
  <a href="https://youtu.be/N_KHN0hDETw">Watch the demo</a> ·
  <a href="https://devpost.com/software/ghostlab-ximb0c">Devpost submission</a> ·
  <a href="#try-it-on-quest">Quick start</a> ·
  <a href="https://huggingface.co/datasets/chans/quantgate-so101-coaster">Dataset</a> ·
  <a href="#build-and-test">Build from source</a>
</p>

<p align="center">
  <a href="https://youtu.be/N_KHN0hDETw"><img src="docs/assets/ghostlab-demo.jpg" alt="Watch GhostLab on YouTube: an SO-101 arm, its estimated tip trail and two timestamped motion notes" width="760"></a><br>
  <sub>Watch the latest 2:53 demo. A real policy run, ready to inspect in VR. Native Quest 2 capture.</sub>
</p>

<p align="center">
  <img src="docs/assets/ghostlab-preview.gif" alt="A gripper moment replays slowly, highlights the joint, and ends with Save this moment" width="760"><br>
  <sub>Replay the highlighted joint at 0.25×, then keep the moment. A 12-second excerpt from the headset.</sub>
</p>

# GhostLab — review robot motion in VR

**What did the robot actually do?** GhostLab gives you a hands-only workbench on Meta Quest for examining recorded SO-101 motion. Choose a timestamp, inspect the relevant joint, replay it slowly and keep a review you can return to later.

Built by **Chanseok**, the project began while teleoperating an SO-101. We recorded 120 demonstrations, published them on Hugging Face and trained an ACT policy on 80 of them. GhostLab brings the resulting motion into a virtual workspace, where your hands can move through time.

## What you can do

| Action | What happens |
| --- | --- |
| **Select a motion note** | Jump to its recorded time and highlight the joint that changed direction. |
| **Replay moment** | Watch a short interval at quarter speed. The joint pulses at the event. |
| **Save this moment** | Keep a named card with the event, source and replay interval. |
| **Choose your own range** | Drag the timeline, set the start and end, pick a tag and save. |
| **Return offline** | Reopen a saved review with the same range, cursor and speed. |

The bundled recording and two example notes work on the headset alone, with no robot or API key required.

## Try it on Quest

Join the **[Competition release channel](https://www.meta.com/s/caSHme36e)** with your Meta account and install GhostLab on your headset. Enable hand tracking and sit comfortably at a desk or table.

The channel build is **0.6.10**, uploaded on November 16, 2026. It adds a four-step review guide, quieter controls during replay and a highlighted saved card. [Verification](docs/REVIEW_POLISH_0.6.10.md)

1. Face the workbench. Use **Recenter** if it is not in front of you.
2. The first launch opens **Policy run · Can to coaster**. Select **4.21s · Gripper** by finger press or pinch. On later visits, **Try motion notes** opens the example notes.
3. Select **Replay moment** on the front row. Lower your hand and watch the highlighted joint.
4. After the replay stops at **5.41s**, the same button becomes **Save this moment**. Select it to keep the observation.
5. Reopen the named card in **Saved reviews**, including after an offline restart.

For a custom interval, choose **Review tools → Set start / Set end**, then **Saved reviews → Save range**.

[First-use guide and observer task](docs/JUDGE_FIRST_RUN.md) · [USB installation](tools/quest/START-EN.txt)

### Hand controls

- **Press:** point with your index finger, approach a button from the front, push through it and withdraw before the next press. The fingertip dot and target turn teal when ready.
- **Pinch:** move the white dot onto a target, touch thumb to index and open over that same target to select it.
- **Scrub:** keep the white timeline marker pinched while dragging, then release to leave it at the chosen time.

## From demonstrations to a real run

The app includes **60 seconds and 1,797 samples** from `rollout_main012_1008_004335`: a learned ACT policy picking up a cola can and standing it upright on a coaster. That policy was trained on 80 of the 120 public demonstrations from the same task.

[Public demonstration dataset](https://huggingface.co/datasets/chans/quantgate-so101-coaster) · [Related QuantGate project](https://github.com/goodboychan/nebius-physical-ai) · [Recording format and import](docs/SO101_CLIPS.md)

The teal tip trail is a forward-kinematics estimate. Physical holdout checks found errors up to 18 cm, so the interface labels it as estimated. The amber skeleton, when present, is the logged target channel and remains unverified. GhostLab reads recorded motion and live telemetry; it does not command the physical arm.

## Motion notes with Meta Muse Ember

Notes connect a short English explanation to a measured joint event and an exact clip time. Select the time to inspect it, replay the moment and save the observation.

| Mode | Available behavior |
| --- | --- |
| **Meta · Example** | Two bundled Meta-generated notes, available offline. |
| **On-device analysis** | New ranges analyzed locally on the headset. |
| **Meta · Saved** | New English notes requested through a paired lab GX10 gateway. |

The public first-use experience includes the offline example. New Meta generation requires the paired gateway; public HTTPS deployment is prepared separately. [Motion notes and deployment](docs/MOTION_NOTES.md)

## Live observation and extra scenes

On a headset paired with the lab GX10, **Live monitor** shows the physical desk through passthrough and the measured Follower pose beside it. **Record 20s** captures a local clip, and **Wrist camera** displays the OpenMV feed. The connection is read-only.

**More** also opens the virtual **Simulation** exercises and a 12-second **Meta loop** stroke. These are separate from the recorded policy run.

## Current status

- **Channel build:** 0.6.10, Android version code 27, uploaded to the Competition channel on November 16, 2026. Adds review guidance, saved-card emphasis, interior reversal detection and exact final-sample playback bounds.
- **Checks:** 111 EditMode and 40 PlayMode tests passed on November 16, 2026. The existing user confirmed the new guidance, visual emphasis and saved-card reopen on Quest 2. All 18 existing saved files survived the update, and guide completion persisted after restart. [Current verification](docs/REVIEW_POLISH_0.6.10.md)
- **Previous device acceptance:** both-hand presses, saving and timeline pinch were confirmed on 0.6.9. [Acceptance record](docs/PUSH_INPUT_0.6.9.md)
- **Independent use:** the Quest 3/3S first-user trial and installation through another Meta account remain separate checks.
- **Demo:** a 2:53 edit with human narration, English captions and native headset footage. Scene 3 uses 0.6.8; scenes 4–9 use 0.6.9, so the 0.6.10 review guide does not appear in it. [Media verification](docs/DEMO_VIDEO_0.6.9.md)
- **Submission:** submitted to the Meta VR Start Developer Competition 2026 on November 15, 2026. [View on Devpost](https://devpost.com/software/ghostlab-ximb0c)

The older **[0.6.2 APK and first-use kit](https://github.com/goodboychan/GhostLab/releases/tag/v0.6.2)** remain available as a historical release.

## Build and test

Open this repository in **Unity 6000.3.28f1**, with Android Build Support, SDK/NDK and OpenJDK installed. Use `Assets/GhostLab/Scenes/GhostLabMain.unity`.

Run these commands individually in Windows PowerShell:

```powershell
.\tools\Verify.ps1 -Action EditTests
.\tools\Verify.ps1 -Action PlayTests
.\tools\Verify.ps1 -Action Build
```

The development APK is written to `Builds/GhostLab.apk`. [Windows setup and store signing](docs/SETUP_WINDOWS.md)

## Repository guide

| Path | Purpose |
| --- | --- |
| [Runtime/Core](Assets/GhostLab/Runtime/Core) | Recording, evidence, replay and review logic. |
| [Runtime/Unity](Assets/GhostLab/Runtime/Unity) | Quest views, hands, persistence and live observation. |
| [Tests](Assets/GhostLab/Tests) | Unity EditMode and PlayMode checks. |
| [Motion notes tools](tools/motion_notes) | Paired gateway and deployment preparation. |
| [Voice studio](tools/voice_studio) | Scene narration recorder and spoken filming guide. |
| [Media tools](tools/media) | Reproducible 4K demo export. |
| [Quarto project page](docs/website/README.md) | English and Korean QMD, shared page styles and local images for the project website. |
| [Documentation](docs) | Setup, data, validation and submission material. |

[Submission notes](docs/DEVPOST_SUBMISSION.md) · [Image gallery](docs/gallery/README.md) · [YouTube description](docs/YOUTUBE_DESCRIPTION.md) · [Third-party notices](THIRD_PARTY_NOTICES.md) · [Visual asset provenance](docs/assets/README.md)
