"""Verify TLS, pairing, shared storage and the public setup boundary."""
from http.client import HTTPSConnection, HTTPConnection
import json
from pathlib import Path
import socket
import ssl
import tempfile
import threading
import unittest
from urllib.parse import quote, urlencode

from lan import Access, COOKIE, DownloadHandler, ThreadingHTTPServer, make_gateway, prepare
from server import make_server
from test_server import wav, metadata


class LANChecks(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix='ghostlab-voice-lan-')
        self.root = Path(self.temp.name)
        self.config = prepare(self.root/'runtime', '127.0.0.1')
        self.backend = make_server(self.root/'recordings', 0)
        self.gateway = make_gateway(self.root/'runtime', self.config, 0, self.backend.server_port)
        self.threads = []
        for server in (self.backend, self.gateway):
            thread = threading.Thread(target=server.serve_forever, daemon=True)
            thread.start(); self.threads.append(thread)
        self.context = ssl.create_default_context(cafile=self.root/'runtime/ca.pem')
        self.origin = 'https://'+self.gateway.authority
        self.cookie = None

    def tearDown(self):
        for server in (self.gateway, self.backend):
            server.shutdown(); server.server_close()
        for thread in self.threads: thread.join(timeout=2)
        self.temp.cleanup()

    def request(self, path, method='GET', body=None, headers=None):
        connection = HTTPSConnection('127.0.0.1', self.gateway.server_port, context=self.context, timeout=3)
        actual = {'Origin': self.origin}
        if self.cookie: actual['Cookie'] = self.cookie
        actual.update(headers or {})
        try:
            connection.request(method, path, body, actual)
            response = connection.getresponse()
            return response.status, response.read(), dict(response.getheaders())
        finally: connection.close()

    def pair(self):
        status, _, headers = self.request('/pair', 'POST', urlencode({'code': self.config['pairingCode']}))
        self.assertEqual(status, 303)
        self.assertIn('Secure; HttpOnly; SameSite=Strict', headers['Set-Cookie'])
        self.cookie = headers['Set-Cookie'].split(';')[0]

    def test_authentication_and_origin_are_required(self):
        self.assertIn(b'pairing code', self.request('/')[1])
        self.assertEqual(self.request('/api/session')[0], 401)
        self.assertEqual(self.request('/pair', 'POST', b'code=wrong')[0], 403)
        self.pair()
        self.assertEqual(self.request('/api/session', headers={'Host': 'evil.example'})[0], 403)
        self.assertEqual(self.request('/api/session', headers={'Sec-Fetch-Site': 'cross-site'})[0], 403)
        self.assertEqual(self.request('/api/script', 'POST', b'{}', {'Origin': 'https://evil.example'})[0], 403)
        self.assertEqual(self.request('/pair', 'POST', urlencode({'code': self.config['pairingCode']}), {'Origin': 'null'})[0], 403)
        self.assertEqual(self.request('/api/script', 'POST', b'{}')[0], 403)  # backend CSRF token

    def test_guide_pairing_returns_to_guide_and_keeps_assets_private(self):
        headers={'Sec-Fetch-Site':'cross-site','Sec-Fetch-Mode':'navigate','Sec-Fetch-Dest':'document'}
        status,body,_=self.request('/guide',headers=headers)
        self.assertEqual(status,200);self.assertIn(b'value="/guide"',body)
        self.assertEqual(self.request('/guide.js')[0],401)
        status,_,reply=self.request('/pair','POST',urlencode({'code':self.config['pairingCode'],'next':'/guide'}))
        self.assertEqual(status,303);self.assertEqual(reply['Location'],'/guide')
        self.cookie=reply['Set-Cookie'].split(';')[0]
        self.assertIn(b'guide-clock.js',self.request('/guide')[1])
        for asset in ('guide.css','guide-data.js','guide-clock.js','guide.js'):
            self.assertEqual(self.request('/'+asset)[0],200)
        status,_,reply=self.request('/pair','POST',urlencode({'code':self.config['pairingCode'],'next':'https://example.com'}))
        self.assertEqual(status,303);self.assertEqual(reply['Location'],'/')

    def test_phone_wav_uses_existing_pc_storage_and_export(self):
        self.pair()
        status, body, _ = self.request('/api/session')
        state = json.loads(body)
        self.assertEqual(status, 200)
        self.assertTrue(state['phoneClient'])
        data = metadata()
        headers = {'Content-Type': 'audio/wav', 'X-Take-Metadata': quote(json.dumps(data)), 'X-Voice-Studio-Token': state['token']}
        status, body, _ = self.request('/api/takes', 'POST', wav(), headers)
        self.assertEqual(status, 201)
        take = json.loads(body)['take']
        self.assertEqual(self.backend.studio.takes()[0]['id'], take['id'])
        self.assertEqual((self.root/'recordings/takes'/take['filename']).read_bytes(), wav())
        self.assertEqual(self.request('/api/audio/'+take['id']+'.wav')[1], wav())
        headers = {'X-Voice-Studio-Token': state['token']}
        self.assertEqual(self.request('/api/select', 'POST', json.dumps({'sceneId': 'intro', 'takeId': take['id']}), headers)[0], 200)
        self.assertEqual(self.request('/api/export')[0], 200)

    def test_external_link_opens_landing_page_but_not_api_or_post(self):
        headers = {'Sec-Fetch-Site':'cross-site','Sec-Fetch-Mode':'navigate','Sec-Fetch-Dest':'document','Sec-Fetch-User':'?1'}
        self.assertEqual(self.request('/', headers=headers)[0], 200)
        self.assertIn(b'pairing code', self.request('/', headers=headers)[1])
        self.assertEqual(self.request('/', headers={**headers,'Sec-Fetch-Dest':'iframe'})[0], 403)
        self.assertEqual(self.request('/', headers={**headers,'Sec-Fetch-Mode':'cors'})[0], 403)
        self.assertEqual(self.request('/pair', 'POST', urlencode({'code':self.config['pairingCode']}), headers)[0], 403)
        self.pair()
        self.assertEqual(self.request('/', headers=headers)[0], 200)
        self.assertEqual(self.request('/api/session', headers=headers)[0], 403)

    def test_pc_actions_and_private_files_are_not_forwarded(self):
        self.pair()
        for path in ('/api/shutdown', '/api/folder'):
            self.assertEqual(self.request(path, 'POST', b'{}')[0], 404)
        for path in ('/lan.py', '/.runtime/lan/server-key.pem', '/.runtime/lan/lan-config.json', '/recordings/project.json', '/api/health'):
            self.assertEqual(self.request(path)[0], 404)

    def test_untrusted_ca_rejected_and_silent_tls_client_does_not_block(self):
        connection = HTTPSConnection('127.0.0.1', self.gateway.server_port, timeout=3)
        try:
            with self.assertRaises(ssl.SSLCertVerificationError): connection.request('GET', '/')
        finally: connection.close()
        with socket.create_connection(('127.0.0.1', self.gateway.server_port), timeout=2):
            self.assertEqual(self.request('/')[0], 200)
        self.assertFalse((self.root/'runtime/ca-key.pem').exists())
        self.assertEqual(prepare(self.root/'runtime', '127.0.0.1'), self.config)

    def test_public_http_only_serves_certificate_and_instructions(self):
        download = ThreadingHTTPServer(('127.0.0.1', 0), DownloadHandler)
        download.authority = f'127.0.0.1:{download.server_port}'
        download.runtime, download.config, download.studio_url = self.root/'runtime', self.config, self.origin
        thread = threading.Thread(target=download.serve_forever, daemon=True); thread.start()
        try:
            for path, expected in (('/', 200), ('/GhostLab-Voice-CA.crt', 200), ('/api/session', 404), ('/app.js', 404), ('/server-key.pem', 404)):
                connection = HTTPConnection('127.0.0.1', download.server_port, timeout=3)
                connection.request('GET', path); response = connection.getresponse(); body = response.read()
                self.assertEqual(response.status, expected)
                self.assertNotIn(self.config['pairingCode'].encode(), body)
                connection.close()
        finally:
            download.shutdown(); download.server_close(); thread.join(timeout=2)


class AccessChecks(unittest.TestCase):
    def test_rate_limits_and_tampered_cookie(self):
        access = Access('12345678')
        for _ in range(5): self.assertEqual(access.login('phone', 'wrong')[0], 403)
        self.assertEqual(access.login('phone', '12345678')[0], 429)
        status, token = access.login('another phone', '12345678')
        self.assertEqual(status, 200)
        self.assertTrue(access.valid(token))
        self.assertFalse(access.valid(token[:-4]+'0000'))
        self.assertFalse(access.valid('bad cookie'))


if __name__ == '__main__': unittest.main()
