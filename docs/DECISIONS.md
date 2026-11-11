# Engineering decisions

## Runtime and hand input

The workbench uses OpenXR and Unity XR Hands. The input adapter reads dynamic hand updates and valid joint poses. Entering and leaving a pinch uses 22 mm and 33 mm thresholds. After loss of tracking, the app waits for an open hand for 120 ms and a fresh pinch. A single hand owns an active grab. Draft edits survive a pause, and resuming motion requires explicit input.

## DemoArm simulation

The original virtual arm solves a planar fixed-branch IK problem in metres and radians. X points right, Y points up, and task Z is zero. The shoulder origin is (0, 0.09, 0). Upper arm, forearm and tool lengths are 0.29, 0.28 and 0.06 m. Base yaw and wrist roll are zero, and the tool pitch is −π/2. Shoulder, elbow and wrist pitch limits are respectively [−0.65, 2.6], [−2.8, −0.08] and [−2.9, 2.9] rad. Joint speed is bounded at 3.5 rad/s.

The fixed pickup and delivery points are (0.22, 0.064, 0) and (0.48, 0.064, 0). A 0.03 m cube travels across an obstacle at X=0.35 m, 0.046 m wide and 0.11 or 0.16 m tall. The editable clearance spans 0.08 to 0.58 m. Approach, close, lift, transfer, lower, open and retreat take 1.5, 0.5, 2, 2.5, 2, 0.5 and 1.5 seconds respectively. Attachment and release occur at 2 and 9 seconds.

Rendering, preview and checks evaluate the same immutable trajectory. The plan fingerprint includes geometry, limits, task and movement details, solver version and the edit. The checker bounds capsule/box motion in the task plane and subdivides uncertain intervals, including permitted grasp and pad contacts at their intended phases. A 0.2 ms minimum interval and 32,000-evaluation budget bound its work. Unresolved intervals keep an Unknown result.

## Records and review

The SO-101 replay reads a separate recorded source. Measured and target semantics, clock origin and mapping identity accompany it. Imported targets remain unverified. Physical commands are outside the current integration. Live observation is optional and read-only. Each note pairs one measured event with its original time and joint. [SO-101 audit](SO101_ASSET_AUDIT.md) · [Note wording and focus](MOTION_NOTES.md)

Session schema migration preserves simulation drafts, their completion fingerprints, histories and table placement. Writes are staged, flushed, validated and atomically published with a previous good copy. New pending state coalesces behind the active save. A saved review pins its source recording and a Meta response is written to the requesting card, even when another card is visible. [Recorded motion and recovery](SO101_CLIPS.md) · [Full original simulation decisions](https://github.com/goodboychan/GhostLab/blob/v0.6.0/docs/DECISIONS.md)
