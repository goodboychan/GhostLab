# GhostLab 0.6.9 — final demo

The current local upload master is r5, with the transparent PNG logo and larger editorial
text. It builds on the approved r3 edit: native Quest footage, Chanseok's narration,
English captions, demonstration footage and a recorded ACT policy execution.
[Watch the latest submitted video on YouTube](https://youtu.be/N_KHN0hDETw) ·
[View the Devpost submission](https://devpost.com/software/ghostlab-ximb0c).
The video and production audio remain external media artifacts, outside the source checkout.

## Final artifact

| Field | Verified value |
| --- | --- |
| File | `GhostLab-Demo-0.6.9-r3/GhostLab-Demo-02m53s-EN.mp4` |
| Duration | 173.000 seconds (2:53) |
| Picture | 1920 × 1080, 30 fps, 5,190 frames, H.264 |
| Sound | Stereo AAC |
| Size | 80,527,803 bytes |
| SHA-256 | `ebbd20d8875afe3fc51bf582ec5b324017dc56efa001d6e517b09c7a91d71353` |
| Integrated loudness | −14.01 LUFS |
| True peak | −2.50 dBTP |
| Loudness range | 3.5 LU |

Loudness was measured from the decoded AAC in the final MP4, after mixing narration and app
sound. App sound sits below the narration. A quiet noise bed covers the silence between takes;
no third-party music is used. All 55 approved English caption cues retain their text and timing.
Nine waveform comparisons against the mastered narration have zero-lag correlation above 0.9995.

## 4K upload export

The owner requested a 4K version after approving r3. The original picture is upscaled;
captions, chapter labels, titles and credits are rendered again at 3840 × 2160 from
the approved ASS file. The 55 caption cues and their timings are unchanged.

| Field | Verified value |
| --- | --- |
| File | `GhostLab-Demo-0.6.9-r3-4K/GhostLab-Demo-02m53s-EN-4K.mp4` |
| Duration | 173.000 seconds (2:53) |
| Picture | 3840 × 2160, 30 fps, 5,190 frames, H.264 |
| Size | 262,873,394 bytes |
| SHA-256 | `4613daf20a9277d42b081c466138c4a1ff7a27b7a0398ee8d9cc7f40b62aa7b4` |
| Integrated loudness | −14.01 LUFS |
| True peak | −2.50 dBTP |

The final 4K MP4 decoded successfully. Its copied AAC packet hash matches r3 exactly:
`5f2bcd4eb357f8b6227cbee637f1e1600b892ebe2011edf9eca67b5a8b7a980a`.
The final mix remains unchanged. [Export tool and instructions](../tools/media/README.md)

## Logo edition — r4, 4K

The owner requested the logo above the corner GhostLab wordmark in every scene.
The r4 export retains the r3 edit and overlays the supplied emblem for the full
173 seconds. A small warm-white backing keeps the original dark-green logo legible;
the corner wordmark moves down within the existing header margin.

| Field | Verified value |
| --- | --- |
| File | `GhostLab-Demo-0.6.9-r4-4K/GhostLab-Demo-02m53s-EN-4K-Logo.mp4` |
| Duration and picture | 173.000 seconds, 3840 × 2160, 30 fps, 5,190 frames |
| Size | 263,444,988 bytes |
| SHA-256 | `c8d89e36d502cb9dda662ba56c3d382b77a58e46c01d5e45d8db1dea59d76a1b` |
| Integrated loudness / true peak | −14.01 LUFS / −2.50 dBTP |

All frames decoded successfully. All 55 spoken-caption lines retain their text
and timing. The copied AAC packet hash still matches r3 exactly. The logo source,
crop and placement are recorded in the export's `VERIFICATION.json`.

## Transparent logo and larger text — r5, 4K

The owner requested PNG transparency and larger type. The r5 master removes the
warm-white rectangle and preserves the supplied logo's original colors and alpha.
Its emblem remains above the corner GhostLab wordmark throughout all nine scenes.

In the original ASS coordinate space, captions grow from 34 to 46 (35%), chapter
labels from 21 to 28, and the corner wordmark from 22 to 30. Titles, other graphic
labels and source credits grow by approximately 30%. Fixed text columns and
vertical spacing are adjusted for the larger type. The typography profile is
available as `--large-text` in the [export tool](../tools/media/README.md).

| Field | Verified value |
| --- | --- |
| File | `GhostLab-Demo-0.6.9-r5-4K/GhostLab-Demo-02m53s-EN-4K-Logo-LargeText.mp4` |
| Duration and picture | 173.000 seconds, 3840 × 2160, 30 fps, 5,190 frames |
| Size | 263,487,661 bytes |
| SHA-256 | `081340cb8a26d994bda869a180a8901e3c248181a6dc088b42810c0b51ba07b0` |
| Integrated loudness / true peak | −14.01 LUFS / −2.50 dBTP |

Every final frame decoded successfully. The 55 caption lines and their timing
remain identical to r3, and the copied AAC packet hash matches r3 exactly. An
isolated render of each caption checks its bounds: all 55 stay in the header,
with visible glyphs ending by y = 132 before the footage starts at y = 136 in
the 1080p layout coordinate space. Source footage is upscaled; editorial type
and the PNG overlay are rendered at 4K.

Fourteen frames extracted from the final MP4 cover all nine scenes, the two-line
captions, source credits, camera comparison and final frame. Visual review confirmed
the transparent emblem, readable larger type and complete ending URL. The export
retains `FINAL-SCENE-CHECK.jpg` and `CAPTION-BOUNDS.json` as local evidence.

Earlier exports and the [previous YouTube upload](https://youtu.be/VDlE2IB0s1Q)
remain available. The current submitted video is linked at the top of this page.
Use the r5 MP4 for the transparent-logo and larger-text edition.

## Footage and attribution

- The opening introduces the gripper replay, then Chanseok and the review workflow.
- At 00:12–00:24, a 3 × 3 montage uses nine teleoperated demonstration episodes from
  [chans/quantgate-so101-coaster](https://huggingface.co/datasets/chans/quantgate-so101-coaster),
  credited to Chanseok under CC BY 4.0.
- At 00:24–00:32, the overhead camera shows a separate learned-policy execution. Its credit
  reads **Policy rollout / Recorded ACT execution / Footage by Chanseok**. The dataset credit
  ends at 00:24.
- The gripper replay includes synchronized overhead footage from the same policy run. Camera
  frames were matched by recorded wall time; nearest-frame timestamp error is at most 16.7 ms.
  Alignment to the Quest replay uses its visible time display and is limited by display refresh.
- Scene 3 was captured on 0.6.8. Scenes 4–9 use 0.6.9; the earlier introduction has older guide text.
- The last five seconds retain the GitHub URL at the owner's request. Public repository access
  remains the owner's publishing step.

## What the film establishes

The native captures show note selection, a short slow replay, the button changing to
**Save this moment**, saving a moment, custom range review, offline recovery and the bundled
Meta example. The example is `rollout_main012_1008_004335`, a learned ACT policy execution.
The owner confirmed that the policy was trained on 80 of the 120 published demonstrations.

The custom range shown is approximately 13.7–20.3 seconds at 0.25×, tagged **Interest**.
Quest Wi-Fi was verified off for offline saving and reopening. The system Wi-Fi panel is black
in the native recording, so an editorial label communicates that state. The speed is already
0.25× when the narration mentions switching speed; that exact button press is not shown.
Scene 7 shows an actual app restart and restored review context, without establishing a separate
activation of the **Open Interest** card.

The Meta notes shown are bundled generated examples. New offline ranges use on-device analysis.
The estimated tip path is not a physical measurement. The demo reviews recorded motion and does
not command the physical arm.

The 0.6.9 app passed 100 EditMode and 38 PlayMode tests before installation. The existing user
confirmed both-hand finger presses and timeline pinch on Quest 2; details are in
[the input acceptance record](PUSH_INPUT_0.6.9.md). These are separate from the final video checks.

Use the [YouTube title, description and chapters](YOUTUBE_DESCRIPTION.md) when publishing.
