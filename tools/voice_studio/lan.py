"""Optional private-LAN HTTPS access to the existing loopback voice studio."""
from __future__ import annotations

import argparse
from collections import deque
from datetime import datetime, timedelta, timezone
import hashlib
import hmac
from http.client import HTTPConnection, HTTPException
from http.cookies import SimpleCookie
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import ipaddress
import json
import os
from pathlib import Path
import re
import secrets
import ssl
import sys
import threading
import time
from urllib.parse import parse_qs, urlsplit

from server import APP_ID, ASSETS, MAX_WAV, atomic_json

HERE = Path(__file__).resolve().parent
COOKIE = '__Host-GhostLabVoice'


def prepare(runtime: Path, address: str):
    """Issue a local CA and an IP-specific leaf; never persist the CA private key."""
    from cryptography import x509
    from cryptography.hazmat.primitives import hashes, serialization
    from cryptography.hazmat.primitives.asymmetric import rsa
    from cryptography.x509.oid import ExtendedKeyUsageOID, NameOID

    ip = ipaddress.IPv4Address(address)
    if not (ip in ipaddress.ip_network('10.0.0.0/8') or
            ip in ipaddress.ip_network('172.16.0.0/12') or
            ip in ipaddress.ip_network('192.168.0.0/16') or ip.is_loopback):
        raise ValueError('Choose an IPv4 address on your private LAN.')
    runtime.mkdir(parents=True, exist_ok=True)
    config_file = runtime/'lan-config.json'
    if config_file.exists():
        config = json.loads(config_file.read_text(encoding='utf-8'))
        if config['address'] != address:
            raise ValueError('The LAN address changed. Keep the old certificate files and use a new --runtime directory, then install the new certificate on the phone.')
        if datetime.fromisoformat(config['expiresUtc']) < datetime.now(timezone.utc)+timedelta(days=1):
            raise ValueError('The local certificate is expiring. Use a new --runtime directory and install its new CA certificate.')
        return config
    now = datetime.now(timezone.utc)
    expires = now+timedelta(days=90)
    root_key = rsa.generate_private_key(public_exponent=65537, key_size=2048)
    leaf_key = rsa.generate_private_key(public_exponent=65537, key_size=2048)
    name = 'GhostLab Voice Studio Local CA '+secrets.token_hex(3).upper()
    issuer = x509.Name([x509.NameAttribute(NameOID.COMMON_NAME, name)])
    ca = (x509.CertificateBuilder().subject_name(issuer).issuer_name(issuer)
          .public_key(root_key.public_key()).serial_number(x509.random_serial_number())
          .not_valid_before(now-timedelta(minutes=5)).not_valid_after(expires)
          .add_extension(x509.BasicConstraints(ca=True, path_length=0), critical=True)
          .add_extension(x509.KeyUsage(False, False, False, False, False, True, True, False, False), critical=True)
          .add_extension(x509.SubjectKeyIdentifier.from_public_key(root_key.public_key()), critical=False)
          .sign(root_key, hashes.SHA256()))
    leaf = (x509.CertificateBuilder()
            .subject_name(x509.Name([x509.NameAttribute(NameOID.COMMON_NAME, 'GhostLab Voice Studio')]))
            .issuer_name(issuer).public_key(leaf_key.public_key()).serial_number(x509.random_serial_number())
            .not_valid_before(now-timedelta(minutes=5)).not_valid_after(expires)
            .add_extension(x509.BasicConstraints(ca=False, path_length=None), critical=True)
            .add_extension(x509.SubjectAlternativeName([x509.IPAddress(ip)]), critical=False)
            .add_extension(x509.ExtendedKeyUsage([ExtendedKeyUsageOID.SERVER_AUTH]), critical=False)
            .add_extension(x509.KeyUsage(True, False, True, False, False, False, False, False, False), critical=True)
            .add_extension(x509.AuthorityKeyIdentifier.from_issuer_public_key(root_key.public_key()), critical=False)
            .sign(root_key, hashes.SHA256()))
    (runtime/'GhostLab-Voice-CA.crt').write_bytes(ca.public_bytes(serialization.Encoding.DER))
    (runtime/'ca.pem').write_bytes(ca.public_bytes(serialization.Encoding.PEM))
    (runtime/'server.pem').write_bytes(leaf.public_bytes(serialization.Encoding.PEM)+ca.public_bytes(serialization.Encoding.PEM))
    key_file = runtime/'server-key.pem'
    key_file.write_bytes(leaf_key.private_bytes(serialization.Encoding.PEM, serialization.PrivateFormat.PKCS8, serialization.NoEncryption()))
    key_file.chmod(0o600)
    config = {'address': address, 'caName': name, 'expiresUtc': expires.isoformat(),
              'fingerprint': ca.fingerprint(hashes.SHA256()).hex().upper(),
              'pairingCode': f'{secrets.randbelow(100_000_000):08d}'}
    atomic_json(config_file, config)
    config_file.chmod(0o600)
    return config


class Access:
    def __init__(self, code):
        self.code = code
        self.secret = secrets.token_bytes(32)
        self.attempts = deque()
        self.lock = threading.Lock()

    def login(self, address, code):
        with self.lock:
            now = time.time()
            while self.attempts and self.attempts[0][0] < now-60:
                self.attempts.popleft()
            if len(self.attempts) >= 30 or sum(ip == address for _, ip in self.attempts) >= 5:
                return 429, None
            self.attempts.append((now, address))
            if not hmac.compare_digest(code.encode('utf-8'), self.code.encode('utf-8')):
                return 403, None
            payload = str(int(now)+8*3600)+'.'+secrets.token_hex(16)
            signature = hmac.new(self.secret, payload.encode(), hashlib.sha256).hexdigest()
            return 200, payload+'.'+signature

    def valid(self, value):
        try:
            expires, nonce, signature = value.split('.')
            payload = expires+'.'+nonce
            return (time.time() < int(expires) <= time.time()+8*3600+1 and
                    hmac.compare_digest(signature, hmac.new(self.secret, payload.encode(), hashlib.sha256).hexdigest()))
        except (ValueError, TypeError):
            return False


def page(title, body):
    return (f'<!doctype html><html lang="en"><meta charset="utf-8">'
            f'<meta name="viewport" content="width=device-width,initial-scale=1">'
            f'<title>{title}</title><style>body{{font:17px/1.6 system-ui;margin:0;background:#f3f4ec;color:#183b35}}'
            f'main{{max-width:620px;margin:40px auto;padding:24px}}h1{{line-height:1.2}}'
            f'a{{color:#235f45}}input,button{{font:inherit;padding:14px;border:1px solid #abc0ac;border-radius:8px;max-width:100%;box-sizing:border-box}}'
            f'input{{display:block;width:100%;margin:15px 0}}button{{background:#173f36;color:white}}'
            f'code{{overflow-wrap:anywhere;font-size:13px}}li{{margin:12px 0}}</style>'
            f'<main><p>GHOSTLAB · VOICE STUDIO</p><h1>{title}</h1>{body}</main></html>').encode()


def login_page(error='', destination='/'):
    destination = '/guide' if destination == '/guide' else '/'
    return page('Record on your phone', '<p>Enter the eight-digit pairing code shown on your recording PC.</p>'
                +('<p role="alert">'+error+'</p>' if error else '')
                +'<form action="/pair" method="post"><input type="hidden" name="next" value="'+destination+'"><label for="code">Pairing code</label>'
                '<input id="code" name="code" inputmode="numeric" pattern="[0-9]{8}" minlength="8" maxlength="8" required autocomplete="one-time-code">'
                '<button>Open Voice Studio</button></form><p>Your takes are saved on the PC over your local network.</p>')


class BaseHandler(BaseHTTPRequestHandler):
    def setup(self):
        self.request.settimeout(15)
        if isinstance(self.request, ssl.SSLSocket):
            self.request.do_handshake()  # Runs in this request's worker, not the accept loop.
        super().setup()

    def log_message(self, *args):
        pass

    def send(self, code, content=b'', mime='application/json; charset=utf-8', extra=None):
        if isinstance(content, dict):
            content = json.dumps(content).encode()
        self.send_response(code)
        self.send_header('Content-Type', mime)
        self.send_header('Content-Length', str(len(content)))
        self.send_header('Cache-Control', 'no-store')
        self.send_header('X-Content-Type-Options', 'nosniff')
        # Native form POSTs use Origin: null under no-referrer, even for this
        # same-origin pairing page. Keep the origin while hiding cross-site referrers.
        self.send_header('Referrer-Policy', 'same-origin')
        self.send_header('Permissions-Policy', 'microphone=(self), camera=(), screen-wake-lock=(self)')
        self.send_header('Content-Security-Policy', "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; media-src 'self' blob:; img-src 'self' data:; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'")
        for name, value in (extra or {}).items():
            self.send_header(name, value)
        self.end_headers()
        try:
            self.wfile.write(content)
        except (OSError, ssl.SSLError):
            pass

    def host_allowed(self):
        if self.headers.get('Host') != self.server.authority:
            return False
        if self.headers.get('Sec-Fetch-Site') != 'cross-site':
            return True
        # A user may open the studio from a chat or another website. Permit only
        # the top-level landing page; cross-site API reads and writes stay blocked.
        return (self.command == 'GET' and urlsplit(self.path).path in {'/', '/guide'} and
                self.headers.get('Sec-Fetch-Mode') == 'navigate' and
                self.headers.get('Sec-Fetch-Dest') == 'document')


class GatewayHandler(BaseHandler):
    def authenticated(self):
        try:
            cookie = SimpleCookie(self.headers.get('Cookie', ''))
            return COOKIE in cookie and self.server.access.valid(cookie[COOKIE].value)
        except Exception:
            return False

    def forward(self, method):
        if not self.host_allowed() or (method == 'POST' and self.headers.get('Origin') != 'https://'+self.server.authority):
            self.send(403, {'error': 'Open Voice Studio using its HTTPS address.'})
            return
        path = urlsplit(self.path).path
        if method == 'GET' and path in {'/', '/guide'} and not self.authenticated():
            self.send(200, login_page(destination=path), 'text/html; charset=utf-8')
            return
        if method == 'POST' and path == '/pair':
            try:
                body = self.read_body(1024)
                form = parse_qs(body.decode())
                code = form.get('code', [''])[0]
                destination = '/guide' if form.get('next', ['/'])[0] == '/guide' else '/'
                status, token = self.server.access.login(self.client_address[0], code)
                if token:
                    self.send(303, b'', extra={'Location': destination, 'Set-Cookie': f'{COOKIE}={token}; Path=/; Secure; HttpOnly; SameSite=Strict; Max-Age=28800'})
                else:
                    self.send(status, login_page('Wait one minute before trying again.' if status == 429 else 'That pairing code did not match.', destination), 'text/html; charset=utf-8')
            except (ValueError, OSError):
                self.send(400, {'error': 'Invalid pairing request.'})
            return
        if not self.authenticated():
            self.send(401, {'error': 'Pair this phone again. Keep this page open until any finished WAV has been downloaded.'})
            return
        if method == 'GET':
            permitted = path in ASSETS or path in {'/api/session', '/api/export'} or re.fullmatch(r'/api/audio/[a-f0-9]{32}\.wav', path)
        else:
            permitted = path in {'/api/takes', '/api/script', '/api/select'}
        if not permitted:
            self.send(404, {'error': 'Not available from the phone.'})
            return
        upstream = HTTPConnection('127.0.0.1', self.server.backend_port, timeout=25)
        try:
            body = self.read_body(MAX_WAV if path == '/api/takes' else 16000) if method == 'POST' else None
            headers = {'Host': f'127.0.0.1:{self.server.backend_port}', 'Origin': f'http://127.0.0.1:{self.server.backend_port}'}
            for name in ('Content-Type', 'X-Voice-Studio-Token', 'X-Take-Metadata'):
                if self.headers.get(name):
                    headers[name] = self.headers[name]
            upstream.request(method, path, body, headers)
            response = upstream.getresponse()
            content = response.read()
            if path == '/api/session' and response.status == 200:
                state = json.loads(content)
                state['phoneClient'] = True
                state['storagePath'] = 'recording PC / recordings'
                content = json.dumps(state).encode()
            extra = {}
            if response.getheader('Content-Disposition'):
                extra['Content-Disposition'] = response.getheader('Content-Disposition')
            self.send(response.status, content, response.getheader('Content-Type', 'application/octet-stream'), extra)
        except (OSError, ValueError, HTTPException):
            self.send(502, {'error': 'Cannot reach the recording PC. Keep this page open, then retry saving when Voice Studio is running.'})
        finally:
            upstream.close()

    def read_body(self, maximum):
        if self.headers.get('Transfer-Encoding'):
            raise ValueError('Transfer encoding is not supported.')
        length = int(self.headers.get('Content-Length', '-1'))
        if not 0 <= length <= maximum:
            raise ValueError('Invalid request size.')
        content = self.rfile.read(length)
        if len(content) != length:
            raise ValueError('Incomplete upload.')
        return content

    def do_GET(self):
        self.forward('GET')

    def do_POST(self):
        self.forward('POST')


class DownloadHandler(BaseHandler):
    """Only public setup material is available over unencrypted HTTP."""
    def do_GET(self):
        if not self.host_allowed():
            self.send(403, {'error': 'Use the local setup address.'})
            return
        path = urlsplit(self.path).path
        if path == '/GhostLab-Voice-CA.crt':
            self.send(200, (self.server.runtime/'GhostLab-Voice-CA.crt').read_bytes(), 'application/x-x509-ca-cert',
                      {'Content-Disposition': 'attachment; filename="GhostLab-Voice-CA.crt"'})
        elif path == '/':
            config = self.server.config
            body = ('<ol><li><a href="/GhostLab-Voice-CA.crt">Download the local CA certificate</a>.</li>'
                    '<li>In Android Settings, search for <strong>Install a certificate</strong>. Choose <strong>CA certificate</strong> and select the downloaded file. On Samsung this is usually under Security and privacy → More security settings → Install from device storage.</li>'
                    '<li>Reopen Chrome and <a href="'+self.server.studio_url+'">open Voice Studio</a>. Enter the pairing code shown on your PC.</li>'
                    '<li>Choose <strong>Enable microphone</strong>, allow the microphone, and record a short take.</li></ol>'
                    '<p>This certificate lets your phone trust the recording PC’s local HTTPS connection. Install it only if the name and fingerprint match your PC setup page. You can remove it from Android user credentials after recording.</p>'
                    '<p><strong>'+config['caName']+'</strong><br>SHA-256:<br><code>'+config['fingerprint']+'</code></p>'
                    '<p>The recorder uses HTTPS; this HTTP page only serves setup instructions and the public certificate. Keep Chrome in the foreground while recording.</p>')
            self.send(200, page('Phone setup', body), 'text/html; charset=utf-8')
        else:
            self.send(404, {'error': 'Only the public setup page and certificate are available here.'})


class TLSServer(ThreadingHTTPServer):
    daemon_threads = True

    def handle_error(self, request, client_address):
        if isinstance(sys.exc_info()[1], OSError):
            return  # An untrusted certificate, timeout or closed socket is expected during setup.
        super().handle_error(request, client_address)

    def get_request(self):
        connection, address = super().get_request()
        return self.context.wrap_socket(connection, server_side=True, do_handshake_on_connect=False), address


def make_gateway(runtime, config, port=48731, backend_port=48730):
    server = TLSServer((config['address'], port), GatewayHandler)
    server.context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    server.context.minimum_version = ssl.TLSVersion.TLSv1_2
    server.context.load_cert_chain(runtime/'server.pem', runtime/'server-key.pem')
    server.authority = f"{config['address']}:{server.server_port}"
    server.backend_port = backend_port
    server.access = Access(config['pairingCode'])
    return server


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--address', required=True)
    parser.add_argument('--port', type=int, default=48731)
    parser.add_argument('--setup-port', type=int, default=48732)
    parser.add_argument('--backend-port', type=int, default=48730)
    parser.add_argument('--runtime', type=Path, default=HERE/'.runtime/lan')
    parser.add_argument('--prepare-only', action='store_true')
    options = parser.parse_args()
    config = prepare(options.runtime, options.address)
    studio_url = f'https://{options.address}:{options.port}'
    setup_url = f'http://{options.address}:{options.setup_port}'
    local_body = (f'<p>On your phone, open <a href="{setup_url}">{setup_url}</a> and install the local certificate.</p>'
                  f'<p>Then open <a href="{studio_url}">{studio_url}</a></p>'
                  f'<h2>Pairing code: {config["pairingCode"]}</h2><p>Keep this code on your own devices.</p>'
                  f'<p>Certificate: {config["caName"]}<br>SHA-256:<br><code>{config["fingerprint"]}</code></p>'
                  '<p>Keep the PC awake and Chrome in the foreground while recording. Takes appear in the same PC recordings folder.</p>')
    (options.runtime/'phone-access.html').write_bytes(page('Connect your phone', local_body))
    if options.prepare_only:
        return
    gateway = make_gateway(options.runtime, config, options.port, options.backend_port)
    download = ThreadingHTTPServer((options.address, options.setup_port), DownloadHandler)
    download.daemon_threads = True
    download.authority = f'{options.address}:{download.server_port}'
    download.runtime, download.config, download.studio_url = options.runtime, config, studio_url
    atomic_json(options.runtime/'status.json', {'pid': os.getpid(), 'script': str(Path(__file__).resolve()),
                'url': studio_url, 'setupUrl': setup_url, 'startedUtc': datetime.now(timezone.utc).isoformat()})
    threading.Thread(target=download.serve_forever, daemon=True).start()
    try:
        gateway.serve_forever(poll_interval=.25)
    except KeyboardInterrupt:
        pass
    finally:
        gateway.server_close()
        download.shutdown()
        download.server_close()


if __name__ == '__main__':
    main()
