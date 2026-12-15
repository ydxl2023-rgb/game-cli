"""Offline T1 checks. Raw evidence and runs.csv are strictly read-only."""
from copy import deepcopy
from unittest.mock import patch
import unittest
import report

ROOT = report.BASE/'Continuous'
BASELINE = ROOT/'baseline/20261215-050426-ca257788'
T0 = ROOT/'validation/20261215-051739-c801b172'
FAULT = ROOT/'fault/20261215-051418-fbae0ed5'


class ReportTests(unittest.TestCase):
    def setUp(self):
        self.actions = report.lines(T0/'actions.jsonl')
        self.issues = set()

    def test_baseline(self):
        row = report.review(BASELINE)
        self.assertEqual(row['rawResult'],'completed')
        self.assertEqual(row['lastCheckpoint'],report.digest(BASELINE/'0020-restored-natural-preferences.json'))
        self.assertNotEqual(row['lastCheckpoint'],row['source'])
        self.assertEqual((row['confirmedPointers'],row['checkpoints']),(4,5))

    def test_overlap_and_timing(self):
        row = report.review(T0)
        self.assertEqual(row['rawResult'],'completed')
        self.assertEqual(row['boundariesSeconds'],'-2.204792')
        self.assertEqual((row['confirmedPointers'],row['frames']),(4,465))
        self.assertEqual((row['cli'],row['timedCli']),(116,115))
        self.assertEqual(row['waitsUnmet'],0)

    def test_fault_preserves_bad_mp4(self):
        row = report.review(FAULT)
        self.assertEqual(row['rawResult'],'exception')
        self.assertIn('clip-000002:48:64d52708f594e8a1',row['failedClips'])
        self.assertEqual(len(row['mp4'].split()),2)
        self.assertEqual((row['mediaErrors'],row['missingEvents']),(2,1))
        self.assertEqual(row['boundariesSeconds'],'0.587267')

    def test_no_completion_marker(self):
        actual = report.Path.exists
        with patch.object(report.Path,'exists',lambda p: p != T0/'completed.json' and actual(p)):
            self.assertEqual(report.outcome(T0,self.issues),'incomplete')
        self.assertIn('no-completion-marker',self.issues)

    def test_crash_without_duration(self):
        actual = report.read
        def interrupted(path):
            if path.name=='duration.json':
                raise FileNotFoundError()
            return actual(path)
        with patch.object(report,'read',side_effect=interrupted):
            self.assertEqual(report.summarize(T0)['rawResult'],'incomplete')

    def test_missing_video_index(self):
        actual = report.Path.exists
        with patch.object(report.Path,'exists',lambda p: p.name!='video-index.json' and actual(p)):
            row = report.recordings(T0,False,[],self.issues)
        self.assertEqual(len(row['failedClips'].split()),2)
        self.assertEqual(row['mp4'],'')
        self.assertEqual(report.outcome(T0,self.issues),'incomplete')

    def test_request_without_result(self):
        clicks,unresolved = report.paired_actions(self.actions[:-1],self.issues)
        self.assertEqual((len(clicks),unresolved),(3,1))
        self.assertEqual(report.outcome(T0,self.issues),'incomplete')

    def test_duplicate_or_reordered_result(self):
        for actions in (self.actions+self.actions[:2],self.actions[::-1],self.actions+self.actions[-1:]):
            issues = set()
            report.paired_actions(actions,issues)
            self.assertEqual(report.outcome(T0,issues),'incomplete')

    def test_lost_response_and_cancel(self):
        key = self.actions[0]['request']['id']
        for extra in ({'cancel':self.actions[1]['result']},{'cancelUnknown':key}):
            issues = set()
            clicks, unresolved = report.paired_actions([self.actions[0],{'unknown':key},extra],issues)
            self.assertEqual((len(clicks),unresolved),(0,1))
            self.assertEqual(report.outcome(T0,issues),'incomplete')

    def test_mixed_frames(self):
        modified = deepcopy(self.actions)
        modified[1]['result']['events'][-1]['frame'] += 1
        clicks, _ = report.paired_actions(modified,self.issues)
        self.assertEqual(len(clicks),3)
        self.assertIn('invalid-pointer',self.issues)

    def test_native_calls_need_separate_review(self):
        request = dict(token='a',member='Select')
        reply = dict(token='a',reply='observed')
        self.assertEqual(report.native_actions([request,reply],self.issues),1)
        self.assertFalse(self.issues)
        report.native_actions([request],self.issues)
        self.assertIn('unpaired-native',self.issues)


if __name__=='__main__':
    unittest.main(verbosity=2)
