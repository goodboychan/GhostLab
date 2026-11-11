import csv
import json
import math
import os
from pathlib import Path
import struct
import tempfile
import unittest

from import_s0 import ARM, read_samples, inspect_binary_stl, verify_source


class ImportTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.root = Path(self.tmp.name)
        self.csv = self.root / "trajectory.csv"

    def tearDown(self):
        self.tmp.cleanup()

    def write_rows(self, mutate=None):
        keys = ["frame_index", "t_wall_s", "t_video_s"]
        keys += [prefix + "." + joint for prefix in ["state", "action"] for joint in ARM + ["gripper"]]
        rows = []
        for i, t in enumerate([0.0, 0.0333, 0.0666]):
            row = {key: "10" for key in keys}
            row.update(frame_index=str(i), t_wall_s=str(t), t_video_s=str(i / 30))
            rows.append(row)
        if mutate:
            mutate(rows)
        with self.csv.open("w", newline="") as stream:
            writer = csv.DictWriter(stream, fieldnames=keys)
            writer.writeheader(); writer.writerows(rows)

    def test_nan_is_rejected(self):
        self.write_rows(lambda rows: rows[1].update({"state.elbow_flex": "NaN"}))
        with self.assertRaises(ValueError):
            read_samples(self.csv)

    def test_reordered_timestamp_is_rejected(self):
        self.write_rows(lambda rows: rows[2].update({"t_wall_s": "0.02"}))
        with self.assertRaises(ValueError):
            read_samples(self.csv)

    def test_missing_channel_is_absent_not_zero(self):
        self.write_rows(lambda rows: rows[1].update({"state.elbow_flex": ""}))
        samples, _ = read_samples(self.csv)
        self.assertFalse(samples[1]["measuredValid"])
        self.assertIsNone(samples[1]["measuredRadians"])
        self.assertTrue(samples[1]["targetValid"])

    def test_unclipped_target_and_gripper_unit_are_preserved(self):
        self.write_rows(lambda rows: rows[1].update({"action.elbow_flex": "210", "action.gripper": "105.5"}))
        samples, _ = read_samples(self.csv)
        self.assertAlmostEqual(samples[1]["targetRadians"][2], math.radians(210))
        self.assertEqual(samples[1]["targetGripperPercent"], 105.5)

    def test_binary_stl_geometry_and_truncation(self):
        path = self.root / "one.stl"
        data = b"fixture".ljust(80, b"\0") + struct.pack("<I", 1)
        data += struct.pack("<12fH", 0, 0, 1, 0, 0, 0, 0.1, 0, 0, 0, 0.2, 0, 0)
        path.write_bytes(data)
        result = inspect_binary_stl(path)
        self.assertEqual(result["triangles"], 1)
        self.assertAlmostEqual(result["boundsMax"][1], 0.2)
        path.write_bytes(data[:-1])
        with self.assertRaises(ValueError):
            inspect_binary_stl(path)

    def test_actual_archive_and_round_trip_units(self):
        source = Path(os.environ.get("GHOSTLAB_SO101_SOURCE",Path(__file__).parent / "source"))
        manifest = verify_source(source)
        samples, origin = read_samples(source / "recording/trajectory.csv")
        with (source / "recording/trajectory.csv").open() as stream:
            rows = list(csv.DictReader(stream))
        self.assertEqual(manifest["recording_id"], "rollout_main012_1008_004335")
        self.assertEqual(len(samples), 1797)
        self.assertEqual(origin, 0)
        self.assertAlmostEqual(samples[-1]["timeSeconds"], 59.9751)
        for row, sample in zip(rows, samples):
            for i, name in enumerate(ARM):
                self.assertAlmostEqual(math.degrees(sample["measuredRadians"][i]), float(row["state." + name]), places=10)
                self.assertAlmostEqual(math.degrees(sample["targetRadians"][i]), float(row["action." + name]), places=10)


if __name__ == "__main__":
    unittest.main()
