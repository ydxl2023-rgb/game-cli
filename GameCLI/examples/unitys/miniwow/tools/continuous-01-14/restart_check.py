"""Bound window checks and exact post-reward restart. Never issue a second claim."""
from verified_session import Session,verify,execute,BASE,read,digest
from late import current,balance,roundtrip
from media import wr
from report import checked_restore
import sys,unittest

D=BASE/'Continuous/restart-continuous/20261215-055852-2e8e0a57'
SOURCE=D/'checkpoints/00004.json'
SHA='14cf683af5693e5261017348728cd7a6013027b84ee9dc8b036291efeac073aa'

class WindowTests(unittest.TestCase):
    def test_reload(self):
        main=dict(pid=66688,hwnd=148970136,clientSize=[1920,997])
        dialog=dict(pid=66688,hwnd=35258406,clientSize=[512,62])
        self.assertEqual(wr.select_window([dialog,main],66688,main)['hwnd'],main['hwnd'])
        with self.assertRaises(RuntimeError):
            wr.select_window([dialog,main],66688)
        for other in [dialog,dict(main,pid=1),dict(main,clientSize=[1024,700])]:
            with self.assertRaises(RuntimeError):
                wr.select_window([other],66688,main)

    def test_origin(self):
        checked_restore(D)
        assert digest(SOURCE)==SHA
        state,s=roundtrip(read(SOURCE))
        assert current(state,61201)['status']==2 and s['receipts'].count(61201)==1

class Restart(Session):
    def representative(self):
        self.enter(SOURCE)
        self.home()
        self.restart_check('retained')
        tasks,home=self.mark('terminal')
        assert current(tasks,61201)['status']==2 and home['receipts'].count(61201)==1
        assert balance(home,70001)==balance(roundtrip(read(SOURCE))[1],70001)
        self.media.event('restart-paid-verified',task=61201)

if __name__=='__main__' and sys.argv[1:]==['--execute']:
    WindowTests().test_origin()
    execute(Restart,'restart-bound',verify('T3'),SOURCE,SHA)
