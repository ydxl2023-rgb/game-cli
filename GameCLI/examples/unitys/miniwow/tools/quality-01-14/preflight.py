from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'continuous-01-14/closure'))
import review_final as r

class Preview(r.Cases):
    def exercise(self):
        with self.segment('real-targets'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=202)
            self.pointer('ReceiveClick',task=80001,click=False)
            self.pointer('Box1',owner='UIDailyTask')
            r.time.sleep(1.2)
            self.pointer('Preview',owner='UIDailyTask',u=.12,v=.12)
            self.pointer('CloseClick',owner='UIDailyTask',u=.10,v=.045)
            self.home()
            _,before=self.previous
            _,after=self.mark('closed')
            assert all(before[k]==after[k] for k in ('daily','items','receipts'))

if __name__=='__main__':
    assert __debug__ and sys.argv[1:]==['--execute']
    assert r.reviewed('closeD')==r.read(r.ROOT/'closeD.json')
    r.execute(Preview,'quality-preflight','closeDNew',*r.original('dailywindow'))
