# Devpost image gallery

Upload the four JPEGs in numerical order. Use **01** as the project cover. All are
1800 × 1200 (3:2), smaller than 5 MB each, and show native Quest 2 captures of
GhostLab 0.6.9. The English titles and captions in the margin are editorial;
the application viewport is preserved.

## 01 — Robot motion, ready to revisit

![GhostLab workbench and timestamped Meta example notes](01-ghostlab-cover.jpg)

Review recorded robot motion in VR with your hands. The bundled Meta notes link each observation to a measured joint event.

## 02 — Replay the moment

![A highlighted gripper during a quarter-speed replay](02-replay-the-moment.jpg)

Select a timestamp and replay the highlighted joint at 0.25x. The gripper pulses at its recorded reversal.

## 03 — Keep an observation

![Moment saved and the Gripper reversal review card](03-save-an-observation.jpg)

Save this moment creates a named review card. Reopen it to return to the original event and its short replay interval.

## 04 — Return to the same context

![Restored recording, selected range, cursor and playback speed](04-return-offline.jpg)

After an offline restart, the original recording returns with the saved 13.7-20.3s range, 20.3s cursor and 0.25x speed.

## Provenance

The footage was recorded by Chanseok. The source clip, time, dimensions, byte size
and checksum for each JPEG are recorded in [manifest.json](manifest.json).
The source capture includes peripheral cropping; no missing app UI was reconstructed.
Offline state was corroborated by the device records retained with scene 7, not
inferred solely from its screenshot. The teal tip trail remains a kinematic estimate.

The gallery can be rebuilt with [the extraction tool](../../tools/media/build_devpost_gallery.py).
See [the complete demo record](../DEMO_VIDEO_0.6.9.md) and
[the video on YouTube](https://youtu.be/VDlE2IB0s1Q).
