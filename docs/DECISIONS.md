# Engineering decisions

## Runtime and hand input

The workbench uses OpenXR and Unity XR Hands. The input adapter reads dynamic hand updates and valid joint poses. Entering and leaving a pinch uses 22 mm and 33 mm thresholds. After loss of tracking, the app waits for an open hand for 120 ms and a fresh pinch. A single hand owns an active grab. Draft edits survive a pause, and resuming motion requires explicit input.

A pointing hand can also press a button directly. `PointingGate` arms the pose only after it holds for 45 ms: index extended (tip-to-wrist at least 1.6 times knuckle-to-wrist), middle and ring curled (at most 1.55) and the thumb tip at least 40 mm from the index tip. Looser exit bounds and a 120 ms grace absorb tracking jitter, while a pinch, lost tracking, an open hand or a frame gap cancels at once. The press arms while the fingertip is within 80 mm in front of an enabled button and fires once it passes 8 mm beyond the front face, up to 100 mm behind it, because a real finger often crosses the thin plate between tracking samples. A finger that enters from the side or from behind never presses. After a press the fingertip must withdraw at least 8 mm in front of the face, even across pose or tracking loss, before the next press, and only one hand presses at a time. While a hand points, its cursor dot sits on the fingertip and the targeted button lights. Pinch keeps priority, and a pinch from the same hand is ignored for 0.5 s after a press so one touch cannot activate a toggle twice. `GhostLabApp.PokeEnabled` removes finger presses for a pinch-only build.

## Presentation

Recorded and simulation screens draw a dim vertical gradient on a 12 m inside-out sphere after opaque geometry, without depth writes and with screen-space dither against banding. Live mode hides it so passthrough keeps the camera's clear colour. Visual weight follows evidence: the measured arm and the selected FK tip span (5.5 mm, bright teal) lead, the full tip path is a 3 mm muted trace drawn only before and after the selection, because coincident ribbons depth-fight into dark dashes, and the unverified logged target is a 4.2 mm muted amber skeleton. Both stands are navy and rely on the bench's existing contact shading. Note cards and the gesture hint sit 3.5 cm right of the recorded gripper's working area so choosing a note never covers it; selecting a note closes them.

## DemoArm simulation

The original virtual arm solves a planar fixed-branch IK problem in metres and radians. X points right, Y points up, and task Z is zero. The shoulder origin is (0, 0.09, 0). Upper arm, forearm and tool lengths are 0.29, 0.28 and 0.06 m. Base yaw and wrist roll are zero, and the tool pitch is −π/2. Shoulder, elbow and wrist pitch limits are respectively [−0.65, 2.6], [−2.8, −0.08] and [−2.9, 2.9] rad. Joint speed is bounded at 3.5 rad/s.

The fixed pickup and delivery points are (0.22, 0.064, 0) and (0.48, 0.064, 0). A 0.03 m cube travels across an obstacle at X=0.35 m, 0.046 m wide and 0.11 or 0.16 m tall. The editable clearance spans 0.08 to 0.58 m. Approach, close, lift, transfer, lower, open and retreat take 1.5, 0.5, 2, 2.5, 2, 0.5 and 1.5 seconds respectively. Attachment and release occur at 2 and 9 seconds.

Rendering, preview and checks evaluate the same immutable trajectory. The plan fingerprint includes geometry, limits, task and movement details, solver version and the edit. The checker bounds capsule/box motion in the task plane and subdivides uncertain intervals, including permitted grasp and pad contacts at their intended phases. A 0.2 ms minimum interval and 32,000-evaluation budget bound its work. Unresolved intervals keep an Unknown result.

## Records and review

The SO-101 replay reads a separate recorded source. Measured and target semantics, clock origin and mapping identity accompany it. Imported targets remain unverified. Physical commands are outside the current integration. Live observation is optional and read-only. Each note pairs one measured event with its original time and joint. [SO-101 audit](SO101_ASSET_AUDIT.md) · [Note wording and focus](MOTION_NOTES.md)

Session schema migration preserves simulation drafts, their completion fingerprints, histories and table placement. Writes are staged, flushed, validated and atomically published with a previous good copy. New pending state coalesces behind the active save. A saved review pins its source recording and a Meta response is written to the requesting card, even when another card is visible. [Recorded motion and recovery](SO101_CLIPS.md) · [Full original simulation decisions](https://github.com/goodboychan/GhostLab/blob/v0.6.0/docs/DECISIONS.md)
