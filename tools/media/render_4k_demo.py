"""Render the approved 173-second edit at 4K with fresh ASS text and copied AAC.

Requires FFmpeg with libx264 and libass. Source footage is upscaled; captions,
chapter labels and graphic text are rasterized at the output resolution.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import struct
import subprocess


def style_captions(source, *, logo, large_text):
    """Restyle editorial graphics without changing spoken cues or their timings."""
    lines = source.splitlines()
    styles = {"Caption": 46, "Brand": 30, "Chapter": 28, "Graphic": 42}
    # Rebalance the fixed text columns for the larger type. Coordinates are in
    # the original 1920 x 1080 ASS space, before rasterizing at 4K.
    positions = {
        (100, 360): (100, 345), (105, 476): (105, 480),
        (105, 538): (105, 554), (105, 660): (105, 672),
        (1290, 310): (1290, 280), (1295, 438): (1295, 442),
        (1290, 550): (1290, 542), (1295, 678): (1295, 704),
        (1295, 840): (1295, 864), (80, 1045): (80, 1044),
        (1120, 438): (1120, 430),
        (1120, 703): (1120, 714), (44, 202): (44, 198),
        (1392, 837): (1392, 844), (100, 350): (100, 326),
        (105, 615): (105, 606), (105, 792): (105, 782),
        (105, 846): (105, 844),
    }
    brand_count = 0
    for index, line in enumerate(lines):
        if line.startswith("Style:"):
            fields = line.split(",")
            name = fields[0].removeprefix("Style: ")
            if large_text and name in styles:
                fields[2] = str(styles[name])
                if name == "Caption":
                    fields[-2] = "40"
            if name == "Brand":
                brand_count += 1
                if logo:
                    fields[-2] = "100"
            lines[index] = ",".join(fields)
        elif large_text and line.startswith("Dialogue:") and ",Graphic," in line:
            line = re.sub(r"\\fs(\d+)", lambda match: "\\fs" + str(round(int(match[1]) * 1.3)), line)
            for old, new in positions.items():
                line = line.replace(f"\\pos({old[0]},{old[1]})", f"\\pos({new[0]},{new[1]})")
            lines[index] = line
    if logo and brand_count != 1:
        raise ValueError("Expected one Brand style for the corner wordmark")
    return "\n".join(lines) + "\n"


def sha256(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def movie_duration(path):
    with path.open("rb") as stream:
        size = path.stat().st_size
        while stream.tell() < size:
            start = stream.tell()
            length, kind = struct.unpack(">I4s", stream.read(8))
            header = 8
            if length == 1:
                length = struct.unpack(">Q", stream.read(8))[0]
                header = 16
            if not length:
                length = size - start
            if kind == b"moov":
                data = stream.read(length - header)
                offset = 0
                while offset + 8 <= len(data):
                    sublength, subkind = struct.unpack_from(">I4s", data, offset)
                    if subkind == b"mvhd":
                        body = offset + 8
                        version = data[body]
                        scale, ticks = struct.unpack_from(">II" if version == 0 else ">IQ", data,
                                                          body + (12 if version == 0 else 20))
                        return ticks / scale
                    if sublength < 8:
                        raise ValueError("Invalid MP4 child box")
                    offset += sublength
            if length < header:
                raise ValueError("Invalid MP4 box")
            stream.seek(start + length)
    raise ValueError("No MP4 movie duration")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--ffmpeg", default="ffmpeg")
    parser.add_argument("--clean-video", required=True, type=Path)
    parser.add_argument("--reference-video", required=True, type=Path)
    parser.add_argument("--captions-ass", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--logo", type=Path, help="Original GhostLab logo PNG; place its emblem above the corner wordmark")
    parser.add_argument("--large-text", action="store_true", help="Enlarge captions from 34 to 46 ASS units and editorial graphics by about 30 percent")
    parser.add_argument("--preview-only", action="store_true", help="Render selected frames for layout review")
    parser.add_argument("--preview-times", nargs="+", type=float, default=[5.0], help="Preview times in seconds, in ascending order")
    parser.add_argument("--verify-only", action="store_true")
    args = parser.parse_args()
    clean, reference, ass, output = [p.resolve() for p in
                                    (args.clean_video, args.reference_video, args.captions_ass, args.output)]
    for path in (clean, reference, ass):
        if not path.is_file():
            raise FileNotFoundError(path)
    output.parent.mkdir(parents=True, exist_ok=True)
    local_ass = output.parent / "CAPTIONS-STYLED.ass"
    original_captions = ass.read_text(encoding="utf-8-sig")
    logo = args.logo.resolve() if args.logo else None
    if logo:
        if not logo.is_file():
            raise FileNotFoundError(logo)
        local_logo = output.parent / "LOGO-SOURCE.png"
        if logo != local_logo:
            shutil.copyfile(logo, local_logo)
    local_ass.write_text(style_captions(original_captions, logo=bool(logo), large_text=args.large_text),
                         encoding="utf-8-sig")
    captions = local_ass.read_text(encoding="utf-8-sig")
    cue_count = sum(line.startswith("Dialogue:") and ",Caption," in line for line in captions.splitlines())
    if cue_count != 55:
        raise ValueError(f"Expected the approved 55 caption cues, found {cue_count}")
    ff = args.ffmpeg
    preview_frames = [round(seconds * 30) for seconds in args.preview_times]
    if preview_frames != sorted(set(preview_frames)) or any(n < 0 or n >= 5190 for n in preview_frames):
        raise ValueError("Preview times must be unique, ascending and within the 173-second edit")
    selection = "select='" + "+".join(f"eq(n,{n})" for n in preview_frames) + "'," if args.preview_only else ""
    if logo:
        graph = (f"[0:v]{selection}scale=3840:2160:flags=lanczos,setsar=1[base];"
                 "[1:v]crop=864:884:188:92,scale=176:180:flags=lanczos,format=rgba[logo];"
                 "[base][logo]overlay=x=130:y=12:eof_action=repeat:shortest=0,ass=CAPTIONS-STYLED.ass[v]")
        inputs = ["-i", str(clean), "-i", str(local_logo)]
    else:
        graph = f"[0:v]{selection}scale=3840:2160:flags=lanczos,setsar=1,ass=CAPTIONS-STYLED.ass[v]"
        inputs = ["-i", str(clean)]
    if args.preview_only:
        subprocess.run([ff, "-hide_banner", "-loglevel", "error", "-y", *inputs,
                        "-filter_complex_threads", "2", "-filter_complex", graph, "-map", "[v]",
                        "-vsync", "0", "-frames:v", str(len(preview_frames)), "-q:v", "2",
                        str(output.parent / "LAYOUT-%02d.jpg")],
                       cwd=output.parent, check=True)
        (output.parent / "LAYOUT-TIMES.json").write_text(json.dumps([
            {"file": f"LAYOUT-{index:02d}.jpg", "frame": n, "seconds": n / 30}
            for index, n in enumerate(preview_frames, 1)], indent=2) + "\n", encoding="utf-8")
        print(f"Rendered {len(preview_frames)} layout previews; no final video encoded.", flush=True)
        return
    picture = output.parent / "picture-4k.mp4"
    partial = output.with_name(output.stem + ".partial.mp4")
    if not args.verify_only:
        if output.exists() or partial.exists():
            raise FileExistsError("An output already exists; preserve it or use --verify-only")
        command = [ff, "-hide_banner", "-loglevel", "warning", "-nostats", "-n",
                   *inputs, "-filter_complex_threads", "2", "-filter_complex", graph,
                   "-map", "[v]", "-an",
                   "-c:v", "libx264", "-preset", "fast", "-crf", "17", "-threads", "8",
                   "-pix_fmt", "yuv420p", "-profile:v", "high", "-level:v", "5.1",
                   "-r", "30", "-frames:v", "5190",
                   "-movflags", "+faststart", "-progress", "render-progress.txt", str(picture)]
        print("Rendering 3840 x 2160; source footage upscaled, ASS text redrawn, AAC copied.", flush=True)
        if not picture.exists():
            with (output.parent / "RENDER.log").open("w", encoding="utf-8") as log:
                subprocess.run(command, cwd=output.parent, stdout=log, stderr=log, check=True)
        # Mux separately: a video frame limit in the encode pass can stop demuxing
        # before the final AAC packets have been read from the reference.
        with (output.parent / "MUX.log").open("w", encoding="utf-8") as log:
            subprocess.run([ff, "-hide_banner", "-loglevel", "warning", "-n",
                            "-i", str(picture), "-i", str(reference), "-map", "0:v:0", "-map", "1:a:0",
                            "-map_metadata", "1", "-map_chapters", "1", "-c", "copy",
                            "-movflags", "+faststart", str(partial)], stdout=log, stderr=log, check=True)
        partial.rename(output)

    print("Decoding all frames and measuring the final soundtrack.", flush=True)
    decoded = subprocess.run([ff, "-hide_banner", "-nostats", "-i", str(output),
                              "-map", "0:v:0", "-map", "0:a:0", "-af",
                              "loudnorm=I=-14:TP=-1.8:LRA=11:print_format=json",
                              "-progress", "pipe:1", "-f", "null", os.devnull],
                             capture_output=True, text=True, encoding="utf-8", errors="replace", check=True)
    (output.parent / "VERIFY.log").write_text(decoded.stderr, encoding="utf-8")
    frames = int(re.findall(r"^frame=(\d+)$", decoded.stdout, re.M)[-1])
    stats = json.loads(re.findall(r'\{\s*"input_i"[\s\S]*?\}', decoded.stderr)[-1])
    duration = movie_duration(output)
    assert frames == 5190, frames
    assert "3840x2160" in decoded.stderr, "Unexpected video dimensions"
    assert abs(duration - 173) < .001, duration
    assert abs(float(stats["input_i"]) + 14) <= .5, stats
    assert float(stats["input_tp"]) <= -1.5, stats

    def audio_hash(video):
        return subprocess.check_output([ff, "-v", "error", "-i", str(video), "-map", "0:a:0",
                                        "-c:a", "copy", "-f", "hash", "-hash", "sha256", "pipe:1"],
                                       text=True).strip()
    original_audio, final_audio = audio_hash(reference), audio_hash(output)
    assert original_audio == final_audio, "AAC packet contents changed"
    caption_lines = lambda text: [line for line in text.splitlines() if line.startswith("Dialogue:") and ",Caption," in line]
    assert caption_lines(captions) == caption_lines(original_captions), "Caption text or timing changed"
    for name in ("CAPTIONS-EN.srt", "CAPTIONS-EN.vtt", "TRANSCRIPT-EN.txt"):
        source = reference.parent / name
        if source.is_file():
            shutil.copyfile(source, output.parent / name)
    report = {
        "file": output.name, "sha256": sha256(output), "bytes": output.stat().st_size,
        "sourceVideo": reference.name, "sourceVideoSha256": sha256(reference),
        "size": [3840, 2160], "fps": 30, "videoFrames": frames,
        "containerDurationSeconds": duration, "videoDurationSeconds": frames / 30,
        "sourceFootageUpscaled": True, "textRenderedAtOutputResolution": True,
        "captionCues": cue_count, "captionsAssSha256": sha256(local_ass),
        "captionTextAndTimingUnchanged": True,
        "typography": {"profile": "large" if args.large_text else "original",
                       "captionSizeAss": 46 if args.large_text else 34,
                       "chapterSizeAss": 28 if args.large_text else 21,
                       "brandSizeAss": 30 if args.large_text else 22,
                       "graphicScale": 1.3 if args.large_text else 1.0},
        "audioCopiedWithoutReencoding": True, "audioPacketHash": final_audio,
        "decodedFinalAac": {"integratedLufs": float(stats["input_i"]),
                            "truePeakDbtp": float(stats["input_tp"]),
                            "loudnessRangeLu": float(stats["input_lra"])},
        "fullDecodePassed": True,
    }
    if logo:
        report["logo"] = {"sourceSha256": sha256(logo), "visibleForSeconds": [0, 173],
                          "sourceCrop": {"x": 188, "y": 92, "width": 864, "height": 884},
                          "placement4K": {"x": 130, "y": 12, "width": 176, "height": 180},
                          "transparentBackground": True,
                          "treatment": "Original PNG alpha preserved; no backing; above the corner GhostLab wordmark"}
    (output.parent / "VERIFICATION.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report, indent=2), flush=True)


if __name__ == "__main__":
    main()
