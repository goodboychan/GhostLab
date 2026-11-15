"""Exercise recording persistence, export and the loopback HTTP boundary."""
import io
import json
from pathlib import Path
import struct
import tempfile
import threading
import unittest
from urllib.error import HTTPError
from urllib.parse import quote
from urllib.request import Request, urlopen
import uuid
import wave
import zipfile

from server import Studio, make_server


def wav(seconds=1):
    buffer=io.BytesIO()
    with wave.open(buffer,'wb') as audio:
        audio.setnchannels(1); audio.setsampwidth(2); audio.setframerate(16000)
        audio.writeframes(struct.pack('<h',1234)*int(16000*seconds))
    return buffer.getvalue()


def metadata(scene='intro'):
    return {'sceneId':scene,'id':uuid.uuid4().hex,'text':'Read this exact script.','quality':{'peak':.3,'rms':.1,'clippedSamples':0}}


class StorageChecks(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory(prefix='ghostlab-voice-')
        self.path=Path(self.temp.name)
        self.studio=Studio(self.path)

    def tearDown(self):
        self.temp.cleanup()

    def test_retakes_preserve_audio_and_exact_script_after_restart(self):
        first=self.studio.save_take(metadata(),wav())
        self.studio.save_script({'sceneId':'intro','text':'A new script for a later recording.'})
        second=self.studio.save_take(metadata(),wav(.5))
        self.studio.select({'sceneId':'intro','takeId':first['id']})
        reopened=Studio(self.path)
        self.assertEqual(len(reopened.takes()),2)
        self.assertEqual(reopened.project['selected']['intro'],first['id'])
        self.assertEqual(first['text'],'Read this exact script.')
        self.assertEqual(reopened.state()['scenes'][0]['text'],'A new script for a later recording.')
        self.assertEqual((reopened.audio_dir/first['filename']).read_bytes(),wav())
        self.assertEqual((reopened.audio_dir/second['filename']).read_bytes(),wav(.5))

    def test_retry_is_idempotent_but_different_audio_is_rejected(self):
        data=metadata(); first=self.studio.save_take(data,wav())
        self.assertEqual(first,self.studio.save_take(data,wav()))
        self.assertEqual(len(self.studio.takes()),1)
        with self.assertRaises(ValueError): self.studio.save_take(data,wav(.5))
        self.assertEqual((self.studio.audio_dir/first['filename']).read_bytes(),wav())

    def test_export_contains_only_selected_takes_and_manifest(self):
        first=self.studio.save_take(metadata(),wav())
        self.studio.save_take(metadata(),wav(.5))
        second=self.studio.save_take(metadata('inspiration'),wav(.25))
        for take in (first,second): self.studio.select({'sceneId':take['sceneId'],'takeId':take['id']})
        with zipfile.ZipFile(io.BytesIO(self.studio.export())) as archive:
            self.assertEqual(archive.read('01_intro.wav'),wav())
            self.assertEqual(archive.read('02_inspiration.wav'),wav(.25))
            manifest=json.loads(archive.read('manifest.json'))
            self.assertEqual(len(manifest['takes']),2)
            self.assertEqual(len(manifest['missingScenes']),7)
            self.assertEqual(archive.read('scripts/01_intro.txt').decode(),'Read this exact script.\n')
            self.assertFalse(any('recordings/' in name for name in archive.namelist()))

    def test_truncated_audio_and_invalid_scene_are_not_saved(self):
        for data,content in [(metadata(),wav()[:-100]),(metadata('../../escape'),wav()),(metadata(),b'bad wave')]:
            with self.assertRaises(ValueError):self.studio.save_take(data,content)
        self.assertEqual(self.studio.takes(),[])

    def test_take_cannot_be_selected_for_another_scene(self):
        take=self.studio.save_take(metadata(),wav())
        with self.assertRaises(ValueError):self.studio.select({'sceneId':'closing','takeId':take['id']})
        self.assertEqual(self.studio.project['selected'],{})


class HTTPChecks(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory(prefix='ghostlab-voice-http-')
        self.server=make_server(Path(self.temp.name),0)
        self.thread=threading.Thread(target=self.server.serve_forever,daemon=True);self.thread.start()
        self.url=f'http://127.0.0.1:{self.server.server_port}'

    def tearDown(self):
        self.server.shutdown();self.server.server_close();self.thread.join(timeout=2);self.temp.cleanup()

    def request(self,path,data=None,headers=None):
        request=Request(self.url+path,data=data,headers=headers or {})
        try:
            with urlopen(request,timeout=5) as response:return response.status,response.read()
        except HTTPError as error:
            with error:return error.code,error.read()

    def auth(self):
        return {'Origin':self.url,'X-Voice-Studio-Token':self.server.studio.token}

    def test_real_http_upload_and_playback(self):
        data=metadata()
        headers={**self.auth(),'Content-Type':'audio/wav','X-Take-Metadata':quote(json.dumps(data))}
        status,body=self.request('/api/takes',wav(),headers)
        self.assertEqual(status,201)
        take=json.loads(body)['take']
        status,body=self.request('/api/audio/'+take['id']+'.wav')
        self.assertEqual((status,body),(200,wav()))

    def test_cross_origin_host_and_missing_token_are_rejected(self):
        self.assertEqual(self.request('/api/script',b'{}',{'Origin':self.url})[0],403)
        self.assertEqual(self.request('/api/script',b'{}',{**self.auth(),'Origin':'https://example.com'})[0],403)
        self.assertEqual(self.request('/api/session',headers={'Host':'example.com'})[0],403)
        self.assertEqual(self.request('/api/session',headers={'Sec-Fetch-Site':'cross-site'})[0],403)

    def test_only_listed_files_are_served(self):
        self.assertEqual(self.request('/../server.py')[0],404)
        self.assertEqual(self.request('/server.py')[0],404)
        self.assertEqual(self.request('/recordings/project.json')[0],404)
        status,body=self.request('/')
        self.assertEqual(status,200);self.assertIn(b'GhostLab Voice Studio',body)

    def test_external_link_opens_only_the_landing_page(self):
        headers={'Sec-Fetch-Site':'cross-site','Sec-Fetch-Mode':'navigate','Sec-Fetch-Dest':'document','Sec-Fetch-User':'?1'}
        self.assertEqual(self.request('/',headers=headers)[0],200)
        self.assertEqual(self.request('/api/session',headers=headers)[0],403)
        self.assertEqual(self.request('/',headers={**headers,'Sec-Fetch-Dest':'iframe'})[0],403)
        self.assertEqual(self.request('/',headers={**headers,'Sec-Fetch-Mode':'cors'})[0],403)
        self.assertEqual(self.request('/api/script',b'{}',{**headers,**self.auth()})[0],403)

    def test_shot_guide_assets_and_external_navigation(self):
        headers={'Sec-Fetch-Site':'cross-site','Sec-Fetch-Mode':'navigate','Sec-Fetch-Dest':'document'}
        status,body=self.request('/guide',headers=headers)
        self.assertEqual(status,200);self.assertIn(b'guide-clock.js',body)
        for asset in ('guide.css','guide-data.js','guide-clock.js','guide.js'):
            self.assertEqual(self.request('/'+asset)[0],200)
            self.assertEqual(self.request('/'+asset,headers=headers)[0],403)
        self.assertEqual(self.request('/guide',headers={**headers,'Sec-Fetch-Dest':'iframe'})[0],403)


if __name__=='__main__':unittest.main()
