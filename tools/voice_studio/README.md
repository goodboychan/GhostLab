# GhostLab Voice Studio

A local teleprompter and microphone recorder for the nine-scene GhostLab 0.6.6 demonstration. Read the English script, record a take, listen, and choose the version to use in the edit.

## Start

On Windows, double-click **Start Voice Studio.cmd**. The launcher starts a hidden Python process and opens the recorder in an Edge app window. Python 3.10+ and a current Edge or Chrome browser are required; the GhostLab development PC already has both. No Python packages or Node runtime are required to use the app.

For a terminal launch, run `python server.py --open`. The app binds only to `127.0.0.1:48730`. No external API is used. Audio, scripts and selections are stored in the adjacent `recordings/` directory, excluded from Git. Use `--data-dir PATH` and `--port NUMBER` for an isolated workspace or test instance.

For **Android Chrome on the same LAN**, run **Start Phone Access.cmd** and follow [Phone access](PHONE-ACCESS.md). This optional gateway uses local HTTPS, an Android-installed local CA certificate and a pairing code; no Tailscale or public server is needed. The PC's existing recorder remains loopback-only and receives phone recordings through the gateway. Certificate generation additionally requires the `cryptography` Python package, already present on the development PC.

## Spoken shot guide

Open **Shot guide** in the header, or visit `/guide` on the same local server. This separate page guides the Quest filming for GhostLab 0.6.9 scenes 3–9. It does not record a microphone or modify narration takes. The final film remains 2:53; shooting schedules include preparation and action time for editing.

Choose a scene, **한국어** or **English**, a preparation countdown (30 seconds by default), and normal or extra cue spacing. Use **Test voice**, then **Start guide**. Start Quest video recording during the preparation countdown, with **app audio on and Quest microphone off**. Keep the phone browser visible. It requests a screen wake lock; if the device rejects this, keep the screen awake manually. Spoken cues use the browser's available system voices, preferring device voices; a network-backed system voice may use its provider's network service. GhostLab adds no speech API key or external speech integration.

**Pause**, **Repeat cue**, **Previous cue**, **Next cue**, **+10 seconds**, **Restart** and **Stop** let the operator recover without restarting the Quest app. Repeat restarts the current cue's time slot. A hidden phone page pauses the schedule. A delayed timer pauses instead of firing stale cues in a burst. If a voice outlasts its allotted slot, later cues move back rather than interrupting it. The guide cannot observe whether a Quest action succeeded: wait for the visible result and add time when needed. Keep phone Wi-Fi on when a cue asks to switch **Quest** Wi-Fi off.

The direct phone link retains `/guide` through pairing. Existing pairing, TLS certificates, microphone permissions and saved recordings remain in use. Speech availability and audibility require a separate phone check. Browser API references: [SpeechSynthesis](https://developer.mozilla.org/en-US/docs/Web/API/SpeechSynthesis), [Screen Wake Lock](https://developer.mozilla.org/en-US/docs/Web/API/Screen_Wake_Lock_API), and [page visibility](https://developer.mozilla.org/en-US/docs/Web/API/Document/visibilitychange_event).

Scene 6 begins with **Quest Wi-Fi ON**. Record the switch to OFF, hold the OFF indicator in view for two seconds, return to GhostLab while continuing the recording, and save the Share range offline. Leave Quest Wi-Fi off for scene 7, but keep phone Wi-Fi on throughout. The scene 6 shooting schedule is 2:23 plus the chosen preparation time; its final-film slot remains 27 seconds. The timeline control is the small white vertical handle on the horizontal track below the front buttons, toward the viewer.

Run `node tools/voice_studio/test_guide_clock.cjs` for timeline checks, and the existing Python HTTP/TLS suite for routing and pairing. These checks do not use real narration files.

## Record

1. Choose a scene on the left. The large English text is the narration. **On screen** describes the corresponding footage and is not read aloud.
2. Select the large green **Enable microphone** button and allow microphone access in the browser. The same button becomes **Start recording**. Choose the intended microphone and speak once to check the input meter; granting permission does not start recording.
3. Select **Start recording**. After the three-second countdown, read the script and leave a short pause at both ends. The reading highlight follows the selected words-per-minute guide; it does not recognize speech.
4. Select **Stop & save**. The completed take is automatically saved as mono, 16-bit PCM WAV at the audio context's sample rate.
5. Listen to the take and choose **Use this take**. Record again if needed; completed earlier takes are preserved.
6. Repeat for the other scenes, then **Export selected**. The ZIP contains one chosen WAV per scene, the exact scripts used for those takes, and a manifest with duration, sample rate and checksums. Partial exports list the missing scenes in the manifest.

The suggested scene duration is a guide. Recording is capped at three minutes per take. Text size and reading pace can be adjusted. **Edit script** saves revised narration without changing the text attached to older takes. Keyboard shortcuts are **R** to begin, **Space** to stop, and **Escape** to cancel the countdown.

## Storage and recovery

Stop and save before closing the window. If a completed take cannot be saved to the local server, the page retains a recovery copy in IndexedDB when browser storage is available, and offers **Retry save** and **Download WAV**. The next page load retries a retained completed take. Ongoing recording is held in memory until stopped and is not guaranteed to survive a browser crash.

Each WAV has its own JSON sidecar. Script edits and selected-take IDs are written atomically to `recordings/project.json`. Retrying an upload with the same recording identity and content returns the existing take. Changing the selected take does not remove other recordings.

**Release microphone** stops microphone access without closing the app. **Close studio** releases it and stops the local server. Closing only the window leaves the local server available for reopening with the launcher. The launcher does not register a Windows startup task or service.

## Implementation and checks

The UI uses the browser [AudioWorklet API](https://developer.mozilla.org/en-US/docs/Web/API/AudioWorkletNode) for PCM capture and [getUserMedia](https://developer.mozilla.org/en-US/docs/Web/API/MediaDevices/getUserMedia) for user-authorized microphone access. The loopback server serves only named assets, checks Host and Origin, and requires a session token for mutations. It does not use external scripts, fonts or services.

The landing page can be opened by following a normal browser link from a chat or another site. Cross-site API requests, embedded pages and mutations remain blocked. On the recording PC, use `http://127.0.0.1:48730`; this local address needs no CA certificate installation. The phone uses the separately configured, trusted HTTPS address.

Run `python -m unittest discover -s tools/voice_studio -p test_server.py` from the repository root. Storage and HTTP tests use temporary directories. Browser acceptance testing should use a synthetic microphone in an isolated browser profile, then separately confirm the real microphone meter with the user.
