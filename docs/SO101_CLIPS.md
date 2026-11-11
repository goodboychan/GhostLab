# Record and review robot motion

**Recorded run** opens the most recent local clip when available. **Try motion notes** opens the bundled real SO-101 example. A new headset can explore it entirely offline.

1. In **Live monitor**, wait for **Live joints** or **Outside range**. Choose **Record 20s**. After a system menu interrupts observation, use **Connect to record** to resume receiving current samples.
2. Move the supported Follower gently by hand. Capture ends automatically after 20 seconds, or immediately with **Stop & save**. If the headset pauses or the signal drops after two valid measurements, GhostLab keeps a partial clip and its interruption reason.
3. Open **Review clip**. Pinch the white timeline marker or the line to scrub. The arm and the pale teal tip marker move to the selected source time. The line is a forward-kinematic estimate for the fixed jaw.
4. Open **Review tools**, choose **Set start** and **Set end** at different times, and set **Speed**. **Controls → Play** stops at the end of your chosen range. **Full clip** restores the whole recording.
5. Open **Saved reviews**, select **Interest**, **Recheck** or **Share**, and choose **Save range**. Tags organize reviews locally. **Next card** lets you browse them. Reopening a card restores the original source, range, cursor and speed.

**Details** shows joint values, channel availability and the source of the tip estimate. Measured gripper openings use percent within calibration. Outside that range a live capture can retain raw encoder ticks. The wrist camera is a separate live panel. A recorded target, when present, has unverified semantics.

New recordings rotate between two local slots. Saving a first review of a personal clip also pins a copy in the reviews folder, so later recordings can replace both slots and the review can still reopen. The capture stores GX10 source time, sequence numbers, collection session and mapping identifiers. Interrupted intervals retain gaps. [Motion-note controls and provenance](MOTION_NOTES.md) · [Physical mapping](SO101_MAPPING.md)
