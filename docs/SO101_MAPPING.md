# SO-101 joint mapping and tip accuracy

The measured channels are base pan, shoulder lift, elbow flexion, wrist flexion, wrist roll and gripper opening. The five rotary joints are stored in radians and shown in degrees. Within the calibration range the gripper uses percent open. Out-of-range packets can retain raw ticks. The profile is `so101-new-calib-a758567c-nominal-v1`.

The LeRobot conversion subtracts the calibrated position midpoint, scales encoder ticks by 360/4095 and converts degrees to radians. The URDF-to-Unity position map is `(x, y, z) → (−y, z, x)`. The visual links and forward kinematics share the joint origins, axes and display offsets. Stored readings retain their original values.

Distances below run from the top centre of the base pan axis to the fixed-jaw centre about 6 mm back from its tip. Forward, right and up are positive. Each ruler measurement was paired with 16 stationary samples.

| Pose | Use | Measured forward / right / up, cm | Error before / after, cm |
| --- | --- | --- | --- |
| A | Fit | 40 / −3 / 20 | 20.07 / 2.67 |
| B | Fit | 33 / −3 / 25 | 10.33 / 6.65 |
| C | Fit | 39 / −22 / 17 | 19.97 / 6.03 |
| D | Fit | 40 / 7 / 13 | 22.15 / 5.80 |
| E | Holdout | 39 / 0 / 12 | 22.90 / 7.63 |
| F | Holdout | 35 / −30 / 15 | 28.52 / 19.05 |

The independent F repeat measured forward 35 cm, left 32 cm and up 15 cm. The model estimated forward 18.40 cm, left 33.47 cm and up 7.61 cm. The 3D error was 18.23 cm. Pose A's separately reported 40 cm straight-line distance differed from the 44.8 cm derived from its components and was given half weight. The four fitted poses reached 5.51 cm RMS. The two initial holdouts had 14.51 cm RMS. [Bench poses](evidence/SO101-0.4.0-bench-poses.json) · [Residuals](evidence/SO101-0.4.0-bench-errors.json) · [F repeat](evidence/SO101-0.5.0-F-recheck.json)

Display offsets in joint order are +0.27816°, −15.82151°, −14.082°, +1.34656° and −90°. These measurements give little leverage on wrist-roll zero because the tip is close to its axis, so the existing roll offset was retained. The mapping remains unverified for physical positioning.

Gripper display interpolation uses historical reference openings of 1.09% closed and 31.93% around a 66 mm cylinder. These map to −0.174533 and 0.778 radians. The upper display endpoint is the URDF limit of 1.74533 radians. The visual response was observed on real hardware. Full-range physical jaw-angle calibration is pending. [Live joint directions](evidence/Quest2-0.2.2-live-joint-directions.json) · [Gripper trial](evidence/Quest2-0.4.2-review.json)
