"""Deterministically import the audited SO-101 recorded example using stdlib only.

This is an offline importer. It never imports LeRobot or opens robot devices.
Run: python3 import_s0.py --source source --output <Unity Resources/SO101>
"""
from __future__ import annotations
import argparse
import csv
import hashlib
import json
import math
from pathlib import Path
import shutil
import statistics
import struct
import xml.etree.ElementTree as ET

ARM = ["shoulder_pan", "shoulder_lift", "elbow_flex", "wrist_flex", "wrist_roll"]
ALL_JOINTS = ARM + ["gripper"]
MODEL_REVISION = "a758567c3978dfeefe282ede0500085a48fe8f78"
URDF_SHA256 = "3a65d2d35e68a8d2f0c2cc176d19b884506543c93ba72980145b80abe276022c"
CALIBRATION_SHA256 = "c0065a1448284e2c2594438928cc150268e29b2aa5f55c3dbcd6cd18dc66b982"
PROFILE_ID = "so101-new-calib-a758567c-nominal-v1"
MAPPING_ID = "lerobot-degrees-to-urdf-nominal-unverified-v1"


def sha256(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def finite(value):
    result = float(value)
    if not math.isfinite(result):
        raise ValueError("Non-finite numeric input")
    return result


def vector(value, length=3, default=None):
    values = default if value is None else [finite(x) for x in value.split()]
    if values is None or len(values) != length or not all(math.isfinite(x) for x in values):
        raise ValueError("Invalid model vector")
    return values


def verify_source(source):
    manifest = json.loads((source / "source-manifest.json").read_text())
    if manifest["model_revision"] != MODEL_REVISION:
        raise ValueError("Unexpected model revision")
    for entry in manifest["files"]:
        path = (source / entry["relative_path"]).resolve()
        if source.resolve() not in path.parents:
            raise ValueError("Source path escapes archive")
        if path.stat().st_size != entry["bytes"] or sha256(path) != entry["sha256"]:
            raise ValueError("Source hash mismatch: " + entry["relative_path"])
    if sha256(source / "model/so101_new_calib.urdf") != URDF_SHA256:
        raise ValueError("Unexpected URDF")
    if sha256(source / "calibration/follower.json") != CALIBRATION_SHA256:
        raise ValueError("Unexpected calibration candidate")
    return manifest


def read_samples(path):
    with path.open(newline="") as stream:
        rows = list(csv.DictReader(stream))
    if len(rows) < 2:
        raise ValueError("A recording must contain at least two rows")
    samples = []
    source_origin = finite(rows[0]["t_wall_s"])
    for index, row in enumerate(rows):
        if int(row["frame_index"]) != index:
            raise ValueError("Missing or reordered frame index")
        t = finite(row["t_wall_s"]) - source_origin
        if t < 0 or (samples and t <= samples[-1]["timeSeconds"]):
            raise ValueError("Non-monotonic source time")
        sample = {"timeSeconds": t, "valid": True}
        for source_channel, canonical in [("state", "measured"), ("action", "target")]:
            arm_cells = [row.get(source_channel + "." + name, "") for name in ARM]
            valid = all(x.strip() for x in arm_cells)
            sample[canonical + "Valid"] = bool(valid)
            sample[canonical + "Radians"] = [math.radians(finite(x)) for x in arm_cells] if valid else None
            gripper = row.get(source_channel + ".gripper", "")
            sample[canonical + "GripperPercent"] = finite(gripper) if gripper.strip() else None
        samples.append(sample)
    return samples, source_origin


def inspect_binary_stl(path):
    data = path.read_bytes()
    if len(data) < 84:
        raise ValueError("STL too short")
    count = struct.unpack_from("<I", data, 80)[0]
    if len(data) != 84 + count * 50 or count > 2_000_000:
        raise ValueError("Unexpected binary STL layout")
    lo, hi = [math.inf] * 3, [-math.inf] * 3
    for i in range(count):
        coords = struct.unpack_from("<9f", data, 84 + i * 50 + 12)
        for j, value in enumerate(coords):
            if not math.isfinite(value):
                raise ValueError("Non-finite mesh vertex")
            lo[j % 3] = min(lo[j % 3], value)
            hi[j % 3] = max(hi[j % 3], value)
    if max(hi[i] - lo[i] for i in range(3)) > 1:
        raise ValueError("Unexpected mesh scale; this importer expects metres")
    return {"triangles": count, "boundsMin": lo, "boundsMax": hi, "sha256": sha256(path)}


def import_model(source, output):
    root = ET.parse(source / "model/so101_new_calib.urdf").getroot()
    materials = {m.attrib["name"]: vector(m.find("color").attrib["rgba"], 4)
                 for m in root.findall("material")}
    meshes = {}
    links = []
    for link in root.findall("link"):
        visuals = []
        for visual in link.findall("visual"):
            origin, mesh = visual.find("origin"), visual.find("geometry/mesh")
            relative = Path(mesh.attrib["filename"])
            if relative.parent.as_posix() != "assets" or relative.suffix != ".stl":
                raise ValueError("Unexpected URDF mesh path")
            mesh_path = source / "model" / relative
            resource = "SO101/Meshes/" + relative.stem
            if relative.name not in meshes:
                meshes[relative.name] = inspect_binary_stl(mesh_path)
                meshes[relative.name]["resource"] = resource
                shutil.copyfile(mesh_path, output / "Meshes" / (relative.stem + ".bytes"))
            visuals.append({"meshResource": resource,
                            "xyz": vector(origin.get("xyz")), "rpy": vector(origin.get("rpy")),
                            "scale": vector(mesh.get("scale"), default=[1.0, 1.0, 1.0]),
                            "color": materials[visual.find("material").get("name")]})
        links.append({"name": link.get("name"), "visuals": visuals})
    joints = []
    for joint in root.findall("joint"):
        origin, axis, limit = joint.find("origin"), joint.find("axis"), joint.find("limit")
        joints.append({"name": joint.get("name"), "type": joint.get("type"),
                       "parent": joint.find("parent").get("link"), "child": joint.find("child").get("link"),
                       "originXyz": vector(origin.get("xyz")), "originRpy": vector(origin.get("rpy")),
                       "axis": vector(axis.get("xyz")),
                       "limitLower": finite(limit.get("lower")) if limit is not None else 0.0,
                       "limitUpper": finite(limit.get("upper")) if limit is not None else 0.0})
    children = {j["child"] for j in joints}
    roots = {l["name"] for l in links} - children
    if roots != {"base_link"} or len(joints) != 7:
        raise ValueError("Unexpected robot graph")
    profile = {"schemaVersion": 1, "profileId": PROFILE_ID, "rootLink": "base_link",
               "tcpLink": "gripper_frame_link", "sourceRevision": MODEL_REVISION,
               "sourceUrdfSha256": URDF_SHA256, "mappingId": MAPPING_ID,
               "mappingVerified": False, "gripperMappingVerified": False,
               "displayJointOffsetsDegrees": json.loads((Path(__file__).resolve().parents[3]/"docs/evidence/SO101-0.4.0-bench-errors.json").read_text(encoding="utf-8"))["candidateDegrees"],
               "gripperDisplayNote": "Estimated jaw angles use measured closed and 66 mm cylinder anchors (1.09%, 31.93%) and the nominal upper URDF limit. Original readings stay unchanged.",
               "armMapping": "Measured radians retain their original meaning. The display uses bench-derived joint offsets for geometry and fixed-jaw FK. Absolute TCP mapping remains unverified.",
               "units": "metres and radians", "coordinateSpace": "URDF right-handed coordinates; no Unity conversion applied to these assets",
               "license": "Apache-2.0", "links": links, "joints": joints, "meshes": meshes,
               "uniqueMeshTriangles": sum(x["triangles"] for x in meshes.values()),
               "instancedVisualTriangles": sum(meshes[Path(v["meshResource"]).name + ".stl"]["triangles"] for l in links for v in l["visuals"])}
    return profile


def generate(source, output):
    manifest = verify_source(source)
    output.mkdir(parents=True, exist_ok=True)
    (output / "Meshes").mkdir(exist_ok=True)
    samples, source_origin = read_samples(source / "recording/trajectory.csv")
    episode = json.loads((source / "recording/episode.json").read_text())
    dt = [b["timeSeconds"] - a["timeSeconds"] for a, b in zip(samples, samples[1:])]
    median = statistics.median(dt)
    max_gap = round(3 * median, 6)
    long_gaps = [{"startSeconds": a["timeSeconds"], "endSeconds": b["timeSeconds"]}
                 for a, b in zip(samples, samples[1:]) if b["timeSeconds"] - a["timeSeconds"] > max_gap]
    profile = import_model(source, output)
    notes = [
        "Actual policy-rollout record supplied from the user's existing GX10 archive; not synthetic or a new execution.",
        "CSV action is labeled clipped command in episode.json, but inspected producer logs a before send()'s clipping and discards send_action()'s return. Its exact capture-time code revision is not embedded. Target semantic remains unverified; q_cmd and q_plan are absent.",
        "t_wall_s is a relative perf_counter loop-start timestamp before observation and action. Separate acquisition/command timestamps and absolute clock origin are unavailable.",
        "Observation precedes action in each row. Same-row differences are not tracking-error measurements.",
        "Arm data is converted from source degrees to radians; gripper remains percent. Original CSV values are retained in the audit source archive.",
        "Linear measured display only across gaps <=3 times observed median cadence; recorded target is held within valid intervals. Long gaps are explicitly marked.",
        "Recorded outcome metadata says success, but this import did not independently view video; current object outcome is Unknown. No virtual payload attachment is inferred.",
        "Nominal URDF rendering is not physical alignment verification or robot execution validation."
    ]
    bundle = {"schemaVersion": 1, "runId": manifest["recording_id"], "sourceType": "Recorded",
              "title": "SO-101 recorded run", "robotProfileId": PROFILE_ID,
              "modelHash": URDF_SHA256, "calibrationId": CALIBRATION_SHA256,
              "mappingId": MAPPING_ID, "mappingVerified": False,
              "targetSemantic": "RecordedTargetUnverified", "clockDomain": "recording-relative-perf-counter-loop-start",
              "sourceTimeOriginSeconds": source_origin, "sourceTimeUnit": "seconds",
              "sourceAbsoluteTimeKnown": False, "jointNames": ARM, "jointUnit": "radians", "gripperUnit": "percent",
              "durationSeconds": samples[-1]["timeSeconds"], "interpolation": "LinearMeasured_HoldTarget",
              "maxInterpolationGapSeconds": max_gap, "sourceMedianCadenceSeconds": median,
              "sourceMaxGapSeconds": max(dt), "longGaps": long_gaps,
              "hasQPlan": False, "hasVerifiedQCmd": False, "hasQMeas": True,
              "taskOutcome": "Unknown", "executionStatus": "HistoricalRecord",
              "provenance": {"sourceCsvSha256": sha256(source / "recording/trajectory.csv"),
                             "sourceEpisodeSha256": sha256(source / "recording/episode.json"),
                             "inspectedProducerRevision": manifest["repo_revision"], "captureProducerRevisionKnown": False,
                             "notes": notes}, "samples": samples}
    for name, obj in [("run.json", bundle), ("robot-profile.json", profile), ("source-provenance.json", manifest)]:
        (output / name).write_text(json.dumps(obj, ensure_ascii=False, indent=2, allow_nan=False) + "\n", encoding="utf-8")
    license_text = (source / "model/LICENSE").read_text()
    attribution = ("SO-101 visual geometry: TheRobotStudio/SO-ARM100\n"
                   "https://github.com/TheRobotStudio/SO-ARM100\nRevision: " + MODEL_REVISION + "\n"
                   "URDF: Simulation/SO101/so101_new_calib.urdf\n"
                   "Exact binary STL bytes are preserved, renamed .bytes for Unity loading.\n"
                   "No experimental twin-calibration offsets were applied.\n\n" + license_text)
    (output / "Attribution.txt").write_text(attribution, encoding="utf-8")
    (output / "RecordingNotes.txt").write_text("\n\n".join(notes) + "\n", encoding="utf-8")
    return {"runId": bundle["runId"], "samples": len(samples), "durationSeconds": bundle["durationSeconds"],
            "maxInterpolationGapSeconds": max_gap, "longGaps": long_gaps,
            "uniqueMeshTriangles": profile["uniqueMeshTriangles"], "instancedVisualTriangles": profile["instancedVisualTriangles"],
            "generatedRunSha256": sha256(output / "run.json"), "generatedProfileSha256": sha256(output / "robot-profile.json")}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    print(json.dumps(generate(args.source, args.output), indent=2))
