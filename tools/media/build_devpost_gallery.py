"""Build six 3:2 Devpost gallery images from accepted Quest and robot video.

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
    ("02-control-with-your-hands.jpg", "take-02/scene-04-selected-24s.mp4", 3,
     "Point, then press.",
     "The tracked fingertip and lit note show where to press.",
     "Point at a motion note. The tracked fingertip, highlighted target and Ready to press cue guide a direct finger press."),
    ("03-replay-the-moment.jpg", "take-02/scene-04-selected-24s.mp4", 17.2,
     "Replay the moment.",
     "Inspect a highlighted joint at quarter speed.",
     "Select a timestamp and replay the highlighted joint at 0.25x. The gripper pulses at its recorded reversal."),
    ("04-real-robot-and-vr.jpg", "take-02/scene-04-selected-24s.mp4", 17.2,
     "Same motion. Two views.",
     "Original robot footage and VR replay, aligned by control time.",
     "Compare the recorded SO-101 camera view with the same policy run in VR. Camera frames are matched by control time; the teal tip trail remains an estimate."),
    ("05-save-an-observation.jpg", "scene-05-selected-23s.mp4", 9,
     "Keep an observation.",
     "Save the event, its source and a short replay interval.",
     "Save this moment creates a named review card. Reopen it to return to the original event and its short replay interval."),
    ("06-return-offline.jpg", "scene-07-selected-21s.mp4", 9,
     "Return to the same context.",
     "Offline restart: the saved range, cursor and playback speed return.",
     "After an offline restart, the original recording returns with the saved 13.7-20.3s range, 20.3s cursor and 0.25x speed."),
]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--ffmpeg", default="ffmpeg")
    parser.add_argument("--capture-dir", required=True, type=Path)
    parser.add_argument("--camera-video", required=True, type=Path,
                        help="The control-time-aligned camera-control-time-025x.mp4 from the demo edit")
    parser.add_argument("--sync-manifest", required=True, type=Path,
                        help="The demo's CAMERA-SYNC.json")
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--replace", action="store_true", help="Replace previously generated gallery JPEGs")
    parser.add_argument("--font", type=Path, default=Path("C:/Windows/Fonts/segoeui.ttf"))
    parser.add_argument("--bold-font", type=Path, default=Path("C:/Windows/Fonts/segoeuib.ttf"))
    args = parser.parse_args()
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    sources = args.capture_dir.resolve()
    camera = args.camera_video.resolve()
    sync = json.loads(args.sync_manifest.read_text(encoding="utf-8"))
    assert camera.is_file(), camera
    assert sync["fps"] == 30 and sync["playbackSpeed"] == 0.25, sync
    font, bold = [p.resolve().as_posix().replace(":", "\\:") for p in (args.font, args.bold_font)]
    report = []
    with tempfile.TemporaryDirectory(prefix="ghostlab-gallery-") as temp:
        folder = Path(temp)
        for name, source, seconds, title, footer, caption in SHOTS:
            target = output / name
            (folder / "title.txt").write_text(title, encoding="utf-8")
            (folder / "footer.txt").write_text(footer, encoding="utf-8")
            is_comparison = name == "04-real-robot-and-vr.jpg"
            source_label = "QUEST + ROBOT / 0.6.9" if is_comparison else "NATIVE QUEST 2 / 0.6.9"
            titles = (
                f"drawtext=fontfile='{bold}':text='GHOSTLAB':x=68:y=26:fontsize=22:fontcolor=0x26F2D4,"
                f"drawtext=fontfile='{font}':text='{source_label}':x=1450:y=28:fontsize=20:fontcolor=0xB5C7CA,"
                f"drawtext=fontfile='{bold}':textfile=title.txt:x=68:y=65:fontsize=50:fontcolor=0xF0F2DE,"
                f"drawtext=fontfile='{font}':textfile=footer.txt:x=68:y=1130:fontsize=28:fontcolor=0xF0F2DE"
            )
            command = [args.ffmpeg, "-hide_banner", "-loglevel", "error", "-y" if args.replace else "-n"]
            comparison = None
            if is_comparison:
                native_frame = round(seconds * sync["fps"])
                replay_frame = round(sync["nativeQuestReplayStartsAtSelectedSceneSeconds"] * sync["fps"])
                camera_frame = native_frame - replay_frame
                assert 0 <= camera_frame < sync["videoFrames"], camera_frame
                graph = (
                    f"[0:v]select='eq(n,{native_frame})',setpts=PTS-STARTPTS,scale=1008:567:flags=lanczos,setsar=1[quest];"
                    f"[1:v]select='eq(n,{camera_frame})',setpts=PTS-STARTPTS,scale=624:468:flags=lanczos,setsar=1[camera];"
                    "color=c=0x11191F:s=1800x1200:d=1[background];"
                    "[background][quest]overlay=68:300:shortest=1[left];"
                    "[left][camera]overlay=1108:349:shortest=1[views];"
                    f"[views]{titles},"
                    f"drawtext=fontfile='{bold}':text='QUEST REPLAY':x=68:y=236:fontsize=28:fontcolor=0x26F2D4,"
                    f"drawtext=fontfile='{bold}':text='RECORDED ROBOT':x=1108:y=236:fontsize=28:fontcolor=0x26F2D4,"
                    f"drawtext=fontfile='{font}':text='Measured joints in VR / 0.25x':x=68:y=910:fontsize=25:fontcolor=0xF0F2DE,"
                    f"drawtext=fontfile='{font}':text='Original overhead camera':x=1108:y=910:fontsize=25:fontcolor=0xF0F2DE,"
                    "drawbox=x=68:y=995:w=1664:h=1:color=0x33434A:t=fill,"
                    f"drawtext=fontfile='{font}':text='Same recorded ACT run. The teal tip trail is an estimate.':x=68:y=1035:fontsize=28:fontcolor=0xB5C7CA[v]"
                )
                command += ["-i", str(sources / source), "-i", str(camera),
                            "-filter_complex_threads", "2", "-filter_complex", graph, "-map", "[v]"]
                comparison = {
                    "source": camera.name, "sourceSha256": hashlib.sha256(camera.read_bytes()).hexdigest(),
                    "sourceFrameIndex": camera_frame, "sourceTimeSeconds": camera_frame / sync["fps"],
                    "originalCameraVideo": sync["source"],
                    "originalCameraFrameIndex": sync["frameIndices"][camera_frame],
                    "targetControlTimeSeconds": sync["controlStartSeconds"] + camera_frame / sync["fps"] * sync["playbackSpeed"],
                    "nativeQuestFrameIndex": native_frame,
                    "maximumControlSampleErrorSeconds": sync["maximumControlSampleErrorSeconds"],
                    "alignmentLimit": sync["alignmentLimit"],
                    "syncManifestSha256": hashlib.sha256(args.sync_manifest.read_bytes()).hexdigest(),
                }
            else:
                graph = "scale=1664:936:flags=lanczos,pad=1800:1200:68:150:color=0x11191F,setsar=1," + titles
                command += ["-ss", str(seconds), "-i", str(sources / source), "-map", "0:v:0", "-vf", graph]
            command += ["-frames:v", "1", "-q:v", "2", str(target)]
            subprocess.run(command, cwd=folder, check=True)
            with Image.open(target) as image:
                image.verify()
            with Image.open(target) as image:
                assert image.size == (1800, 1200), image.size
                assert image.format == "JPEG", image.format
            size = target.stat().st_size
            assert size < 5_000_000, (name, size)
            item = {"file": name, "title": title, "caption": caption, "source": source,
                           "sourceTimeSeconds": seconds, "size": [1800, 1200], "ratio": "3:2",
                           "bytes": size, "sha256": hashlib.sha256(target.read_bytes()).hexdigest(),
                           "sourceSha256": hashlib.sha256((sources / source).read_bytes()).hexdigest(),
                           "appVersion": "0.6.9", "appViewport": "Preserved; no generated UI"}
            if comparison is not None:
                item["comparison"] = comparison
            report.append(item)
            print(f"{name}: {size:,} bytes, 1800 x 1200", flush=True)
    (output / "manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
