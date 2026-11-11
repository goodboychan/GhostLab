# Verification for GhostLab 0.6.2

| Check | Result |
| --- | --- |
| Unity | 85 EditMode and 26 PlayMode tests passed, with zero failures |
| Gateway | All five existing gateway tests passed |
| Quest 2 update | Version code 19 installed with the same APK signer as 0.6.1. Installed bytes matched the company kit. All nine previous review, note and pinned-clip files matched their pre-update hashes. |
| Front control in Unity | The hand-input scene test exercised Play range, Replay moment, Pause and Save this moment. A pinch held across natural completion did not save. A fresh release saved the replay window. |
| Saved moment in Unity | The named card preserved the event, replay bounds, quarter speed, tag, parent evidence and note provenance. It reopened offline after a scene restart. Repeated saves returned one card. A short recorded clip survived rotation of both capture slots. |
| Live observation | A loopback PlayMode fixture delivered an earlier response before the current one. The monitor continued accepting the current polls and retained a recording. |
| Invalid pairing file | An isolated invalid configuration kept on-device analysis, timestamp selection and retry available. |
| Editor mouse | The editor preview dispatched press/release rays to the time row and the front button on their own planes using the right-hand slot. |
| Other review items | Tracked for a later release, including store signing, the submission manifest and the external service. |

[Build record](evidence/build-info-0.6.2.json) · [EditMode results](evidence/EditTests-0.6.2.xml) · [PlayMode results](evidence/PlayTests-0.6.2.xml) · [Saved moment layout](evidence/Editor-saved-moment-0.6.2.png) · [Follow-up list](REVIEW_FOLLOW_UPS.md)

## Previous release 0.6.1

| Check | Current result |
| --- | --- |
| Unity EditMode | 84 passed, 0 failed |
| Unity PlayMode | 22 passed, 0 failed |
| Gateway | 5 passed, including rejecting a supported value with the wrong event verb, cache reuse and quota enforcement |
| Android install | Quest 2, version code 18, installed APK SHA-256 matches the English USB kit |
| Existing clip | Pinned personal clip checksum identical before and after update |
| Paired provider | Real Muse Ember returned correctly bound English lines for the reference selection |
| External server preparation | Built a non-root container and received HTTP 200 for health and a **seeded cache** request with Docker networking disabled |
| Saved review and offline replay | Personal Meta card restored after a cold restart, event 12.14 s and stop 13.34 s confirmed on Quest 2 |
| Performance | Latest native measurements, event windows and the online-response coverage limit are documented below |
| Company Quest 3/3S | Independent first use deferred to the kit |
| Public HTTPS / Competition account | Public service and channel installation deferred |

## What the automated tests cover

- Either hand can light a time row while the other hand is away. The hand test checks open, hold, release, leaving the row to cancel, and arriving with fingers already closed. The timestamp changes only after a valid release.
- Both sides of a turning point must meet the reversal threshold. Smaller two-sided changes can become a local maximum or minimum. Gaps stay separate.
- The legacy shoulder and base card still points to 6.7417 s and 12.1417 s. The UI renders 40.5° and −21.8° with a matching verb. A mismatched cached event is rejected.
- The selected measured joint stays highlighted past 3.1 wall seconds, the source event occurs 3.2 seconds into a full lead-in, and natural completion lands at 7.9417 s in the shoulder example. A user pause, scrub, ordinary playback or headset interruption clears the transient replay.
- The hand-input test opens both bundled events, verifies two lines of text, hides and restores the target skeleton, and checks the final stop label. A reply that arrives after changing cards belongs to its original card.

[Build record](evidence/build-info-0.6.1.json) · [EditMode XML](evidence/EditTests-0.6.1.xml) · [PlayMode XML](evidence/PlayTests-0.6.1.xml) · [Card layout](evidence/Editor-motion-notes-0.6.1.png)

## Native Quest 2 session

The wearer selected the 4.21 s gripper note with the right hand. The time row showed the hold cue and moved to the pose on release. They saved a personal 4.2084–17.0000 s interval at 0.25×. GX10 returned two English notes from Muse Ember. The UI changed from generating to saved in the native recording, and the app logged the saved response 1.73 s after the range was written.

The app was then force-stopped and relaunched with headset Wi-Fi disabled. The stored review and note fields survived the restart, including the source range, speed and cursor. Reopening its 12.1417 s base note started the replay at 11.3417 s. The brighter highlight fired once at source cursor 12.14243 s, 3.19 wall seconds into playback. The replay stopped at 13.3417 s. The device's original Wi-Fi state was restored. [Saved card and device trace](evidence/Quest2-0.6.1-review.json)

| Build 18 performance | Observed result |
| --- | --- |
| Window | 300 wall seconds from the first workbench action. Native video recording was active during the interaction. |
| VrApi coverage | 51 app-reporting intervals. The longest gap, including the ends of the window, was 249.06 s. |
| Reported intervals | Mean 70.06 FPS, minimum 18 FPS, GPU p95 6.89 ms and 108 stale frames. |
| Saved card and replay | The reported intervals within two seconds of card open, replay start, the base pulse and replay finish all measured 72 FPS. |
| New online response | Native card update and app timestamps verified. A USB log read ended during that earlier take, so the GPU interval for the online update is unavailable. |

Missing app intervals have no assigned frame rate. VrApi reports aggregate intervals and the event times use the original recording clock. See the event-to-wall-time alignment in the structured results. [Performance JSON](evidence/Quest2-0.6.1-five-minutes.json) · [Reported intervals](evidence/Quest2-0.6.1-five-minutes.csv)

The 37.1 s English-captioned demonstration uses native video of the installed build and an identified physical-robot shot from a separate session. The final edit contains 1,114 frames at 1920×1080 and 30 fps. [Video provenance and cut list](evidence/Quest2-0.6.1-film.json)

## Earlier 0.6.1 candidate

The operator completed a new Meta review on build 17 and reported that the pinch gesture and instructions were unclear. That capture included a 3.51 s elbow peak and a 4.41 s base minimum on the selected 3.00–5.41 s interval. Build 18 introduces a fingertip illustration, state-specific English instructions beside the timestamps, per-hand hover and cursor feedback. [Build 17 native evidence](evidence/Quest2-0.6.1-code17-feedback.json)

## Historical evidence

On 0.6.0, the Quest 2 jumped to the bundled gripper and wrist times offline, received a personal Meta result from GX10 and reopened the personal shoulder note offline after a restart. The older 0.5.0 performance run covered 300 wall seconds with 207 reported intervals, 71.69 mean FPS and GPU p95 6.36 ms. The 0.5.0 performance numbers belong to that build. The physical tip repeat measured 18.23 cm of error on holdout F. [0.6.0 native notes](evidence/Quest2-0.6.0-motion-notes.json) · [Older performance](evidence/Quest2-0.5.0-five-minutes.json) · [Joint and tip evidence](SO101_TEST_RESULTS.md) · [Contemporaneous full history](https://github.com/goodboychan/GhostLab/blob/v0.6.0/docs/TEST_RESULTS.md)
