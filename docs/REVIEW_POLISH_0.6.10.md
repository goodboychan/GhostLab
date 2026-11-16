# Review guidance and visual focus — 0.6.10 (build 27)

The review workbench now gives a first-time user a visible route from a note to a saved result. Existing controls, hand thresholds and button positions are unchanged.

## Visible behavior

- Four slim segments below the information panel track **select → replay → save → reopen**. A short English instruction names the next action. The first note is emphasized when opening the example.
- During a selected moment, secondary controls use a quieter background and text color. The front replay/save control keeps its stronger contrast; hovering still reveals an available control.
- A successful save shows **Saved on this headset** and briefly pulses the new card in teal. The pose thumbnail, event name, range and tag remain visible.
- Reopening the saved moment completes the guide. Completion is stored locally, so later visits do not repeat the four-step instructions. Normal press/pinch guidance remains available.
- Note provenance, including **Meta · Example** and **On-device analysis**, remains visible. Replay guidance retains the current or stop time. Details and table adjustment keep their own instructions.

These changes add no real-time lights, shadows or image textures. They build on the existing gradient background, contact shading and selected teal trail from 0.6.9.

## Recording correctness

Interior direction changes now participate in note selection. For example, `0 → 30 → 15 → 40°` can identify the reversal at 30° even though the largest angle occurs at the range endpoint. Both sides must reach the reversal threshold; asymmetric excursions, exact thresholds, flat peaks and small ripples are covered. Data gaps still separate continuous spans. Older saved observations retain their original time and prose through legacy-candidate validation.

Imported clips may declare a duration within `1e-8` seconds of their last sample. Playback now uses the actual last sample time, avoiding an out-of-range read at the end without modifying the imported source.

## Automated validation

Unity 6000.3.28f1 on November 16, 2026:

| Suite | Result |
| --- | --- |
| EditMode | 111 passed, 0 failed |
| PlayMode | 40 passed, 0 failed |

The scene checks cover the complete guide, persistent completion after restart, interrupted playback, saving and reopening moments, existing Meta example times, invalid pairing fallback, both hand input paths and the editor mouse preview. The example still jumps to **4.2084s** and **12.6084s**; the gripper replay still stops at **5.4084s**.

Routine XML reports, logs and editor captures now go to ignored `Logs/`. Versioned summaries and selected screenshots are copied into `docs/evidence/0.6.10/`; verification no longer overwrites historical evidence.

## Visual inspection

These are editor render captures, not headset footage or a substitute for a physical hand test.

![First note with progress and source label](evidence/0.6.10/guide.png)

![Reduced secondary-control contrast during a moment](evidence/0.6.10/focus.png)

![Saved card with local confirmation](evidence/0.6.10/saved.png)

## Quest acceptance and publication

The connected Quest 2's prior APK and 18 session, review and clip files were backed up before the update. Pairing credentials were not copied. The update used the same signing certificate, and all 18 files retained their hashes immediately after installation.

APK SHA-256: `088e8e904e983bdd23cd85e7453465a041efa5757762b9d4755674f3f4a3c090`.

The existing user confirmed that guidance and emphasis were clear and that the saved card reopened. Device logs corroborated the gripper jump at 4.20840s, natural replay completion at 5.40840s, a separate save action and reopening the saved moment at 4.20840s. A subsequent cold restart preserved the guide-completion flag, selected review and saved-card content, with no Unity exception in the retained acceptance or restart logs.

The 27.329-second interval from opening example notes to reopening the saved card contained 27 VrApi reports, all reporting 72 FPS at 72 Hz. There were three stale frames in total; the reported app GPU p95 was 6.78 ms. The completed eight-second replay logged a mean frame interval of 13.92 ms. This short check does not replace a five-minute foreground measurement. [Structured verification](evidence/0.6.10/verification.json)

Acceptance steps:

1. Open **Try motion notes** and check the first step and **Meta · Example** label.
2. Press **4.21s · Gripper → Replay moment**. Look for the highlighted joint and quieter surrounding controls.
3. After the stop at **5.41s**, press **Save this moment**. Check **Saved on this headset** and the highlighted card.
4. Open that card. It should return to **4.21s** and briefly show **Review complete**.
5. Reopen the app and use **Try motion notes** again. The saved card should remain available and the completed guide should stay hidden.

On November 16, 2026, a production-signed 0.6.10 build (APK SHA-256 `d30522193942280a11254615f85203a6ff75b20b18aa58d915bf390f17b2abd5`, certificate SHA-256 beginning `8c61ef48`) replaced 0.6.9 on the Competition channel. Meta's malware and security vulnerability tests both passed. The published demo still shows 0.6.9. An independent Quest 3/3S trial and installation through another Meta account remain unverified. A fresh five-minute foreground performance measurement is not implied by the automated results above.
