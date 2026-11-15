# Motion notes

Each row has a source timestamp and joint on the first line. The second line describes the measured event. Pinching either line restores the original recording and saved range, seeks to the event and pauses. The model uses the same measurements as the note.

| Card label | Source |
| --- | --- |
| Meta · Example | An actual Ember selection bundled with the recorded run. A copy of this exact example range can reuse it offline. |
| Meta · Saved | A Meta result stored with this user's range. It opens offline after a restart. |
| On-device analysis | GhostLab selected observations on Quest. It works on new ranges offline. |
| Generating with Meta… | A request for this card is in flight. Its local observations remain usable. |

## How to select a timestamp

You can also point with your index finger and push into a time row or button to press it. Move the white dot between your thumb and index finger onto a time row. The dot turns mint and the row lights up. Touch your thumb and index finger together, hold briefly, then open them over the same row to jump. If you arrived with your fingers already closed, open them over the row and pinch again. Moving off the row before opening cancels a button press. On the white timeline marker, keep your fingers together to drag and open them to leave the marker there. The illustration and English cue above the times follow the current gesture.

## Save the moment you just watched

Choose a time on a card, then pinch the front green **Replay moment** button. It shows **Pause** during playback. Only a completed replay reveals **Save this moment**. A new pinch publishes the review and opens its card on the shelf. **Play range** on the upper panel still plays the selected interval.

A moment card stores the source run, clipped replay bounds, event time, tag, quarter speed, original evidence interval, selected English line and its provenance. A base reversal at 12.1417 s inside a 4.2084–17 s parent review saves 11.3417–13.3417 s and reopens paused at 12.1417 s. Near a range boundary the saved replay can be shorter. Repeated saves of the same note and tag reopen the same card. Saving uses the already displayed note, including offline or while a parent Meta request completes. Standard range reviews retain their saved cursor and speed.

## Evidence and replay

GhostLab examines each continuous span of valid joint samples in the selected interval. A reversal requires at least 8° of angular excursion, or 8 percentage points of gripper travel, on **both** sides of the event. A smaller interior extremum with at least 2 on both sides can be described as a peak or local minimum. Endpoint increases, decreases, stable readings and individual poses have their own wording. Interpolation stops across gaps. Times are seconds from the original clip.

The model receives up to four measured facts and chooses one or two events and supported English sentences. Each returned verb, number and joint must match the same event ID. The Quest renders the selected wording with a compact unit. Older Meta cards retain their original IDs, values and timestamps and use the current vocabulary when opened. Their original responses stay on disk.

**Replay moment** plays from up to 0.8 source seconds before the event to 1.2 after it at 0.25×, clipped to the saved range. The selected joint stays warm throughout. Its brighter pulse follows the first crossing on the source clock. The end screen lists the event and stop times separately. The teal trace follows the estimated fixed-jaw tip around the event. The amber target is hidden during focus and returns when the user leaves it. The synthetic drawing has its own blue stroke.

## Paired GX10

Copy `tools/motion_notes` to the GX10 workspace. The service reads the named variable from the configured file. Run these commands on the paired LAN.

```sh
cd ~/workspace/ghostlab-so101/motion-notes
python3 setup_gateway.py install --host 192.168.50.27 --key-file ~/edgegate/.env --key-name META_API_KEY
systemctl --user status ghostlab-motion-notes.service
```

Pair from the development PC.

```sh
python tools/motion_notes/pair_quest.py --wsl --ssh gx10 --host 192.168.50.27 --serial HEADSET_SERIAL
```

The Quest receives a device token and TLS certificate pin for port 48712. The provider key stays on GX10. The request carries joint observations, source type and mapping status. Camera frames stay on the local capture path. Stop the user service with `systemctl --user disable --now ghostlab-motion-notes.service`. [Meta structured output](https://dev.meta.ai/docs/structured-output) · [Muse Ember](https://dev.meta.ai/docs/muse-ember)

## External deployment preparation

The shipped public endpoint is empty. Independent first use is available offline.

1. Build from the project root with `docker build -f tools/motion_notes/Dockerfile -t ghostlab-judge-notes .`. The container accepts a range on one allowlisted bundled recording and computes its own evidence.
2. To deploy later, configure one replica on an HTTPS host with durable `/data`. Supply `MODEL_API_KEY` from its secret store. Set positive `GHOSTLAB_TOTAL_CALLS` and `GHOSTLAB_DAILY_CALLS`. Attempts and retries count toward the limits, cache hits are free. The SQLite volume retains both budgets and cached replies.
3. Terminate TLS on the host and route `POST /v1/judge-notes` to port 8080. Readiness uses `GET /healthz`. Put the full HTTPS notes URL in `Assets/GhostLab/Resources/SO101/judge-gateway.json` and rebuild.
4. Verify deployment from a fresh Quest on another network using a previously unseen interval. Save, wait for **Meta · Saved**, pinch its time, replay, close the app and reopen offline. Record the exact range and response. This check belongs to a later public deployment.
