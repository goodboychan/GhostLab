# YouTube copy — GhostLab 0.6.9

Video: [GhostLab | Review Robot Motion in VR with Meta Quest and SO-101](https://youtu.be/N_KHN0hDETw)

## Title

GhostLab | Review Robot Motion in VR with Meta Quest and SO-101

## Description

What did the robot actually do? GhostLab lets you explore recorded SO-101 motion in 3D on Meta Quest, using your hands to move through time.

I'm Chanseok. This idea started while I was teleoperating an SO-101. I recorded 120 demonstrations of a can-to-coaster task, published them on Hugging Face, and trained an ACT policy on 80 of them. GhostLab grew from wanting to inspect the robot's resulting motion inside a virtual workspace.

This demo follows a real 60-second execution of that learned policy, recorded as 1,797 samples. Select a timestamped motion note, see the relevant joint highlighted, replay the moment at quarter speed, and save it for later.

In the video:

- Press a motion note with your finger to jump to its moment.
- Replay the highlighted joint, then choose Save this moment.
- Pinch and drag the timeline marker to select a custom range.
- Save and reopen reviews offline, preserving the range, cursor and playback speed.
- Explore two bundled motion notes generated with Meta Muse Ember.

The Meta example notes are included with the app. New offline selections use on-device motion analysis; new Meta-generated notes are available through a paired lab gateway. The teal tip trail is a forward-kinematics estimate. Reviewing the bundled recording requires no connected robot.

Captured on Meta Quest 2. Built with Unity, OpenXR and XR Hands. Narrated by Chanseok, with English captions included in the video.

00:00 Find the moment
00:12 From demonstrations to review
00:32 A real run on Quest
00:48 Select a note and replay
01:12 Keep the observation
01:35 Choose a range offline
02:02 Return to the same context
02:23 The Meta example
02:42 Find. Replay. Keep.

Source code: https://github.com/goodboychan/GhostLab
Devpost project: https://devpost.com/software/ghostlab-ximb0c
Demonstration dataset: https://huggingface.co/datasets/chans/quantgate-so101-coaster

Demonstration montage: chans/quantgate-so101-coaster, by Chanseok, CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/).
Policy execution footage: separately recorded ACT rollout by Chanseok.

#GhostLab #Robotics #MetaQuest

## Publishing notes

- Copy the Description section into YouTube. The title is a separate field.
- The latest 4K master is `GhostLab-Demo-02m53s-EN-4K-Logo-LargeText.mp4` (r5), with the transparent PNG emblem above the corner wordmark in every scene and larger captions, titles and labels. See [the demo notes](DEMO_VIDEO_0.6.9.md). Earlier exports remain available.
- The video URL at the top is the latest upload recorded in the [submission notes](DEVPOST_SUBMISSION.md).
- The owner plans to make the repository public; retain the source link and check anonymous access before sharing the video publicly.
- English captions are already burned in. Do not enable a duplicate caption track over them.
- The video URL is linked from the README and [the Devpost submission](https://devpost.com/software/ghostlab-ximb0c).
