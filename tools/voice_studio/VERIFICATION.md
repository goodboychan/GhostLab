# Voice Studio verification

Checked on November 14, 2026, on the GhostLab Windows development PC.

- Sixteen Python storage, HTTP and LAN HTTPS checks passed. They cover preserved retakes and exact scripts after reopening, idempotent retries, selection boundaries, selected-only ZIP contents, truncated WAV rejection, actual upload/playback bytes and loopback Host/Origin checks. LAN checks additionally cover trusted/untrusted TLS, a silent handshake client, pairing limits and signed cookies, shared PC storage, and rejection of private files and PC management actions.
- An isolated, headless Microsoft Edge instance loaded all nine scripts with microphone access initially off. A synthetic input was used for the browser test; the physical microphone was not used.
- Cancelling the countdown produced no take. The AudioWorklet captured a 2.25-second, 48 kHz mono WAV with nonzero audio, which played back through the app's audio control.
- A second take preserved the first WAV and its selection. A script edit persisted without changing the original take's script.
- Blocking the save request left a completed take in browser recovery storage. After a reload and restored connection, the app published it successfully. The finished test contained four takes and two selected scenes.
- The selected export endpoint returned a ZIP. The browser reported no uncaught JavaScript exceptions during this workflow.
- At a 390 × 844 mobile viewport, the script used six-word reading chunks, the page had no horizontal overflow, and Stop & save stayed in view during capture. Phone-only presentation hid PC folder/shutdown actions. This was browser emulation, not a physical Android test.
- A mobile-layout take uploaded successfully while the following session refresh was deliberately blocked. The UI reported that the WAV had saved, returned to Ready to record, and did not throw an exception or misreport lost audio.
- The installed LAN gateway passed certificate-chain verification using its generated CA, pairing, nine-scene session loading and byte-identical public certificate download from the development PC. No synthetic takes were added to the user's actual recording directory.
- A separate computer on the LAN (GX10) fetched the setup page, matched the public certificate's SHA-256 fingerprint against the PC's copy, and opened the HTTPS pairing page with certificate validation enabled. This confirms connectivity beyond the host PC.

This verifies the recording pipeline with synthetic audio. The user's physical microphone, room noise and preferred speaking level should be checked with the input meter and a short listening pass before recording the full narration.

After the user's administrator confirmation, the Windows firewall rule was verified as enabled for the Private profile, the selected LAN address, TCP ports 48731 and 48732, LocalSubnet clients and the studio's Python executable. The two broader automatic rules created during setup were disabled. GX10 successfully repeated certificate-validated HTTPS access after this restriction was applied. The live recorder also returned the revised nine-scene script with an eleven-second closing scene.

Physical Android certificate installation, Chrome microphone permission and a short recording on the phone remain separate user checks. Browser and LAN checks do not establish those results.

Following a report of an inline HTTPS-address error, the request was reproduced with Chrome-style cross-site top-level navigation headers. The landing page now accepts this navigation on both the PC and phone listeners. New regression checks confirm that cross-site API access, POST requests and iframe loads remain rejected.

The primary recording control now starts as an enabled **Enable microphone** button and becomes **Start recording** after permission succeeds. A browser check confirms that permission alone does not start capture, then exercises countdown cancellation, WAV recording, playback, selection, recovery and the mobile layout. The test uses synthetic audio only.

A second native-browser regression check reproduced the pairing form failure: `Referrer-Policy: no-referrer` made Chrome-style form navigation submit `Origin: null`, which the gateway correctly rejected. The gateway now uses `same-origin` referrer policy. In an isolated browser, the real form then sent its HTTPS origin, completed pairing and loaded all nine scenes with the microphone control ready. The check used a disposable fixture certificate/key exception limited to that test browser profile; it made no operating-system trust changes. Null and foreign Origin values remain rejected by the HTTP checks.

The owner confirmed that the PC recording timer advances. Physical-phone confirmation after the pairing-form fix is still pending.
