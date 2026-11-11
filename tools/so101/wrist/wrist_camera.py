"""On-demand OpenMV wrist preview. This process opens only the identified camera."""
import argparse
import contextlib
import io
import ipaddress
import logging
import signal
import socketserver
import struct
import subprocess
import threading
import time
from pathlib import Path

import serial
from serial.tools import list_ports
from openmv import Camera
import openmv.camera as sdk
from PIL import Image


SERIAL = "085e070000000000"
PORT = Path("/dev/serial/by-id/usb-OpenMV_OpenMV_Camera_" + SERIAL + "-if00")
REQUEST = b"WRIST1\n"
HEADER = struct.Struct("!4sIIII")
FRAME, STARTING, BUSY, UNAVAILABLE, UNCHANGED = range(5)
MAX_JPEG = 192 * 1024
LEASE = 2.0
PERIOD = 1 / 12
# Neubius AE3 wrist settings, loaded into RAM with the OpenMV Protocol V2 host SDK.
GATE = "glwrist1"
CAPTURE = """import csi, protocol, time
c = csi.CSI()
c.reset()
c.pixformat(csi.RGB565)
c.framesize(csi.QVGA)
c.snapshot(time=1500)
c.auto_gain(False, gain_db=18.0)
c.auto_exposure(False, exposure_us=10000)
c.auto_whitebal(False, rgb_gain_db=(4.67, 0.0, 4.39))
c.snapshot(time=200)
class Preview:
    until = time.ticks_ms()
    def write(self, offset, data):
        self.until = time.ticks_add(time.ticks_ms(), 2500 if data[0] else 0)
        return len(data)
preview = Preview()
gate = protocol.register(name="glwrist1", backend=preview)
while True:
    if time.ticks_diff(preview.until, time.ticks_ms()) > 0:
        c.snapshot()
    else:
        time.sleep_ms(20)
"""


class CameraBusy(Exception):
    pass


class BoundedSerial:
    def __getattr__(self, name):
        return getattr(serial, name)

    @staticmethod
    def Serial(*args, **kwargs):
        return serial.Serial(*args, **dict(kwargs, write_timeout=1, exclusive=True))


@contextlib.contextmanager
def deadline(seconds):
    signal.setitimer(signal.ITIMER_REAL, seconds)
    try:
        yield
    finally:
        signal.setitimer(signal.ITIMER_REAL, 0)


def connect_camera():
    device = PORT.resolve(strict=True)
    if not any(p.device == str(device) and p.vid == 0x37C5 and p.serial_number == SERIAL for p in list_ports.comports()):
        raise OSError("OpenMV USB identity mismatch")
    if subprocess.run(["fuser", str(device)], capture_output=True).returncode == 0:
        raise CameraBusy("OpenMV is in use")
    sdk.serial = BoundedSerial()
    cam = Camera(str(PORT), timeout=.8, max_retry=2, max_payload=32768)
    with deadline(4):
        cam.connect()
    return cam


@contextlib.contextmanager
def open_camera():
    cam = connect_camera()
    try:
        with deadline(7):
            if not cam.has_channel(GATE):
                cam.exec(CAPTURE)
                limit = time.monotonic() + 5
                while not cam.has_channel(GATE):
                    if time.monotonic() >= limit:
                        raise OSError("Wrist script did not start: " + str(cam.read_stdout())[-240:])
                    time.sleep(.2)
                    cam.update_channels()
            if not cam.channel_write(GATE, b"\x01"):
                raise OSError("Camera did not enable wrist capture")
            cam.streaming(True)
            # A board can retain its last framebuffer while USB is closed.
            while cam.read_frame() is None:
                time.sleep(.015)
        yield cam
    finally:
        if cam.is_connected():
            try:
                with deadline(1.5):
                    if cam.has_channel(GATE):
                        cam.channel_write(GATE, b"\x00")
                    cam.streaming(False)
            finally:
                # The AE3 5.0.1 stop command can stall the link. Release USB as in neubius.
                cam.disconnect()


def encode(frame):
    if (frame["width"], frame["height"]) != (320, 200) or len(frame["data"]) != 320 * 200 * 3:
        raise ValueError("Invalid OpenMV RGB frame")
    with Image.frombytes("RGB", (320, 200), bytes(frame["data"])) as im, io.BytesIO() as buf:
        im.save(buf, format="JPEG", quality=78)
        data = buf.getvalue()
    if not 0 < len(data) <= MAX_JPEG:
        raise ValueError("Invalid JPEG length")
    return data


class WristFrames:
    def __init__(self, opener=open_camera, background=True):
        self.opener = opener
        self.lock = threading.Condition()
        self.stop = threading.Event()
        self.until = 0
        self.sequence = 0
        self.captured = 0
        self.jpeg = None
        self.state = STARTING
        self.worker = threading.Thread(target=self.run, daemon=True) if background else None
        if self.worker:
            self.worker.start()

    def reply(self, previous):
        with self.lock:
            now = time.monotonic()
            current = now < self.until
            self.until = now + LEASE
            self.lock.notify()
            age = max(0, int((now - self.captured) * 1000))
            if current and self.jpeg is not None and age <= 750:
                if self.sequence != previous:
                    return FRAME, self.sequence, age, self.jpeg
                return UNCHANGED, self.sequence, age, b""
            return self.state if current and self.state != FRAME else STARTING, 0, 0, b""

    def run(self):
        while not self.stop.is_set():
            with self.lock:
                self.lock.wait_for(lambda: self.stop.is_set() or time.monotonic() < self.until)
                if self.stop.is_set():
                    return
                self.jpeg = None
                self.state = STARTING
            try:
                with self.opener() as cam:
                    last_good = time.monotonic()
                    renewed = last_good
                    print("wrist camera opened", flush=True)
                    while not self.stop.is_set() and time.monotonic() < self.until:
                        start = time.monotonic()
                        if self.worker is None:
                            with deadline(2):
                                if start - renewed >= 1:
                                    if not cam.channel_write(GATE, b"\x01"):
                                        raise OSError("Wrist capture lease lost")
                                    renewed = start
                                frame = cam.read_frame()
                        else:
                            frame = cam.read_frame()
                        if frame is None:
                            if start - last_good > 3:
                                raise OSError("No recent OpenMV frame")
                            self.stop.wait(.02)
                            continue
                        captured = time.monotonic()
                        jpeg = encode(frame)
                        with self.lock:
                            self.jpeg, self.captured, self.state = jpeg, captured, FRAME
                            self.sequence = self.sequence % 0xffffffff + 1
                        last_good = captured
                        self.stop.wait(max(0, start + PERIOD - time.monotonic()))
                print("wrist camera released", flush=True)
                with self.lock:
                    self.jpeg, self.state = None, STARTING
            except Exception as error:
                with self.lock:
                    self.jpeg = None
                    self.state = BUSY if isinstance(error, CameraBusy) else UNAVAILABLE
                print("wrist camera unavailable:", error, flush=True)
                self.stop.wait(2)

    def close(self):
        self.stop.set()
        with self.lock:
            self.lock.notify()
        if self.worker:
            self.worker.join()


class Handler(socketserver.StreamRequestHandler):
    def handle(self):
        self.request.settimeout(4)
        previous = 0
        try:
            while self.rfile.readline(16) == REQUEST:
                state, seq, age, jpeg = self.server.frames.reply(previous)
                self.wfile.write(HEADER.pack(b"GLW1", state, seq, age, len(jpeg)) + jpeg)
                if state == FRAME:
                    previous = seq
        except (OSError, TimeoutError):
            pass


class Server(socketserver.ThreadingTCPServer):
    allow_reuse_address = True
    daemon_threads = True
    def verify_request(self, request, address):
        return address[0] in self.peers


def main():
    args = argparse.ArgumentParser()
    args.add_argument("--bind", required=True, type=ipaddress.IPv4Address)
    args.add_argument("--peer", action="append", required=True, type=ipaddress.IPv4Address)
    args.add_argument("--port", type=int, default=48711)
    opts = args.parse_args()
    if not opts.bind.is_private:
        args.error("Set the local camera-preview LAN address")
    logging.getLogger().setLevel(logging.WARNING)
    with Server((str(opts.bind), opts.port), Handler) as server:
        server.peers = {str(ip) for ip in opts.peer}
        server.frames = WristFrames(background=False)
        def timed_out(*_):
            raise TimeoutError("OpenMV USB operation timed out")
        signal.signal(signal.SIGALRM, timed_out)
        for signum in (signal.SIGTERM, signal.SIGINT):
            signal.signal(signum, lambda *_: server.frames.close())
        network = threading.Thread(target=server.serve_forever, daemon=True)
        network.start()
        try:
            print("wrist preview listening", server.server_address, flush=True)
            server.frames.run()
        finally:
            server.frames.close()
            server.shutdown()
            network.join()


if __name__ == "__main__":
    main()
