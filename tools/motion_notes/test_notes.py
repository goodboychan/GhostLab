import concurrent.futures
import http.client
import json
from pathlib import Path
import tempfile
import threading
import unittest
from unittest.mock import patch
from http.server import ThreadingHTTPServer
from gateway import Unavailable,checked_lines,response_for,wordings
from judge_service import Budget,JudgeHandler,ReferenceRun

ROOT=Path(__file__).resolve().parents[2]
ASSETS=ROOT/'Assets/GhostLab/Resources/SO101'

class NotesTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.ref=ReferenceRun(json.loads((ASSETS/'run.json').read_text(encoding='utf-8-sig')))
        cls.bundle=json.loads((ASSETS/'example-motion-notes.json').read_text(encoding='utf-8-sig'))
        cls.query={'version':1,'runId':cls.ref.id,'start':3.0,'end':17.0}
    def test_public_protocol_reconstructs_the_same_anchors_without_client_facts(self):
        self.assertEqual(self.ref.request(self.query)['facts'],self.bundle['facts'])
        for bad in (dict(self.query,prompt='hi'),dict(self.query,runId='private-clip'),dict(self.query,start=float('nan')),
                    dict(self.query,end=61),dict(self.query,start=True)):
            with self.assertRaises(ValueError):self.ref.request(bad)
    def test_a_correct_timestamp_cannot_excuse_the_wrong_joint(self):
        f=self.bundle['facts'];supported=[{'eventId':x['id'],'sentence':wordings(x)[0]} for x in (f[1],f[0])]
        self.assertEqual(checked_lines(supported,f),supported)
        wrist=next(x for x in f if x['joint']=='wrist')
        for text in ('Wrist roll reversed direction at -74.4 degrees.','Wrist bend reversed direction at 999 degrees.',
                     'Wrist bend avoided an object.','Wrist bend reversed at 4 seconds.','Wrist bend turned low at -74.4 degrees.'):
            with self.assertRaises(Unavailable):checked_lines([{'eventId':wrist['id'],'sentence':text}],f)
    def test_predicate_and_exact_anchor_value_are_bound_to_the_same_event(self):
        for kind in ('turn_low','peak','trough','rise','fall','hold','sample'):
            fact=dict(self.bundle['facts'][0],kind=kind)
            row={'eventId':fact['id'],'sentence':wordings(fact)[0]}
            self.assertEqual(checked_lines([row],[fact]),[row])
            for wrong in (row['sentence'].replace('-74.4','19'),wordings(dict(fact,kind='rise' if kind=='turn_low' else 'turn_low'))[0]):
                with self.assertRaises(Unavailable):checked_lines([dict(row,sentence=wrong)],[fact])
    def test_simultaneous_identical_requests_spend_once_and_survive_restart(self):
        with tempfile.TemporaryDirectory() as tmp:
            db=Path(tmp)/'db';calls=[];actual=self.ref.request(self.query)
            def generation(q):calls.append(1);return self.bundle['reply']
            with concurrent.futures.ThreadPoolExecutor(3) as pool:
                results=list(pool.map(lambda _:response_for(actual,db,generation),range(3)))
            self.assertEqual(len(calls),1);self.assertEqual(sum(bool(hit) for _,hit in results),2)
            self.assertTrue(response_for(actual,db,generation)[1])
    def test_public_http_caches_rejects_arbitrary_input_and_caps_real_attempts(self):
        with tempfile.TemporaryDirectory() as tmp:
            db=Path(tmp)/'usage';server=ThreadingHTTPServer(('127.0.0.1',0),JudgeHandler)
            server.reference=self.ref;server.cache=Path(tmp)/'cache';server.budget=Budget(db,1,1);server.slots=threading.BoundedSemaphore(3)
            thread=threading.Thread(target=server.serve_forever,daemon=True);thread.start()
            def send(data):
                client=http.client.HTTPConnection('127.0.0.1',server.server_port,timeout=5)
                client.request('POST','/v1/judge-notes',body=json.dumps(data),headers={'Content-Type':'application/json'})
                res=client.getresponse();body=json.loads(res.read());client.close();return res.status,body
            try:
                def fake(_req,admit):admit();return self.bundle['reply']
                with patch('judge_service.infer',fake):
                    self.assertEqual(send(dict(self.query,extra='text'))[0],400)
                    status,reply=send(self.query);self.assertEqual(status,200);self.assertEqual(reply['facts'],self.bundle['facts'])
                    self.assertEqual(send(self.query)[0],200);self.assertEqual(send(dict(self.query,end=16.0))[0],429)
                with self.assertRaises(Unavailable):Budget(db,1,1).reserve()
            finally:server.shutdown();server.server_close();thread.join()
if __name__=='__main__':unittest.main()
