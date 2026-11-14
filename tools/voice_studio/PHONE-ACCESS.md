# Android Chrome on the private LAN

Phone access is optional. The desktop recorder remains on loopback. The phone gateway serves HTTPS on the PC's selected private IPv4 address, port 48731, and forwards approved requests to the existing recorder. Both devices use the same recordings, scripts and selected takes. No VPN, tunnel, public service or cloud audio upload is involved.

## First setup

1. Keep the PC and Android phone on the same local network. On the PC, run **Start Phone Access.cmd**. The launcher requires Python's `cryptography` package to issue the local certificate; it is already installed on the development PC. It starts hidden helper processes without registering a startup service.
2. Windows asks for administrator approval to add the **GhostLab Voice Studio - private LAN phone recording** firewall rule. This permits only this Python executable, TCP ports 48731 and 48732, the selected local IP, the Private network profile and LocalSubnet clients. It does not disable the firewall. If Windows creates broader automatic Python allow rules during this launch, the helper disables only the explicitly recorded new rules after the narrow rule is installed; pre-existing rules remain unchanged.
3. The PC setup page displays the phone setup URL, HTTPS studio URL, eight-digit pairing code and certificate fingerprint. Keep the pairing code on your own devices.
4. Open the HTTP setup URL on the phone. Download **GhostLab-Voice-CA.crt**. Android Settings → Security and privacy → More security settings → Install from device storage → **CA certificate** is the usual Samsung route. Alternatively search Settings for **Install a certificate**. Select the downloaded file. Android may require the screen-lock PIN and shows a certificate-trust confirmation; complete this yourself after matching the certificate name and SHA-256 fingerprint to the PC page. Menu labels vary by Android version.
5. Reopen Chrome and open the HTTPS studio URL. It must load without a certificate error. Enter the pairing code, select **Enable microphone**, and grant microphone access yourself.
6. Record a short take and use **Stop & save**. Its WAV appears in the PC's existing `recordings/takes` directory. Listen and select **Use this take** as on the PC.

[Browser microphone access requires a secure context and user permission](https://developer.mozilla.org/en-US/docs/Web/API/MediaDevices/getUserMedia). Simply opening an HTTP LAN address or proceeding through a certificate warning does not establish the intended recording setup. The setup page serves only instructions and the public certificate; recording and audio transfers use HTTPS.

## While recording

Keep the PC awake and Chrome visible. The app requests a screen wake lock when supported, but phone calls, changing apps or locking the screen may interrupt recording. Save a take before leaving the page. The teleprompter follows six-word chunks at the chosen pace; it does not recognize speech. On a narrow screen, recording controls stay visible while the script scrolls.

The phone cannot shut down the PC recorder or open PC folders. Pairing cookies expire after eight hours and are invalidated when phone access restarts. Finished unsaved audio stays in browser recovery storage when available, with retry and WAV download controls. If a connection fails after upload succeeds, the app reports that the WAV is saved rather than discarding the successful result.

## Stop or remove

Run **Stop Phone Access.cmd** to stop the two LAN listeners. The desktop recorder and saved takes remain available. To remove the optional firewall rule, run `Phone Firewall.ps1 -Remove` in an administrator PowerShell session.

After the recording project, remove only the matching **GhostLab Voice Studio Local CA …** entry from Android's user credentials / trusted credentials (User) screen if no longer needed. Do not remove unrelated certificates.

The locally issued certificate lasts 90 days. Its CA signing key exists only during initial generation and is never written to disk. Only the IP-specific server private key, public certificates and pairing configuration remain in `.runtime/lan`, excluded from Git and delivery ZIPs. This setup does not install a trusted certificate on Windows. A changed LAN IP or expired certificate requires a new local certificate and phone installation; reserve the PC's LAN IP in your router if repeated use is planned.

## Checks

Run `python -m unittest discover -s tools/voice_studio -p "test_*.py"` from the repository root. Tests use temporary certificates, isolated recording directories and loopback sockets. They verify trusted/untrusted TLS, nonblocking TLS handshakes, pairing limits, Origin and session-token checks, byte-identical WAV forwarding to the existing backend, export, and exclusion of private files and PC management actions.

Mobile browser emulation is a layout and synthetic-audio check. It does not replace the user's Android certificate installation, microphone permission or physical-phone test.
