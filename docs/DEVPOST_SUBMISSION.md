# Devpost submission draft

Draft for the Meta VR Start Developer Competition 2026 form, written against build **0.6.9 (version code 26)**, which opens directly on the example recording, adds finger presses, and refines the visuals (gradient backdrop, thinner amber target, brighter selected tip path drawn without overlap, note cards clear of the gripper). It is the current build on the `Competition` release channel (uploaded November 15, 2026). Fields marked **TODO** need the owner's input. The deadline is November 18, 2026, 12:00 PM PT.

The bundled example is `rollout_main012_1008_004335`: a successful run of a learned ACT policy, not a teleoperated demonstration (source `episode.json`). Keep that distinction in every field. It comes from the same bench, task and follower calibration workspace as the public demonstration dataset `chans/quantgate-so101-coaster`, run with QuantGate engine VC-020 (INT8, "old policy"). The owner confirmed on November 14, 2026 that this policy was trained on the dataset's 80-episode train split, so the text may say the bundled run comes from a policy trained on those public demonstrations.

## Submission name

GhostLab

## Tagline

Review what your robot arm actually did, with your hands: pinch a moment, replay the joint slowly, and save it to revisit later.

## Track and division

- Track: **Productivity**
- Division: **New Experience**. The project was conceived and built after September 24, 2026 (first product brief dated November 6, 2026).

## Description

### Inspiration

Low-cost arms such as the SO-101 learn from teleoperated demonstrations, then run learned policies on their own. On our bench we recorded 120 demonstrations of one task, published them on Hugging Face, and trained an ACT policy on 80 of them. After each run, someone must work out what the arm actually did, usually by scrubbing video and joint plots. We wanted that review in 3D, at arm's length, with hands.

### What it does

GhostLab is a seated, hands-only Quest workbench for reviewing recorded robot motion.

- Pinch a timestamp card. GhostLab jumps to the moment a measured joint changed direction and highlights that joint on a 3D model of the SO-101.
- Replay the moment at quarter speed. The joint pulses at the event, and a teal trace shows the estimated tip path around it.
- Save the moment, or your own range with a tag. Saved reviews reopen offline with their source, range, cursor and speed.

The app opens on a real 60-second SO-101 run (1,797 samples): our ACT policy picks up a cola can and stands it upright on a coaster. Two example notes ship with it, so the whole review works on the headset alone. GhostLab only reads recorded data and never sends commands to a robot.

### How we built it

Unity 6 with OpenXR and XR Hands, no controllers. The review logic is a pure C# core covered by 100 EditMode and 38 PlayMode tests. The event detector reports a reversal only when the joint moves at least 8° (or 8 points of gripper travel) on both sides, and it never interpolates across gaps in the recording.

Python tools import the recording, check the joint mapping on the physical bench, and run an optional lab workstation streaming read-only telemetry and a wrist camera. When that workstation is paired, Meta's Muse Ember model writes English notes from up to four measured facts. Every verb and number must match its event, or the note is rejected.

### Challenges we ran into

- **Reliable pinch selection.** We use pinch hysteresis, require an open hand after tracking loss, and select on release over the same target. Our first tester found the gesture unclear, so we added a fingertip illustration and step cues.
- **Honest estimates.** The tip path comes from forward kinematics. A holdout measurement on the real arm showed up to 18 cm of error, so the interface labels it an estimate.
- **Never losing a review.** Saves are staged, validated and published atomically, with a previous good copy kept.

### What's next

- Place the workbench on the user's real desk in passthrough and scrub time by grabbing the tip trail.
- Open episodes from our public demonstration dataset beside policy runs, then add robots such as the Franka Panda and bimanual OpenArm.
- Explore AI-assisted review with Muse Ember: timestamped suggestions that people confirm or revise in VR and export as feedback for reward-learning experiments, starting in simulation.

## Hand interactions (optional field)

GhostLab is fully usable with hands only, and every control sits within a seated reach.

- **Cursor.** A white dot between the thumb and index tips shows what you are aiming at. It turns mint when a target lights up.
- **Select.** Touch thumb to index, hold briefly, then open over the same target. Moving off before opening cancels, so a hand that is still travelling cannot trigger a jump.
- **Press.** Point with your index finger and push into a nearby button or timestamp card, like a physical key. A press only counts when the finger comes from the front in a steady pointing pose, so an open hand reaching to pinch does not press by accident. Pull back before the next press, so one touch never activates a button twice.
- **Drag.** Keep the pinch closed on the timeline marker to scrub, then open to leave it there.
- **Reliability.** A pinch starts at 22 mm and ends at 33 mm. After tracking loss, the hand must stay open for 120 ms before a new pinch counts. Each hand has its own hover, and only one hand owns a drag.
- **Teaching.** A small fingertip illustration beside the timestamps animates the current step, with matching English cues and short sounds on press, release and save.

What excites us about VR: robots increasingly learn from human demonstrations. VR lets the person who taught the robot sit next to what it actually did and mark what to keep with the same hands.

## Testing instructions

1. Open the invite link on a phone or computer, sign in with a Meta account, join the channel and choose **Install on headset**: https://www.meta.com/s/caSHme36e
2. Enable hand tracking and sit at a desk or table. Controllers are not needed.
3. The app opens on the example run, **Policy run · Can to coaster**, with two timestamp cards beside the arm. Your cursor is the white dot between your thumb and index finger. If the bench is not in front of you, move the dot onto **Recenter**, touch thumb to index, then open your fingers over the button.
4. Select either timestamp card the same way, or point with your index finger and press it: **4.21s · Gripper** or **12.61s · Wrist bend**.
5. Select the green **Replay moment** button at the front of the bench. The highlighted joint replays at 0.25× and pulses at the event.
6. When the replay finishes, select **Save this moment** in the same spot. A named card appears on the shelf.
7. Close the app, reopen it (it works offline), open **Saved reviews** and select your card to return to the same moment.

Optional: **Review tools → Set start / Set end**, then **Saved reviews → Save range**, saves your own interval with a tag. **More** opens two extra virtual exercises, **Simulation** and **Meta loop**.

Live telemetry and the wrist camera appear only on headsets paired with our lab workstation and SO-101 arm.

## Built with

Unity, C#, OpenXR, XR Hands, Universal Render Pipeline, Meta Quest, Python, Meta Model API, Muse Ember, SO-101, LeRobot, Hugging Face

## "Try it out" links

Use the first two links for installation and code. The video and dataset are additional project references.

| Link label | URL |
| --- | --- |
| Try GhostLab on Quest | https://www.meta.com/s/caSHme36e |
| Source code | https://github.com/goodboychan/GhostLab |
| Watch the demo (2:53) | https://youtu.be/VDlE2IB0s1Q |
| Public SO-101 demonstrations | https://huggingface.co/datasets/chans/quantgate-so101-coaster |

The Quest link opens the Competition release channel and requires a Meta account. The source repository was still private when checked on November 15, 2026. **TODO:** the owner plans to make it public; verify anonymous access before submitting the source link. The dataset contains 120 teleoperated demonstrations of the can-to-coaster task, in LeRobot v3.0 format under CC BY 4.0.

## Image gallery

Upload the six images below in order, using image 01 as the cover: overview, hand interaction, slow replay, real-robot comparison, saved observation and offline recovery. Each is a 1800 × 1200 JPEG (3:2) smaller than 5 MB. English titles are placed outside the preserved Quest and camera views.

| Order | Image | Caption |
| --- | --- | --- |
| 1 | [Robot motion, ready to revisit](gallery/01-ghostlab-cover.jpg) | Review recorded robot motion in VR with your hands. The bundled Meta notes link each observation to a measured joint event. |
| 2 | [Point, then press](gallery/02-control-with-your-hands.jpg) | Point at a motion note. The tracked fingertip, highlighted target and Ready to press cue guide a direct finger press. |
| 3 | [Replay the moment](gallery/03-replay-the-moment.jpg) | Select a timestamp and replay the highlighted joint at 0.25x. The gripper pulses at its recorded reversal. |
| 4 | [Same motion. Two views](gallery/04-real-robot-and-vr.jpg) | Compare the recorded SO-101 camera view with the same policy run in VR. Camera frames are matched by control time; the teal tip trail remains an estimate. |
| 5 | [Keep an observation](gallery/05-save-an-observation.jpg) | Save this moment creates a named review card. Reopen it to return to the original event and its short replay interval. |
| 6 | [Return to the same context](gallery/06-return-offline.jpg) | After an offline restart, the original recording returns with the saved 13.7-20.3s range, 20.3s cursor and 0.25x speed. |

[Gallery preview and provenance](gallery/README.md)

## Remaining fields

- Target launch date: **TODO**
- Team members (name, email, role): **TODO**
