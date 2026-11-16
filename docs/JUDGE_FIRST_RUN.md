# First use on Quest

GhostLab is for people who want to inspect what a robot arm did, after teleoperation or a learned-policy run, and keep a review they can open later. The bundled SO-101 recording, a learned policy picking up a can and standing it on a coaster, makes the review available on the headset alone. Seat the participant at a comfortable height, with hand tracking enabled.

## Independent participant task

> Find a moment when the robot changes direction and save it.

Give the participant only this sentence. Keep the guided demonstration below with the facilitator. Start the timer when the workbench appears. Mark the first hesitation, first row or time selected, and any assistance. After the task, ask “Which joint changed, and what did it do?” Record the response in their own words. Close and reopen the app, then ask the participant to find their saved result. Record its range, tag, source label, total time and whether they recovered the correct card. [Observer form](../tools/quest/OBSERVER-EN.txt)

## Guided demonstration

A four-step guide is available in the **0.6.10 source candidate**: select a note, replay it, save it and reopen the new card. The current step and next action appear in the information panel. After completing the flow, the guide stays hidden on later visits. The Competition channel's last recorded upload is 0.6.9, which has the same controls without this progress indicator.

A first launch opens the example run with two timestamp notes beside the arm. Move the white fingertip dot onto a note. When it lights up, touch thumb to index, then open over it. The guide beside the timestamps shows when to reach, pinch and release. On a headset that has already been used, **Try motion notes** opens the same notes. At **4.21s**, the gripper changes from opening to closing at 59.6% open. At **12.61s**, the wrist bend reverses at −74.4°. Pinch **Replay moment** on the front row. The measured joint stays highlighted through the slow replay and pulses at the note's time. After **Replay finished**, pinch **Save this moment** at that same position. Open the new named card to restore its original event and short interval. **Review tools → Set start / Set end** selects your own range. **Saved reviews → Save range** keeps it on this headset. Reopen the saved card to inspect the same motion again.

**Meta · Example** identifies the bundled result. **On-device analysis** identifies a new range analyzed offline. A paired GX10 can generate a **Meta · Saved** result for a new range. The USB kit is ready for a later independent Quest 3/3S test. Competition-channel installation from another account requires a separate session. [Installation instructions](../tools/quest/START-EN.txt)

## Competition material

The office-hours listings informed the one-task observation, the timestamp-sized hand targets, and the opening shot of the demo. The recording context, saved result and supported hardware are explicit in the submission description. [Office hours](https://start-developer-competition-26.devpost.com/details/webinars-office-hours) · [Competition FAQ](https://start-developer-competition-26.devpost.com/details/faqs) · [Judging criteria](https://start-developer-competition-26.devpost.com/details/judging)
