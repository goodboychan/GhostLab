# Voice Studio 1.0.0 verification

Checked on November 14, 2026, on the GhostLab Windows development PC.

- Eight Python storage and HTTP checks passed. They cover preserved retakes and exact scripts after reopening, idempotent retries, selection boundaries, selected-only ZIP contents, truncated WAV rejection, actual upload/playback bytes and loopback origin/host checks.
- An isolated, headless Microsoft Edge instance loaded all nine scripts with microphone access initially off. A synthetic input was used for the browser test; the physical microphone was not used.
- Cancelling the countdown produced no take. The AudioWorklet captured a 2.24-second, 48 kHz mono WAV with nonzero audio, which played back through the app's audio control.
- A second take preserved the first WAV and its selection. A script edit persisted without changing the original take's script.
- Blocking the save request left a completed take in browser recovery storage. After a reload and restored connection, the app published it successfully. The finished test contained three takes and two selected scenes.
- The selected export endpoint returned a ZIP. The browser reported no uncaught JavaScript exceptions during this workflow.

This verifies the recording pipeline with synthetic audio. The user's physical microphone, room noise and preferred speaking level should be checked with the input meter and a short listening pass before recording the full narration.
