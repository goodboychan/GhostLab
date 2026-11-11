import time
import unittest
from unittest.mock import patch

import observe
from telemetry import JOINTS, EXPECTED_SERIAL, CALIBRATION_SHA256


def fixture():
    joints = [{"name": n, "position_radians": i / 10, "gripper_percent": 75,
               "within_calibrated_range": True, "calibration_matches": True} for i, n in enumerate(JOINTS)]
    return {"usb_serial": EXPECTED_SERIAL, "calibration_sha256": CALIBRATION_SHA256, "sequence": 1,
            "source": "measured", "mode": "read_only", "joints": joints, "normalized_valid": True,
            "sampled_at_utc": "fixture"}


class ObserveTests(unittest.TestCase):
    def test_only_typed_observation_queries_are_recognized(self):
        token = b"c" * 32
        self.assertEqual(observe.parse_request(b"OBS1 " + token + b" 12"), (token.decode(), 12))
        for bad in (b"STOP", b"RUN", b"OBS1 " + token + b" 0", b"OBS1 " + token + b" 1\nRUN"):
            self.assertIsNone(observe.parse_request(bad))

    def test_frame_contains_only_measured_angles_and_separate_gripper(self):
        frame = observe.make_frame(fixture(), "session", "clock", 10, 10.01)
        self.assertEqual(frame["qMeasRad"], [0, .1, .2, .3, .4])
        self.assertEqual(frame["gripperPercent"], 75)
        self.assertNotIn("qCmd", frame)
        self.assertEqual(frame["readStartMonotonicSeconds"], 10)
        self.assertEqual(frame["robotMonotonicSeconds"], 10.01)

    def test_mismatch_cannot_be_published_as_live(self):
        sample = fixture()
        sample["joints"][2]["calibration_matches"] = False
        with self.assertRaises(ValueError):
            observe.make_frame(sample, "session", "clock", 10, 11)

    def test_outside_taught_range_keeps_measured_angles_and_flags_the_channel(self):
        sample = fixture()
        sample["joints"][2].update(within_calibrated_range=False, position_radians=-1.49)
        frame = observe.make_frame(sample, "session", "clock", 10, 10.01)
        self.assertEqual(frame["kind"], "measured_outside_range")
        self.assertEqual(frame["outsideRangeJoints"], ["elbow_flex"])
        self.assertEqual(frame["qMeasRad"][2], -1.49)
        self.assertEqual(frame["gripperPercent"], 75)
        sample["normalized_valid"] = False
        with self.assertRaises(ValueError):
            observe.make_frame(sample, "session", "clock", 11, 11.01)

    def test_outside_gripper_uses_raw_ticks_instead_of_a_saturated_percentage(self):
        sample = fixture()
        sample["joints"][5].update(within_calibrated_range=False, position_ticks=2018, gripper_percent=0)
        frame = observe.make_frame(sample, "session", "clock", 10, 10.01)
        self.assertEqual(frame["outsideRangeJoints"], ["gripper"])
        self.assertIsNone(frame["gripperPercent"])
        self.assertEqual(frame["gripperTicks"], 2018)

    def test_reader_opens_for_observers_and_releases_after_idle(self):
        from threading import Event
        opened, closed = Event(), Event()
        class Reader:
            def __enter__(self):
                opened.set()
                return self
            def __exit__(self, *args):
                closed.set()
            def sample(self):
                return fixture()
        with patch.object(observe, "SUBSCRIPTION_SECONDS", .12), patch.object(observe, "SAMPLE_PERIOD", .02):
            state = observe.LatestState(Reader)
            try:
                self.assertFalse(opened.is_set())
                state.response("a" * 32, 1)
                self.assertTrue(opened.wait(2))
                self.assertTrue(closed.wait(2))
                import json
                reply = json.loads(state.response("a" * 32, 2))
                self.assertEqual(reply["kind"], "waiting")
                self.assertNotIn("qMeasRad", reply)
            finally:
                state.close()


if __name__ == "__main__":
    unittest.main()
