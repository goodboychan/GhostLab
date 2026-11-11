# GX10 live joint observation

**Live monitor** displays the desk through Quest passthrough and a model beside the Follower. **Switch side** moves the virtual model. The Observer service supports read-only polling; VR input operates the workbench UI.

The GX10 opens `/dev/so101_follower` using the configured USB identifier and the supplied calibration. The observer uses exclusive serial access, feetech-servo-sdk 1.0.0 and pyserial 3.5. It polls motor positions while a permitted peer is observing and releases the port after 1.5 seconds without requests.

| Channel | Representation |
| --- | --- |
| Pan, lift, elbow, wrist bend, roll | Radians on the wire and degrees on the workbench |
| Gripper | Calibrated open percentage or raw ticks outside range |
| Identity | Robot, model, mapping, calibration and collection-session identifiers |
| Timing | Acquisition interval on the GX10 monotonic clock and increasing sample sequence |

The client sends `OBS1 <32-character session ID> <increasing request number>` over UDP to the address in `Resources/SO101/live-host.json`. The GX10 returns the latest observation to an allowlisted peer at a nominal 10 Hz. The client checks freshness using server acquisition age, request roundtrip and elapsed time since receipt. Frames beyond 0.75 seconds become stale. Duplicate, reversed or obsolete session frames cannot advance the pose.

A valid `measured_outside_range` sample keeps updating the live model and lists affected channels. A conflicting serial owner, faulty reading or identity mismatch produces an unavailable state. Loss of valid observations freezes the last pose. Returning from headset suspension requires reconnection. The passthrough room remains visible in Live mode.

Restart the local observer on GX10 using the peer addresses for the current LAN.

```sh
cd ~/workspace/ghostlab-so101
.venv/bin/python -u telemetry/observe.py --bind 192.168.50.27 --peer 192.168.50.215 --peer 192.168.50.204
```

The current PID and log path are stored in `reports/observer-current.json`. [Live source](../tools/so101/bridge/observe.py) · [Calibration evidence](SO101_MAPPING.md)
