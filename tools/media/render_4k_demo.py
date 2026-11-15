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
    parser.add_argument("--preview-only", action="store_true", help="Render the five-second frame for layout review")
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
        lines = original_captions.splitlines()
        moved = 0
        for index, line in enumerate(lines):
            if line.startswith("Style: Brand,"):
                fields = line.split(",")
                fields[-2] = "100"
                lines[index] = ",".join(fields)
                moved += 1
        if moved != 1:
            raise ValueError("Expected one Brand style for the corner wordmark")
        local_ass.write_text("\n".join(lines) + "\n", encoding="utf-8-sig")
        local_logo = output.parent / "LOGO-SOURCE.png"
        if logo != local_logo:
            shutil.copyfile(logo, local_logo)
    elif ass != local_ass:
        shutil.copyfile(ass, local_ass)
    captions = local_ass.read_text(encoding="utf-8-sig")
    cue_count = sum(line.startswith("Dialogue:") and ",Caption," in line for line in captions.splitlines())
    if cue_count != 55:
        raise ValueError(f"Expected the approved 55 caption cues, found {cue_count}")
    ff = args.ffmpeg
    selection = "select='eq(n,150)'," if args.preview_only else ""
    if logo:
        graph = (f"[0:v]{selection}scale=3840:2160:flags=lanczos,setsar=1,"
                 "drawbox=x=112:y=10:w=172:h=172:color=0xF0F2DE:t=fill[base];"
                 "[1:v]crop=864:884:188:92,scale=156:160:flags=lanczos,format=rgba[logo];"
                 "[base][logo]overlay=x=120:y=16:eof_action=repeat:shortest=0,ass=CAPTIONS-STYLED.ass[v]")
        inputs = ["-i", str(clean), "-i", str(local_logo)]
    else:
        graph = f"[0:v]{selection}scale=3840:2160:flags=lanczos,setsar=1,ass=CAPTIONS-STYLED.ass[v]"
        inputs = ["-i", str(clean)]
    if args.preview_only:
        subprocess.run([ff, "-hide_banner", "-loglevel", "error", "-y", *inputs,
                        "-filter_complex_threads", "2", "-filter_complex", graph, "-map", "[v]",
                        "-frames:v", "1", "-q:v", "2", str(output.parent / "LOGO-PREVIEW.jpg")],
                       cwd=output.parent, check=True)
        print("LOGO-PREVIEW.jpg rendered; no final video encoded.", flush=True)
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
        "audioCopiedWithoutReencoding": True, "audioPacketHash": final_audio,
        "decodedFinalAac": {"integratedLufs": float(stats["input_i"]),
                            "truePeakDbtp": float(stats["input_tp"]),
                            "loudnessRangeLu": float(stats["input_lra"])},
        "fullDecodePassed": True,
    }
    if logo:
        report["logo"] = {"sourceSha256": sha256(logo), "visibleForSeconds": [0, 173],
                          "sourceCrop": {"x": 188, "y": 92, "width": 864, "height": 884},
                          "placement4K": {"x": 120, "y": 16, "width": 156, "height": 160},
                          "treatment": "Original emblem over a warm-white backing, above the corner GhostLab wordmark"}
    (output.parent / "VERIFICATION.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report, indent=2), flush=True)


if __name__ == "__main__":
    main()
