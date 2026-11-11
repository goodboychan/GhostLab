# SO-101 test evidence

| Version | What was observed | Evidence |
| --- | --- | --- |
| 0.2.2 | The operator compared pan, lift, elbow, wrist bend and roll against the physical arm. A single-pose tip residual was 33.9 cm. | [Joint directions](evidence/Quest2-0.2.2-live-joint-directions.json) |
| 0.2.5 | The operator saw the physical desk and virtual model together. Valid measurements continued outside calibration limits. | [Range report](evidence/PC-GX10-0.2.5-range.json) |
| 0.2.6 | The wrist view tracked movement on a real Quest 2. The recorded interval delivered 199 frames. | [Wrist camera](evidence/Quest2-0.2.6-wrist.json) |
| 0.3.0 | Real joint motion was recorded, saved and reviewed offline with scrubbing and range playback. | [Record and review](evidence/Quest2-0.3.0-record-review.json) |
| 0.4.2 | Tagged reviews reopened after clip rotation. The device retained interrupted and completed recordings. | [Review evidence](evidence/Quest2-0.4.2-review.json) |
| 0.5.0 | Holdout F was remeasured at 18.23 cm error. The renderer comparison used the same joint samples and camera. | [Bench residual](evidence/SO101-0.5.0-F-recheck.json) · [Renderer comparison](evidence/Render-0.5.0-comparison.json) |
| 0.5.1 | The headset completed a 12-second simulated drawing. | [Meta loop](evidence/Quest2-0.5.1-meta-loop.json) |
| 0.6.0 | The headset jumped to the gripper and wrist in the offline example. A personal shoulder review reopened offline. | [Device evidence](evidence/Quest2-0.6.0-motion-notes.json) |

The wrist camera and joint telemetry have independent data paths. The model's absolute tip position remains an estimate. Current release checks and performance are recorded separately. [Current results](TEST_RESULTS.md) · [Detailed historical measurements](https://github.com/goodboychan/GhostLab/blob/v0.6.0/docs/SO101_TEST_RESULTS.md)
