# Devpost image gallery

Upload the six JPEGs in numerical order: overview, hand interaction, slow replay,
real-robot comparison, saved observation and offline recovery. Use **01** as the
project cover. All are 1800 × 1200 (3:2), smaller than 5 MB each. Five show native
Quest 2 captures of GhostLab 0.6.9; image 04 pairs a native capture with the original
robot camera recording. English titles and captions sit outside the preserved views.

## 01 — Robot motion, ready to revisit

![GhostLab workbench and timestamped Meta example notes](01-ghostlab-cover.jpg)

Review recorded robot motion in VR with your hands. The bundled Meta notes link each observation to a measured joint event.

## 02 — Point, then press

![Tracked fingertip, highlighted gripper note and Ready to press cue](02-control-with-your-hands.jpg)

Point at a motion note. The tracked fingertip, highlighted target and Ready to press cue guide a direct finger press.

## 03 — Replay the moment

![A highlighted gripper during a quarter-speed replay](03-replay-the-moment.jpg)

Select a timestamp and replay the highlighted joint at 0.25x. The gripper pulses at its recorded reversal.

## 04 — Same motion. Two views

![A Quest gripper replay beside the aligned camera view of the physical SO-101](04-real-robot-and-vr.jpg)

Compare the recorded SO-101 camera view with the same policy run in VR. Camera frames are matched by control time; the teal tip trail remains an estimate.

## 05 — Keep an observation

![Moment saved and the Gripper reversal review card](05-save-an-observation.jpg)

Save this moment creates a named review card. Reopen it to return to the original event and its short replay interval.

## 06 — Return to the same context

![Restored recording, selected range, cursor and playback speed](06-return-offline.jpg)

After an offline restart, the original recording returns with the saved 13.7-20.3s range, 20.3s cursor and 0.25x speed.

## Provenance

The footage was recorded by Chanseok. The source clip, time, dimensions, byte size
and checksum for each JPEG are recorded in [manifest.json](manifest.json).
The source capture includes peripheral cropping; no missing app UI was reconstructed.
Image 02 shows the tracked hand and a press-ready target before selection. Image 04
uses Quest frame 516 from the accepted scene-4 excerpt and frame 98 of the camera
sequence already aligned for the demo. The source recording is
`rollout_main012_1008_004335`; the target control time is about 4.225 seconds.
The camera match is within 16.7 ms across the aligned sequence; the Quest start was
aligned to its visible replay status, with one status refresh of uncertainty.
The manifest retains both input hashes, frame indices and that alignment limit.
Offline state was corroborated by the device records retained with scene 7, not
inferred solely from its screenshot. The teal tip trail remains a kinematic estimate.

The gallery can be rebuilt with [the extraction tool](../../tools/media/build_devpost_gallery.py).
See [the complete demo record](../DEMO_VIDEO_0.6.9.md) and
[the video on YouTube](https://youtu.be/VDlE2IB0s1Q).
