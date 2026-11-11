# OpenMV wrist camera

On a paired LAN, open **Live monitor → Wrist camera**. The panel displays the Follower's wrist view. **Hide camera** closes it and **Switch side** moves it with the comparison model. A missing camera leaves the joint monitor and offline reviews available.

GX10 reads JPEG frames from the OpenMV USB connection and sends them to allowed peers. The **Live** label identifies a fresh frame. When another process owns the camera, the panel shows **Camera in use**. After the request expires, the service releases USB access. OpenMV video is separate from joint clips and motion-note requests.

On the existing installation, restart the project-specific service with the current LAN addresses.

```sh
cd ~/workspace/ghostlab-so101/wrist
.venv/bin/python -u wrist_camera.py --bind 192.168.50.27 --peer 192.168.50.215 --peer 192.168.50.204 --peer 127.0.0.1
```

The local PID and log are recorded in `current.json`. The historical Quest 2 test displayed 199 frames at 320×200 and 9.95 frames per second in the measured interval. [Device evidence](evidence/Quest2-0.2.6-wrist.json)
