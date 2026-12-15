"""Exercise timer attribution against immutable history without touching Unity."""
import unittest
from copy import deepcopy
from checkpoint import BASE,LAST,read,roundtrip
from recovery import reconcile_attempt

class Timer(unittest.TestCase):
    def setUp(self):
        self.source=roundtrip(read(LAST))[1]
        self.now=roundtrip(read(BASE/'Continuous/natural/20261215-054002-1888f2d7/checkpoints/00002.json'))[1]

    def test_due(self):
        self.assertEqual(reconcile_attempt(self.source,self.now),'assembled')

    def test_invalid(self):
        for key,n in [('83008',15),('83008',17),('70008',0)]:
            changed=deepcopy(self.now)
            changed['items'][key]=n
            with self.assertRaises(RuntimeError):
                reconcile_attempt(self.source,changed)
        for key in ['purchased','nextRefreshTicks']:
            changed=deepcopy(self.now)
            changed['explore']['horn'][key]+=1
            with self.assertRaises(RuntimeError):
                reconcile_attempt(self.source,changed)
        changed=deepcopy(self.now)
        next(iter(v for v in changed['explore']['randomEvents'].values() if v['status']==1))['assembly']['stageId']+=1
        with self.assertRaises(RuntimeError):
            reconcile_attempt(self.source,changed)
