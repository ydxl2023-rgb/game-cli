"""No Unity calls. Test the exact Python dispatch and reconciliation gates using isolated in-memory faults."""
import json, unittest
from types import SimpleNamespace as NS
from unittest.mock import patch
from preflight_chain import Timed
from continuous import Continuous
from recovery import reconcile_attempt
from checkpoint import LAST, paid, read, roundtrip


class Contract(unittest.TestCase):
    def setUp(self):
        self.session=s=object.__new__(Continuous)
        s.arguments=NS(case='offline',deadline=float('inf'))
        s.group='offline'
        s.parent='input'
        s.cleaning=False
        s.media=NS(active=(NS(process=NS(pid=111)),),check=self.check,event=lambda *a,**k:None)
        self.log=[]
        s.journal=lambda *a,**k:self.log.append(k)
        self.fault=False

    def check(self):
        if self.fault:
            raise RuntimeError('Recorder fault')

    def test_inactive(self):
        self.session.media.active=None
        with patch.object(Timed,'call') as invoke,self.assertRaisesRegex(RuntimeError,'active recording'):
            self.session.pointer('ReceiveClick',61201)
        invoke.assert_not_called()

    def test_wait_fault(self):
        calls=[]
        def stub(owner,method,payload):
            calls.append(method)
            self.fault=True
            return json.dumps(dict(done=method=='Cancel',dispatched=False))
        with patch.object(Timed,'call',side_effect=stub),self.assertRaisesRegex(RuntimeError,'Recorder fault'):
            self.session.pointer('ReceiveClick',61201)
        self.assertEqual(calls,['Begin','Cancel'])
        self.assertFalse(self.log[-1]['cancel']['dispatched'])

    def test_lost_reply(self):
        with patch.object(Timed,'call',side_effect=[TimeoutError(),json.dumps(dict(done=True,dispatched=True))]) as invoke:
            with self.assertRaises(TimeoutError):
                self.session.pointer('ReceiveClick',61201)
        self.assertEqual([x.args[1] for x in invoke.call_args_list],['Begin','Cancel'])
        self.assertTrue(self.log[-1]['cancel']['dispatched'])

    def test_read_after_fault(self):
        self.fault=True
        with patch.object(Timed,'call',return_value='true') as invoke:
            self.assertEqual(self.session.call('MiniwowPrebattleProbe','IsOpeningReady'),'true')
            self.session.call('MiniwowChapterProbe','CapturePreferences')
            self.assertEqual(invoke.call_count,2)

    def test_attempt(self):
        before=roundtrip(read(LAST))[1]
        self.assertEqual(reconcile_attempt(before,before),'assembled')
        stale=roundtrip(read(LAST.parent/'0128-inn-supply-natural-preferences.json'))[1]
        with self.assertRaises(RuntimeError):
            reconcile_attempt(before,stale)
        previous=read(LAST.parent/'0100-encounter-02-paid.json')
        settled=roundtrip(read(LAST.parent/'0100-paid-battle-natural-preferences.json'))[1]
        self.assertEqual(reconcile_attempt(previous,settled),'settled')

    def test_original_inputs(self):
        root=LAST.parent.parent
        offer=read(next((root/'20261215-032628').glob('011-*6006.json')))
        self.assertTrue(offer['owns'] and offer['result']['accepted'])
        self.assertEqual(offer['result']['foremost'],'SelectClick')
        guided=read(next((root/'20261215-035405').glob('009-*ExploreBtn.json')))
        self.assertTrue(guided['accepted'])
        self.assertEqual((guided['name'],guided['hit']),('Main/MainPage/ExploreBtn','OpenClick'))


if __name__=='__main__':
    unittest.main()
