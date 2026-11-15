"""A loopback-only narration recorder. Python standard library, no cloud services."""
from __future__ import annotations

import argparse
import hashlib
import io
import json
import os
from pathlib import Path
import re
import secrets
import socket
import subprocess
import threading
from datetime import datetime, timezone
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import unquote, urlsplit
from urllib.request import urlopen
import uuid
import wave
import webbrowser
import zipfile

APP_ID = 'ghostlab-voice-studio'
VERSION = '1.0.0'
HERE = Path(__file__).resolve().parent
MAX_WAV = 36_000_044
ASSETS = {'/': ('index.html', 'text/html; charset=utf-8'),
          '/guide': ('guide.html', 'text/html; charset=utf-8'),
          '/guide.css': ('guide.css', 'text/css; charset=utf-8'),
          '/guide-data.js': ('guide-data.js', 'text/javascript; charset=utf-8'),
          '/guide-clock.js': ('guide-clock.js', 'text/javascript; charset=utf-8'),
          '/guide.js': ('guide.js', 'text/javascript; charset=utf-8'),
          '/app.js': ('app.js', 'text/javascript; charset=utf-8'),
          '/recorder.js': ('recorder.js', 'text/javascript; charset=utf-8'),
          '/styles.css': ('styles.css', 'text/css; charset=utf-8')}


def atomic_json(path: Path, value):
    staged = path.with_name(path.name + '.' + uuid.uuid4().hex + '.tmp')
    try:
        with staged.open('x', encoding='utf-8', newline='\n') as file:
            json.dump(value, file, indent=2, ensure_ascii=False, allow_nan=False)
            file.write('\n')
            file.flush()
            os.fsync(file.fileno())
        staged.replace(path)
    finally:
        staged.unlink(missing_ok=True)


class Studio:
    def __init__(self, directory: Path):
        self.directory = directory.resolve()
        self.audio_dir = self.directory / 'takes'
        self.audio_dir.mkdir(parents=True, exist_ok=True)
        self.scenes = json.loads((HERE / 'scenes.json').read_text(encoding='utf-8'))
        self.ids = {scene['id'] for scene in self.scenes}
        self.lock = threading.RLock()
        self.token = secrets.token_urlsafe(32)
        self.project_file = self.directory / 'project.json'
        self.project = {'scripts': {}, 'selected': {}}
        if self.project_file.exists():
            self.project = json.loads(self.project_file.read_text(encoding='utf-8'))
            if not isinstance(self.project.get('scripts'), dict) or not isinstance(self.project.get('selected'), dict):
                raise ValueError('The saved project file is invalid. Original take files remain in recordings/takes.')

    def takes(self):
        found = []
        for file in sorted(self.audio_dir.glob('*.take.json')):
            take = json.loads(file.read_text(encoding='utf-8'))
            name = take.get('filename', '')
            if take.get('sceneId') in self.ids and re.fullmatch(r'[a-zA-Z0-9_.-]+\.wav', name):
                if (self.audio_dir / name).is_file():
                    found.append(take)
        return sorted(found, key=lambda t: t['createdUtc'], reverse=True)

    def state(self):
        with self.lock:
            scenes = [{**scene, 'text': self.project['scripts'].get(scene['id'], scene['text'])}
                      for scene in self.scenes]
            return {'app': APP_ID, 'version': VERSION, 'token': self.token,
                    'scenes': scenes, 'takes': self.takes(), 'selected': self.project['selected'],
                    'storagePath': str(self.directory), 'appVersion': '0.6.6'}

    def save_script(self, data):
        scene = data.get('sceneId')
        text = data.get('text')
        if scene not in self.ids or not isinstance(text, str) or not 1 <= len(text.strip()) <= 4000:
            raise ValueError('Choose a scene and enter a script between 1 and 4,000 characters.')
        with self.lock:
            update = {**self.project, 'scripts': {**self.project['scripts'], scene: text.strip()}}
            atomic_json(self.project_file, update)
            self.project = update

    def save_take(self, data, content: bytes):
        scene_id, take_id, text = data.get('sceneId'), data.get('id'), data.get('text')
        if scene_id not in self.ids or not isinstance(take_id, str) or not re.fullmatch(r'[a-f0-9]{32}', take_id):
            raise ValueError('Invalid recording identity.')
        if not isinstance(text, str) or not 1 <= len(text.strip()) <= 4000:
            raise ValueError('The recording needs its script text.')
        if not 44 < len(content) <= MAX_WAV:
            raise ValueError('The audio file is empty or too large.')
        try:
            with wave.open(io.BytesIO(content), 'rb') as audio:
                rate, frames = audio.getframerate(), audio.getnframes()
                if audio.getnchannels() != 1 or audio.getsampwidth() != 2 or audio.getcomptype() != 'NONE':
                    raise ValueError('Expected mono 16-bit PCM WAV.')
                if not 8000 <= rate <= 96000 or not .10 <= frames/rate <= 181:
                    raise ValueError('Record between 0.1 and 180 seconds.')
                raw = audio.readframes(frames)
                if len(raw) != frames*2:
                    raise ValueError('Incomplete WAV recording.')
        except (wave.Error, EOFError) as error:
            raise ValueError('The WAV recording could not be read.') from error
        digest = hashlib.sha256(content).hexdigest()
        with self.lock:
            existing = next((t for t in self.takes() if t['id'] == take_id), None)
            if existing:
                if (existing['sha256'], existing['sceneId'], existing['text']) != (digest, scene_id, text):
                    raise ValueError('That recording identity is already used by different audio.')
                return existing
            scene = next(s for s in self.scenes if s['id'] == scene_id)
            stamp = datetime.now().astimezone().strftime('%Y%m%d-%H%M%S')
            name = f"{scene['number']:02d}_{scene_id}_{stamp}_{take_id[:8]}.wav"
            take = {'id': take_id, 'sceneId': scene_id, 'sceneTitle': scene['title'],
                    'number': scene['number'], 'text': text, 'filename': name,
                    'createdUtc': datetime.now(timezone.utc).isoformat(),
                    'seconds': frames/rate, 'sampleRate': rate, 'frames': frames,
                    'channels': 1, 'bitsPerSample': 16, 'sha256': digest,
                    'quality': {key: data.get('quality', {}).get(key) for key in ('peak', 'rms', 'clippedSamples')},
                    'targetSeconds': scene['targetSeconds']}
            target = self.audio_dir / name
            staged = target.with_suffix('.wav.tmp')
            try:
                with staged.open('xb') as output:
                    output.write(content)
                    output.flush()
                    os.fsync(output.fileno())
                staged.replace(target)
                atomic_json(self.audio_dir / (take_id + '.take.json'), take)
            finally:
                staged.unlink(missing_ok=True)
            return take

    def select(self, data):
        scene, take_id = data.get('sceneId'), data.get('takeId')
        with self.lock:
            if not any(t['sceneId'] == scene and t['id'] == take_id for t in self.takes()):
                raise ValueError('Select a saved take from this scene.')
            update = {**self.project, 'selected': {**self.project['selected'], scene: take_id}}
            atomic_json(self.project_file, update)
            self.project = update

    def export(self):
        with self.lock:
            chosen = [t for t in self.takes() if self.project['selected'].get(t['sceneId']) == t['id']]
            chosen.sort(key=lambda t: t['number'])
            if not chosen:
                raise ValueError('Use at least one take before exporting.')
            output = io.BytesIO()
            with zipfile.ZipFile(output, 'w', compression=zipfile.ZIP_DEFLATED, compresslevel=2) as archive:
                manifest = {'app': APP_ID, 'version': VERSION, 'ghostlabVersion': '0.6.6',
                            'createdUtc': datetime.now(timezone.utc).isoformat(),
                            'missingScenes': [s['id'] for s in self.scenes if s['id'] not in {t['sceneId'] for t in chosen}],
                            'takes': []}
                for take in chosen:
                    name = f"{take['number']:02d}_{take['sceneId']}.wav"
                    archive.write(self.audio_dir / take['filename'], name)
                    archive.writestr(f"scripts/{take['number']:02d}_{take['sceneId']}.txt", take['text']+'\n')
                    manifest['takes'].append({**take, 'filename': name})
                archive.writestr('manifest.json', json.dumps(manifest, indent=2, ensure_ascii=False)+'\n')
            return output.getvalue()


class Handler(BaseHTTPRequestHandler):
    server_version = 'GhostLabVoiceStudio/1.0'

    def setup(self):
        super().setup()
        self.connection.settimeout(20)

    def log_message(self, *args):
        pass

    def send(self, code, payload=b'', content_type='application/json; charset=utf-8', filename=None):
        if isinstance(payload, (dict, list)):
            payload = json.dumps(payload, ensure_ascii=False, allow_nan=False).encode('utf-8')
        self.send_response(code)
        self.send_header('Content-Type', content_type)
        self.send_header('Content-Length', str(len(payload)))
        self.send_header('Cache-Control', 'no-store')
        self.send_header('X-Content-Type-Options', 'nosniff')
        self.send_header('Referrer-Policy', 'no-referrer')
        self.send_header('Permissions-Policy', 'microphone=(self), camera=(), screen-wake-lock=(self)')
        self.send_header('Content-Security-Policy', "default-src 'self'; script-src 'self'; style-src 'self'; media-src 'self' blob:; img-src 'self' data:; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'")
        if filename:
            self.send_header('Content-Disposition', f'attachment; filename="{filename}"')
        self.end_headers()
        try:
            self.wfile.write(payload)
        except (BrokenPipeError, ConnectionResetError):
            pass

    def allowed(self, mutation=False):
        port = self.server.server_port
        hosts = {f'127.0.0.1:{port}', f'localhost:{port}'}
        landing_navigation = (self.command == 'GET' and urlsplit(self.path).path in {'/', '/guide'} and
                              self.headers.get('Sec-Fetch-Mode') == 'navigate' and
                              self.headers.get('Sec-Fetch-Dest') == 'document')
        if self.headers.get('Host') not in hosts or (self.headers.get('Sec-Fetch-Site') == 'cross-site' and not landing_navigation):
            self.send(403, {'error': 'This application is available on this PC only.'})
            return False
        if mutation and (self.headers.get('Origin') not in {f'http://{h}' for h in hosts} or
                         not secrets.compare_digest(self.headers.get('X-Voice-Studio-Token', ''), self.server.studio.token)):
            self.send(403, {'error': 'Reload the Voice Studio page before saving.'})
            return False
        return True

    def do_GET(self):
        if not self.allowed():
            return
        path = urlsplit(self.path).path
        try:
            if path == '/api/health':
                self.send(200, {'app': APP_ID, 'version': VERSION, 'storagePath': str(self.server.studio.directory)})
            elif path == '/api/session':
                self.send(200, self.server.studio.state())
            elif path == '/api/export':
                self.send(200, self.server.studio.export(), 'application/zip', 'GhostLab-Voiceover.zip')
            elif re.fullmatch(r'/api/audio/[a-f0-9]{32}\.wav', path):
                take_id = path.rsplit('/', 1)[-1][:-4]
                take = next((t for t in self.server.studio.takes() if t['id'] == take_id), None)
                if take:
                    self.send(200, (self.server.studio.audio_dir/take['filename']).read_bytes(), 'audio/wav')
                else:
                    self.send(404, {'error': 'The take is unavailable.'})
            elif path in ASSETS:
                file, mime = ASSETS[path]
                self.send(200, (HERE/file).read_bytes(), mime)
            else:
                self.send(404, {'error': 'Not found.'})
        except ValueError as error:
            self.send(400, {'error': str(error)})
        except OSError:
            self.send(500, {'error': 'The local files could not be read. Check the recordings folder.'})

    def do_POST(self):
        if not self.allowed(mutation=True):
            return
        try:
            length = int(self.headers.get('Content-Length', '-1'))
            path = urlsplit(self.path).path
            maximum = MAX_WAV if path == '/api/takes' else 16000
            if not 0 <= length <= maximum:
                raise ValueError('Invalid request size.')
            content = self.rfile.read(length)
            if len(content) != length:
                raise ValueError('The recording upload was interrupted.')
            if path == '/api/takes':
                data = json.loads(unquote(self.headers.get('X-Take-Metadata', '')))
                self.send(201, {'take': self.server.studio.save_take(data, content)})
                return
            data = json.loads(content or b'{}')
            if path == '/api/script':
                self.server.studio.save_script(data)
            elif path == '/api/select':
                self.server.studio.select(data)
            elif path == '/api/folder':
                if os.name == 'nt':
                    os.startfile(self.server.studio.directory)
            elif path == '/api/shutdown':
                self.send(200, {'ok': True})
                threading.Thread(target=self.server.shutdown, daemon=True).start()
                return
            else:
                self.send(404, {'error': 'Not found.'})
                return
            self.send(200, {'ok': True})
        except (ValueError, TypeError, KeyError, OverflowError) as error:
            self.send(400, {'error': str(error) or 'Invalid request.'})
        except (OSError, socket.timeout):
            self.send(500, {'error': 'Could not save on this PC. Keep this page open and use Retry save or Download WAV.'})


def make_server(directory: Path, port=48730):
    server = ThreadingHTTPServer(('127.0.0.1', port), Handler)
    server.daemon_threads = True
    server.studio = Studio(directory)
    return server


def open_studio(address):
    edge = Path(os.environ.get('ProgramFiles(x86)', 'C:/Program Files (x86)'))/'Microsoft/Edge/Application/msedge.exe'
    if os.name == 'nt' and edge.is_file():
        subprocess.Popen([str(edge), '--app='+address, '--new-window', '--window-size=1440,980'],
                         creationflags=subprocess.CREATE_NO_WINDOW)
    else:
        webbrowser.open(address)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--port', type=int, default=48730)
    parser.add_argument('--data-dir', type=Path, default=HERE/'recordings')
    parser.add_argument('--open', action='store_true')
    options = parser.parse_args()
    address = f'http://127.0.0.1:{options.port}'
    try:
        with urlopen(address+'/api/health', timeout=1) as response:
            running = json.load(response)
        if running.get('app') == APP_ID and running.get('storagePath') == str(options.data_dir.resolve()):
            if options.open:
                open_studio(address)
            return
    except (OSError, ValueError):
        pass
    server = make_server(options.data_dir, options.port)
    address = f'http://127.0.0.1:{server.server_port}'
    if options.open:
        threading.Timer(.5, lambda: open_studio(address)).start()
    if __import__('sys').stdout:
        print(address, flush=True)
    try:
        server.serve_forever(poll_interval=.25)
    except KeyboardInterrupt:
        pass
    finally:
        server.server_close()


if __name__ == '__main__':
    main()
