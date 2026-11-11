# Baseline before motion notes

Version 0.5.1 could open the bundled SO-101 run, capture a read-only Follower clip, scrub, select a range, change speed and store a tagged review with a pose thumbnail. Its 12-second Meta loop was a separate simulated drawing. A saved personal clip remained available after the two recent recording slots rotated.

| Historical check | Result |
| --- | --- |
| 0.5.1 automated tests | 74 EditMode and 18 PlayMode passed |
| Frozen APK SHA-256 | `894ce139b1d3cc6a87daa02d02f78fe486fba580b9b461b98fdb19a5b467e246` |
| Saved personal review | 199 samples, 19.94 s source, range 2.79–12.25 s, cursor 7.58 s, 0.25× |
| 0.5.0 performance only | 300 s wall time, 207 app-reported intervals, mean 71.69 FPS, GPU p95 6.36 ms |
| Physical tip estimate | Holdout E error 7.63 cm, F repeat error 18.23 cm |

[0.5.1 build](evidence/build-info-0.5.1.json) · [Original review](evidence/Quest2-0.4.2-review.json) · [0.5.0 performance](evidence/Quest2-0.5.0-five-minutes.json) · [Full contemporaneous record](https://github.com/goodboychan/GhostLab/blob/v0.6.0/docs/BASELINE_0.5.1_BEFORE_MOTION_NOTES.md)
