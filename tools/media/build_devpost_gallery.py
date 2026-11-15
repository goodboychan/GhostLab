"""Extract four 3:2 Devpost gallery frames from accepted native Quest video.

The app viewport is preserved. English editorial titles use the surrounding
margin. Requires FFmpeg, Pillow and the chosen regular and bold font files.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import tempfile

from PIL import Image


SHOTS = [
    ("01-ghostlab-cover.jpg", "scene-09-selected-11s.mp4", 5,
     "Robot motion, ready to revisit.",
     "A real SO-101 run, timestamped notes and an estimated tip trail.",
     "Review recorded robot motion in VR with your hands. The bundled Meta notes link each observation to a measured joint event."),
    ("02-replay-the-moment.jpg", "take-02/scene-04-selected-24s.mp4", 17.2,
     "Replay the moment.",
     "Inspect a highlighted joint at quarter speed.",
     "Select a timestamp and replay the highlighted joint at 0.25x. The gripper pulses at its recorded reversal."),
    ("03-save-an-observation.jpg", "scene-05-selected-23s.mp4", 9,
     "Keep an observation.",
     "Save the event, its source and a short replay interval.",
     "Save this moment creates a named review card. Reopen it to return to the original event and its short replay interval."),
    ("04-return-offline.jpg", "scene-07-selected-21s.mp4", 9,
     "Return to the same context.",
     "Offline restart: the saved range, cursor and playback speed return.",
     "After an offline restart, the original recording returns with the saved 13.7-20.3s range, 20.3s cursor and 0.25x speed."),
]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--ffmpeg", default="ffmpeg")
    parser.add_argument("--capture-dir", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--replace", action="store_true", help="Replace previously generated gallery JPEGs")
    parser.add_argument("--font", type=Path, default=Path("C:/Windows/Fonts/segoeui.ttf"))
    parser.add_argument("--bold-font", type=Path, default=Path("C:/Windows/Fonts/segoeuib.ttf"))
    args = parser.parse_args()
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    sources = args.capture_dir.resolve()
    font, bold = [p.resolve().as_posix().replace(":", "\\:") for p in (args.font, args.bold_font)]
    report = []
    with tempfile.TemporaryDirectory(prefix="ghostlab-gallery-") as temp:
        folder = Path(temp)
        for name, source, seconds, title, footer, caption in SHOTS:
            target = output / name
            (folder / "title.txt").write_text(title, encoding="utf-8")
            (folder / "footer.txt").write_text(footer, encoding="utf-8")
            graph = (
                "scale=1664:936:flags=lanczos,pad=1800:1200:68:150:color=0x11191F,setsar=1,"
                f"drawtext=fontfile='{bold}':text='GHOSTLAB':x=68:y=26:fontsize=22:fontcolor=0x26F2D4,"
                f"drawtext=fontfile='{font}':text='NATIVE QUEST 2 / 0.6.9':x=1450:y=28:fontsize=20:fontcolor=0xB5C7CA,"
                f"drawtext=fontfile='{bold}':textfile=title.txt:x=68:y=65:fontsize=50:fontcolor=0xF0F2DE,"
                f"drawtext=fontfile='{font}':textfile=footer.txt:x=68:y=1130:fontsize=28:fontcolor=0xF0F2DE"
            )
            command = [args.ffmpeg, "-hide_banner", "-loglevel", "error", "-y" if args.replace else "-n", "-ss", str(seconds),
                       "-i", str(sources / source), "-map", "0:v:0", "-frames:v", "1", "-vf", graph,
                       "-q:v", "2", str(target)]
            subprocess.run(command, cwd=folder, check=True)
            with Image.open(target) as image:
                image.verify()
            with Image.open(target) as image:
                assert image.size == (1800, 1200), image.size
                assert image.format == "JPEG", image.format
            size = target.stat().st_size
            assert size < 5_000_000, (name, size)
            report.append({"file": name, "title": title, "caption": caption, "source": source,
                           "sourceTimeSeconds": seconds, "size": [1800, 1200], "ratio": "3:2",
                           "bytes": size, "sha256": hashlib.sha256(target.read_bytes()).hexdigest(),
                           "appVersion": "0.6.9", "appViewport": "Preserved; no generated UI"})
            print(f"{name}: {size:,} bytes, 1800 x 1200", flush=True)
    (output / "manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
