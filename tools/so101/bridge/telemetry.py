"""SO-101 measured-state reader. Only explicitly allowed READ packets can leave.

Register layout and normalization are verified against the user's LeRobot 0.6.1
installation. Values are LeRobot joint coordinates, not registered URDF angles.
No normal LeRobot robot connect/configure/disconnect lifecycle is invoked.
"""
from __future__ import annotations

import argparse
import fcntl
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import termios
import time
from datetime import datetime, timezone

import scservo_sdk as scs
import serial

JOINTS = ("shoulder_pan", "shoulder_lift", "elbow_flex", "wrist_flex", "wrist_roll", "gripper")
EXPECTED_SERIAL = "5AA9017076"
CALIBRATION_SHA256 = "c0065a1448284e2c2594438928cc150268e29b2aa5f55c3dbcd6cd18dc66b982"
CALIBRATION_FILE = Path(__file__).parent / "calibration" / "follower.json"
# Model, limits, phase, homing, operating mode, torque state, measured feedback.
ALLOWED_READS = frozenset({(3, 2), (9, 4), (18, 1), (31, 2), (33, 1), (40, 1), (56, 15)})


def validate_read_packet(packet):
    data = bytes(packet)
    if (len(data) != 8 or data[:2] != b"\xff\xff" or data[2] not in range(1, 7)
            or data[3] != 4 or data[4] != 2 or (data[5], data[6]) not in ALLOWED_READS
            or sum(data[2:]) & 0xFF != 0xFF):
        raise PermissionError("Transport permits only allowlisted unicast READ packets")
    return data


class ReadOnlyPort(scs.PortHandler):
    def __init__(self, name):
        super().__init__(name)
        self.read_packets_sent = 0
        self.blocked_packets = 0

    def setupPort(self, cflag_baud):
        if self.is_open:
            raise RuntimeError("Port already open")
        self.ser = serial.Serial(port=None, baudrate=self.baudrate, timeout=0,
                                 write_timeout=0.25, exclusive=True)
        self.ser.dtr = False
        self.ser.rts = False
        self.ser.port = self.port_name
        try:
            self.ser.open()
            fcntl.ioctl(self.ser.fileno(), termios.TIOCEXCL)
            self.ser.reset_input_buffer()
        except BaseException:
            self.ser.close()
            raise
        self.is_open = True
        self.tx_time_per_byte = 1000.0 / self.baudrate * 10.0
        return True

    def clearPort(self):
        self.ser.reset_input_buffer()

    def getCurrentTime(self):
        return time.monotonic() * 1000.0

    def writePort(self, packet):
        try:
            data = validate_read_packet(packet)
        except (PermissionError, ValueError):
            self.blocked_packets += 1
            raise
        result = self.ser.write(data)
        if result != len(data):
            raise IOError("Incomplete READ request transmission")
        self.read_packets_sent += 1
        return result

    def closePort(self):
        if self.ser is not None:
            self.ser.close()
        self.is_open = False


def word(data, offset=0):
    return data[offset] | data[offset + 1] << 8


def signed_magnitude(value, bit):
    magnitude = value & ((1 << bit) - 1)
    return -magnitude if value & (1 << bit) else magnitude


def normalized_position(name, raw, calibration):
    lo, hi = calibration["range_min"], calibration["range_max"]
    if hi <= lo:
        raise ValueError("Invalid calibration range")
    if name == "gripper":
        percent = (min(hi, max(lo, raw)) - lo) * 100.0 / (hi - lo)
        if calibration["drive_mode"]:
            percent = 100.0 - percent
        return {"gripper_percent": percent}
    # Present_Position already incorporates the motor's EEPROM homing offset.
    degrees = (raw - (lo + hi) / 2.0) * 360.0 / 4095.0
    return {"position_degrees": degrees, "position_radians": math.radians(degrees)}


def identify_device(port):
    path = Path(port).resolve(strict=True)
    if not path.name.startswith("ttyACM"):
        raise RuntimeError("Expected the identified USB ACM follower")
    device = (Path("/sys/class/tty") / path.name / "device").resolve(strict=True)
    identity = None
    for parent in (device, *device.parents):
        if (parent / "idVendor").is_file():
            identity = {key: (parent / key).read_text().strip()
                        for key in ("idVendor", "idProduct", "serial")}
            break
    if identity != {"idVendor": "1a86", "idProduct": "55d3", "serial": EXPECTED_SERIAL}:
        raise RuntimeError(f"Unexpected USB identity: {identity}")
    owner_check = subprocess.run(["fuser", str(path)], capture_output=True, text=True)
    if owner_check.returncode != 1 or owner_check.stdout.strip():
        raise RuntimeError("Port is busy or ownership check failed; close other robot programs")
    return {"path": str(path), **identity}


class FollowerReader:
    def __init__(self, port="/dev/so101_follower", calibration=CALIBRATION_FILE):
        payload = Path(calibration).read_bytes()
        if hashlib.sha256(payload).hexdigest() != CALIBRATION_SHA256:
            raise ValueError("Calibration file differs from the audited follower profile")
        self.calibration = json.loads(payload)
        if set(self.calibration) != set(JOINTS):
            raise ValueError("Unexpected joints in calibration")
        for motor_id, name in enumerate(JOINTS, 1):
            if self.calibration[name]["id"] != motor_id:
                raise ValueError("Calibration motor IDs differ from the profile")
        self.port = ReadOnlyPort(port)
        self.packet = scs.PacketHandler(0)
        self.profile = {}
        self.sequence = 0
        self.identity = None

    def __enter__(self):
        self.identity = identify_device(self.port.port_name)
        try:
            self.port.openPort()
            for motor_id, name in enumerate(JOINTS, 1):
                model = word(self.read(motor_id, 3, 2))
                if model != 777:
                    raise RuntimeError(f"ID {motor_id}: unexpected motor model {model}")
                limits = self.read(motor_id, 9, 4)
                actual = {"model_number": model, "range_min": word(limits),
                          "range_max": word(limits, 2),
                          "homing_offset": signed_magnitude(word(self.read(motor_id, 31, 2)), 11),
                          "phase": self.read(motor_id, 18, 1)[0],
                          "operating_mode": self.read(motor_id, 33, 1)[0]}
                actual["calibration_matches"] = all(actual[key] == self.calibration[name][key]
                                                     for key in ("range_min", "range_max", "homing_offset"))
                self.profile[name] = actual
        except BaseException:
            self.port.closePort()
            raise
        return self

    def __exit__(self, *args):
        self.port.closePort()

    def read(self, motor_id, address, length):
        data, result, error = self.packet.readTxRx(self.port, motor_id, address, length)
        if result != scs.COMM_SUCCESS or len(data) != length or error:
            raise IOError(f"ID {motor_id}, register {address}: {self.packet.getTxRxResult(result)}, motor_error={error}")
        return data

    def sample(self):
        start = time.monotonic()
        joints = []
        for motor_id, name in enumerate(JOINTS, 1):
            feedback = self.read(motor_id, 56, 15)
            raw = signed_magnitude(word(feedback), 15)
            profile = self.profile[name]
            torque = self.read(motor_id, 40, 1)[0]
            valid = (profile["calibration_matches"] and not profile["phase"] & 0x10
                     and profile["operating_mode"] == 0 and 0 <= raw <= 4095
                     and feedback[9] == 0 and torque in (0, 1))
            entry = {"name": name, "id": motor_id, "position_ticks": raw,
                     "torque_enabled": torque, "voltage_v": feedback[6] / 10.0,
                     "temperature_c": feedback[7], "status_register": feedback[9],
                     "moving": feedback[10], "current_raw": word(feedback, 13),
                     "calibration_matches": profile["calibration_matches"],
                     "normalized_valid": bool(valid),
                     "within_calibrated_range": self.calibration[name]["range_min"] <= raw <= self.calibration[name]["range_max"]}
            if valid:
                entry.update(normalized_position(name, raw, self.calibration[name]))
            joints.append(entry)
        self.sequence += 1
        return {"schema_version": 1, "sequence": self.sequence,
                "sampled_at_utc": datetime.now(timezone.utc).isoformat(),
                "acquisition_ms": (time.monotonic() - start) * 1000.0,
                "source": "measured", "mode": "read_only", "usb_serial": EXPECTED_SERIAL,
                "coordinate_space": "lerobot_0.6.1_calibrated_joints",
                "urdf_alignment_verified": False, "calibration_sha256": CALIBRATION_SHA256,
                "normalized_valid": all(j["normalized_valid"] for j in joints),
                "joints": joints, "read_packets_sent": self.port.read_packets_sent,
                "blocked_packets": self.port.blocked_packets}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--samples", type=int, default=1)
    parser.add_argument("--hz", type=float, default=10.0)
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    if not 1 <= args.samples <= 6000 or not 0 < args.hz <= 20:
        parser.error("Use 1..6000 samples at >0..20 Hz")
    samples = []
    with FollowerReader() as reader:
        profile = reader.profile
        for index in range(args.samples):
            started = time.monotonic()
            samples.append(reader.sample())
            if index + 1 < args.samples:
                time.sleep(max(0.0, 1.0 / args.hz - (time.monotonic() - started)))
    report = {"profile": profile, "samples": samples, "port_closed": True}
    if args.output:
        # Each run is evidence; an existing report is never silently replaced.
        with args.output.open("x") as stream:
            json.dump(report, stream, indent=2, allow_nan=False)
            stream.write("\n")
    print(json.dumps({"sample_count": len(samples), "profile": profile,
                      "first": samples[0], "last": samples[-1], "port_closed": True}, allow_nan=False))


if __name__ == "__main__":
    main()
