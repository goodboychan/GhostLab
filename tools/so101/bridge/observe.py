"""Serve the newest measured Follower state to explicitly named LAN observers."""
from __future__ import annotations

import argparse
import ipaddress
import json
import math
from pathlib import Path
import re
import signal
import socket
import threading
import time
import uuid

from telemetry import CALIBRATION_SHA256, EXPECTED_SERIAL, FollowerReader, JOINTS

PORT = 48710
SAMPLE_PERIOD = 0.1
SUBSCRIPTION_SECONDS = 1.5
PROFILE = "so101-new-calib-a758567c-nominal-v1"
MAPPING = "lerobot-degrees-to-urdf-nominal-unverified-v1"
MODEL_HASH = "3a65d2d35e68a8d2f0c2cc176d19b884506543c93ba72980145b80abe276022c"
JOINT_SCHEMA = "so101.arm5.rad.gripperPercent.v1"
REQUEST = re.compile(rb"OBS1 ([0-9a-f]{32}) ([1-9][0-9]{0,15})")


def parse_request(data):
    match = REQUEST.fullmatch(data)
    return (match[1].decode("ascii"), int(match[2])) if match else None


def make_frame(sample, session, clock, begin, end):
    joints = sample["joints"]
    if (sample["usb_serial"] != EXPECTED_SERIAL or sample["calibration_sha256"] != CALIBRATION_SHA256
            or sample["source"] != "measured" or sample["mode"] != "read_only"
            or [j["name"] for j in joints] != list(JOINTS)
            or not sample["normalized_valid"]
            or not all(j["calibration_matches"] for j in joints)):
        raise ValueError("Follower feedback or calibration is invalid")
    outside = [j["name"] for j in joints if not j["within_calibrated_range"]]
    angles = [j["position_radians"] for j in joints[:5]]
    # The arm's single-turn encoder conversion is linear. Gripper percent clips at the taught ends.
    grip = joints[5]["gripper_percent"] if joints[5]["within_calibrated_range"] else None
    if not all(math.isfinite(x) for x in angles) or (grip is not None and not 0 <= grip <= 100):
        raise ValueError("Invalid joint units")
    frame = {"kind": "measured_outside_range" if outside else "measured", "valid": True, "robotId": EXPECTED_SERIAL,
            "sessionId": session, "sequence": sample["sequence"], "clockDomain": clock,
            "readStartMonotonicSeconds": begin, "robotMonotonicSeconds": end,
            "sampledUtc": sample["sampled_at_utc"], "profileId": PROFILE, "modelHash": MODEL_HASH,
            "mappingId": MAPPING, "calibrationId": CALIBRATION_SHA256, "jointSchema": JOINT_SCHEMA,
            "qMeasRad": angles, "gripperPercent": grip, "mappingVerified": False}
    if outside:
        frame["outsideRangeJoints"] = outside
    if grip is None:
        ticks = joints[5]["position_ticks"]
        if not isinstance(ticks, int) or not 0 <= ticks <= 4095:
            raise ValueError("Invalid gripper encoder value")
        frame["gripperTicks"] = ticks
    return frame


class LatestState:
    def __init__(self, reader_factory=FollowerReader):
        self.reader_factory = reader_factory
        self.clock = "gx10.monotonic." + Path("/proc/sys/kernel/random/boot_id").read_text().strip()
        self.lock = threading.Condition()
        self.stopping = False
        self.requested_until = 0.0
        self.latest = None
        self.status = "waiting"
        self.worker = threading.Thread(target=self.run, name="follower-observer", daemon=True)
        self.worker.start()

    def response(self, observer, poll):
        with self.lock:
            now = time.monotonic()
            has_current_lease = now < self.requested_until
            self.requested_until = now + SUBSCRIPTION_SECONDS
            self.lock.notify()
            if has_current_lease and self.latest is not None:
                body = self.latest.copy()
                body["ageSeconds"] = now - body["robotMonotonicSeconds"]
            else:
                body = {"kind": self.status if has_current_lease else "waiting", "valid": False}
        body.update(protocolVersion=1, observerId=observer, poll=poll)
        return json.dumps(body, allow_nan=False, separators=(",", ":")).encode("ascii")

    def wanted(self):
        with self.lock:
            return not self.stopping and time.monotonic() < self.requested_until

    def run(self):
        while True:
            with self.lock:
                self.lock.wait_for(lambda: self.stopping or time.monotonic() < self.requested_until)
                if self.stopping:
                    return
            session = uuid.uuid4().hex
            try:
                with self.reader_factory() as reader:
                    print(f"observer session {session} opened", flush=True)
                    while self.wanted():
                        start = time.monotonic()
                        sample = reader.sample()
                        end = time.monotonic()
                        frame = make_frame(sample, session, self.clock, start, end)
                        with self.lock:
                            self.latest = frame
                            self.status = "waiting"
                        time.sleep(max(0, SAMPLE_PERIOD - (end - start)))
                print(f"observer session {session} closed", flush=True)
                with self.lock:
                    self.latest = None
                    self.status = "waiting"
            except (OSError, RuntimeError, ValueError) as error:
                print(f"observer unavailable: {error}", flush=True)
                with self.lock:
                    self.latest = None
                    self.status = "unavailable"
                    self.lock.wait_for(lambda: self.stopping, timeout=2.0)

    def close(self):
        with self.lock:
            self.stopping = True
            self.lock.notify_all()
        self.worker.join()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--bind", default="127.0.0.1", type=ipaddress.IPv4Address)
    parser.add_argument("--peer", action="append", type=ipaddress.IPv4Address, default=[])
    args = parser.parse_args()
    peers = {str(ip) for ip in args.peer} | {"127.0.0.1"}
    if not args.bind.is_loopback and (not args.bind.is_private or not args.peer):
        parser.error("Specify a local LAN address and at least one observer --peer")
    stopping = threading.Event()
    signal.signal(signal.SIGTERM, lambda *_: stopping.set())
    signal.signal(signal.SIGINT, lambda *_: stopping.set())
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as server:
        server.bind((str(args.bind), PORT))
        server.settimeout(0.3)
        state = LatestState()
        print(f"observing requests on {args.bind}:{PORT}; peers={sorted(peers)}", flush=True)
        try:
            while not stopping.is_set():
                try:
                    data, peer = server.recvfrom(128)
                except socket.timeout:
                    continue
                request = parse_request(data)
                if peer[0] in peers and request:
                    server.sendto(state.response(*request), peer)
        finally:
            state.close()


if __name__ == "__main__":
    main()
