# Demo media tools

`render_4k_demo.py` exports the approved 173-second edit at 3840 × 2160 and 30 fps.
It requires Python 3.11+ and FFmpeg with `libx264` and `libass`; install the Segoe UI
font used by the approved ASS file (included with Windows).

Supply three production artifacts:

1. `picture-clean.mp4`: the composed 1080p picture before ASS captions and graphics.
2. `GhostLab-Demo-02m53s-EN.mp4`: the approved r3 video containing the final AAC mix and chapters.
3. `CAPTIONS-STYLED.ass`: the approved captions, credits, titles and chapter labels.

```powershell
python .\tools\media\render_4k_demo.py `
  --ffmpeg "C:\path\to\ffmpeg.exe" `
  --clean-video "C:\production\picture-clean.mp4" `
  --reference-video "C:\production\r3\GhostLab-Demo-02m53s-EN.mp4" `
  --captions-ass "C:\production\r3\CAPTIONS-STYLED.ass" `
  --output "C:\production\r3-4K\GhostLab-Demo-02m53s-EN-4K.mp4"
```

Use a new output folder for each edit. The script preserves an existing final output.
`picture-4k.mp4` is an encode cache for that edit. `--verify-only` checks an existing
output without encoding or muxing it again.

Pass `--logo path/to/ghostlab-logo.png` to put the supplied logo emblem above the
corner wordmark throughout the film. Its original pixels are cropped to the emblem,
scaled with their PNG transparency intact, and overlaid before ASS rendering. No
rectangular backing is added. The Brand style moves down below the emblem.

Add `--large-text` for the r5 typography: captions increase from 34 to 46 in the
original ASS coordinate space, chapter labels from 21 to 28, and the corner wordmark
from 22 to 30. Titles, graphic labels and credits grow by approximately 30 percent.
Fixed text columns and the caption top margin are adjusted to fit the larger type.
All 55 spoken-caption lines retain their text and timing. Text already present in
native Quest or camera footage is part of the source picture.

Use `--preview-only --preview-times 5 18 27 40 55 64 85 105 133 153 169` to write
`LAYOUT-01.jpg` and subsequent frames without encoding a final video. Times must be
unique, ascending and within the edit. The default preview is at five seconds.
`LAYOUT-TIMES.json` records the exact selected frames. The logo's original file,
crop and placement are retained with the export.

For the current logo and larger-text edition, add these options to the command above
and choose a fresh `r5-4K` output folder:

```powershell
  --logo ".\docs\assets\ghostlab-logo.png" `
  --large-text
```

The source footage is upscaled with Lanczos. ASS text is rendered after scaling,
so captions, titles and credits are drawn at the output resolution. Audio is copied
in a separate mux pass to preserve all AAC packets, including the end of the track.

Verification decodes all 5,190 frames, checks the 173-second movie duration and
4K dimensions, measures the final soundtrack, and compares AAC packet hashes with
the approved source. `VERIFICATION.json` records the final checksum and measurements.
Sidecar SRT, VTT and transcript files are copied when present next to the reference.

Media inputs and final MP4s are external production artifacts. See
[the demo notes](../../docs/DEMO_VIDEO_0.6.9.md) for provenance and final checksums.

## Devpost gallery

`build_devpost_gallery.py` creates six images from accepted Quest clips and the
control-time-aligned robot camera sequence. It preserves each viewport and adds
English titles in the surrounding margin. The order is overview, hand interaction,
slow replay, real-robot comparison, saved observation and offline recovery.
It requires Pillow in addition to FFmpeg. The output is six 1800 × 1200 JPEGs
and a source/checksum manifest; each image is checked against a 5 MB limit.

```powershell
python .\tools\media\build_devpost_gallery.py `
  --ffmpeg "C:\path\to\ffmpeg.exe" `
  --capture-dir "C:\production\capture" `
  --camera-video "C:\production\camera-control-time-025x.mp4" `
  --sync-manifest "C:\production\r3\CAMERA-SYNC.json" `
  --output ".\docs\gallery"
```

Use `--replace` to regenerate existing images. By default, existing images are preserved.
The expected clip names and selected times are listed in the script and output manifest.
The comparison selects both views by frame index. Its camera frame is derived from
the replay start and frame rate in the sync manifest; the original frame index,
control time and alignment limit are carried into the gallery manifest.
