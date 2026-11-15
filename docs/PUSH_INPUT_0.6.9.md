# Push input stabilization — 0.6.9 (build 26)

The Quest 2 scene-4 captures exposed intermittent finger presses. Before a successful press,
the retained log switched between pointing and not pointing 42–111 ms apart. The previous
classifier had no hysteresis, and losing its flag immediately discarded the armed button.
The visible dot and hover used the thumb/index midpoint even though a press used the index
tip. Raw joint measurements were not retained for every unsuccessful attempt, so the log
does not establish a single cause for all misses.

## Behavior

- A deliberate pointing pose becomes active after 45 ms. Separate entry/exit thresholds and
  up to 120 ms of marginal pose variation stabilize a tracked approach.
- Missing joints, tracking loss, an open hand, a pinch or a stale sample cancel immediately.
  No last-known fingertip is used to complete a press.
- In pointing mode, the dot moves to the actual index tip. Only the armed button lights up.
  The guide says **Ready to press**; after activation it asks the user to pull the finger back.
  Pinch interaction continues to use the thumb/index midpoint and its existing release rule.
- A press still requires approaching the button from the front. Sideways entry cannot click.
  After activation the finger must withdraw at least 8 mm in front of a button before a new
  press can arm. The withdrawal requirement survives tracking/pose loss and changing menus.
- A held press does not repeat, including when **Replay moment** changes to **Save this moment**.
  Another hand cannot push while a press is held, and pinch ownership takes priority.
- Cancelling input also clears armed/held press state. Gesture transitions and press readiness,
  activation and cancellation are logged for the Quest check.

## Validation

On November 15, 2026, Unity 6000.3.28f1 passed all **100 EditMode** and **38 PlayMode** tests.
These include metric-level pointing tests and scene tests for a 105 ms pose excursion,
fingertip-aligned hover, tracking loss, face jitter, two-hand exclusion, pinch compatibility,
and pressing a note, replaying it, then saving with a separate press.

Local machine evidence is in `work/push-069/` outside the Unity checkout. Existing historical
test screenshots are preserved. The former APK, saved reviews and local clips are backed up
there; device pairing credentials were not copied.

The APK was built and installed on Quest 2 with the same signing certificate as 0.6.8.
All 17 backed-up session, review and clip files retained their hashes after installation.
APK SHA-256: `56756e72605eb22a2d15954cf89e8d925ca1bdd25597cee79f6714724a509f9e`.

The user confirmed one response per button and saving with the right hand, then confirmed
the left-hand flow and a pinch-drag of the timeline. Device logs corroborate right-hand note
selection/replay by push and the complete left-hand sequence: note press at 17:43:29 KST,
replay press at 17:43:37, stop at 5.40840 seconds, and a separate save press at 17:43:47.
The saved interval is 3.40840–5.40840 seconds. No Unity exception was found in the captured
input check. This is a hands-on acceptance pass by the existing user, not a population-wide
gesture success-rate measurement. Fresh scene-4 footage is the next filming step.

## Quest 2 acceptance

1. Open **Try motion notes**. Extend the index finger and comfortably curl the others.
2. Approach **4.21s · Gripper** from the front. Check that the fingertip dot and intended
   button turn teal and that the guide reads **Ready to press**. Push through once and withdraw.
3. Press **Replay moment**, lower the hand, and wait about eight seconds. Check the stop at
   **5.41s** and the same button changing to **Save this moment**.
4. Press **Save this moment** once. Confirm one saved moment and no repeated activation.
5. Repeat with the other hand. Check an ordinary pinch selection and timeline drag afterward.

Resume filming after the physical test. The phone guide can add time or repeat a cue; it does
not observe the headset or decide whether an action succeeded.
