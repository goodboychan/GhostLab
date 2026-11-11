import math
import unittest

import scservo_sdk as scs
from telemetry import ReadOnlyPort, validate_read_packet, normalized_position, signed_magnitude


def packet(opcode=2, motor_id=1, address=56, length=15):
    data = [255, 255, motor_id, 4, opcode, address, length]
    return data + [(~sum(data[2:])) & 255]


class NeverWrite:
    def write(self, data):
        raise AssertionError("A forbidden motor command reached the serial device")

    def reset_input_buffer(self):
        pass


class ReadOnlyTests(unittest.TestCase):
    def test_all_non_read_instructions_are_blocked(self):
        for opcode in range(256):
            if opcode == 2:
                continue
            with self.subTest(opcode=opcode), self.assertRaises(PermissionError):
                validate_read_packet(packet(opcode=opcode))

    def test_broadcast_unknown_ids_registers_and_corruption_blocked(self):
        cases = [packet(motor_id=x) for x in (0, 7, 253, 254, 255)]
        cases += [packet(address=42, length=2), packet(length=16), packet()[:-1]]
        corrupt = packet(); corrupt[-1] ^= 1; cases.append(corrupt)
        for case in cases:
            with self.subTest(packet=case), self.assertRaises(PermissionError):
                validate_read_packet(case)

    def test_sdk_torque_and_goal_write_blocked_at_transport(self):
        for address, value, width in [(40, 0, 1), (40, 1, 1), (42, 2048, 2), (31, 0, 2)]:
            port = ReadOnlyPort("unused")
            port.ser = NeverWrite()
            handler = scs.PacketHandler(0)
            write = handler.write1ByteTxRx if width == 1 else handler.write2ByteTxRx
            with self.subTest(address=address, value=value), self.assertRaises(PermissionError):
                write(port, 1, address, value)
            self.assertEqual(port.read_packets_sent, 0)
            self.assertEqual(port.blocked_packets, 1)

    def test_valid_read_packet(self):
        self.assertEqual(validate_read_packet(packet()), bytes(packet()))

    def test_arm_units_do_not_apply_eeprom_offset_twice(self):
        calibration = {"range_min": 1000, "range_max": 3000, "homing_offset": -1998, "drive_mode": 0}
        self.assertEqual(normalized_position("shoulder_pan", 2000, calibration)["position_radians"], 0)
        value = normalized_position("shoulder_pan", 2500, calibration)
        self.assertAlmostEqual(value["position_radians"], 500 * 2 * math.pi / 4095)

    def test_gripper_is_percent_not_an_arm_angle(self):
        calibration = {"range_min": 2000, "range_max": 3000, "drive_mode": 0}
        self.assertEqual(normalized_position("gripper", 1500, calibration), {"gripper_percent": 0})
        self.assertEqual(normalized_position("gripper", 2500, calibration), {"gripper_percent": 50})
        calibration["drive_mode"] = 1
        self.assertEqual(normalized_position("gripper", 3500, calibration), {"gripper_percent": 0})

    def test_signed_encoder_and_homing(self):
        self.assertEqual(signed_magnitude(0x8003, 15), -3)
        self.assertEqual(signed_magnitude((1 << 11) | 1998, 11), -1998)


if __name__ == "__main__":
    unittest.main()
