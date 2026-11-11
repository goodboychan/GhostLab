import contextlib
import threading
import time
import unittest
from unittest.mock import patch

import wrist_camera as wrist


class WristTests(unittest.TestCase):
    def test_capture_runs_only_for_requests_and_releases_on_idle(self):
        opened, closed = threading.Event(), threading.Event()
        class Fake:
            def read_frame(self):
                return {"width": 320, "height": 200, "data": bytes(320 * 200 * 3)}
        @contextlib.contextmanager
        def opener():
            opened.set()
            try:
                yield Fake()
            finally:
                closed.set()
        with patch.object(wrist, "LEASE", .18):
            frames = wrist.WristFrames(opener)
            try:
                self.assertFalse(opened.is_set())
                self.assertEqual(frames.reply(0)[0], wrist.STARTING)
                self.assertTrue(opened.wait(1))
                deadline = time.monotonic() + 1
                state, seq, age, data = frames.reply(0)
                while state != wrist.FRAME and time.monotonic() < deadline:
                    time.sleep(.005)
                    state, seq, age, data = frames.reply(0)
                self.assertEqual(state, wrist.FRAME)
                self.assertTrue(data.startswith(b"\xff\xd8"))
                self.assertEqual(frames.reply(seq)[0], wrist.UNCHANGED)
                self.assertTrue(closed.wait(2))
            finally:
                frames.close()

    def test_bad_dimensions_or_rgb_payload_are_rejected(self):
        for size, data in [((640, 480), b""), ((320, 200), bytes(320))]:
            with self.assertRaises(ValueError):
                wrist.encode({"width": size[0], "height": size[1], "data": data})


if __name__ == "__main__":
    unittest.main()
