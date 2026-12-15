"""Failure injection on an isolated historical branch. No gather, purchase or claim."""
import sys, time
from threading import Timer
from preflight_chain import BASE, execute
from verified_session import Session, verify


class WaitingLoss(Session):
    def representative(self):
        self.enter(self.arguments.source)
        self.home()
        with self.video('stage/101006'):
            self.button('MapClick')
            self.button('StageClick')
            self.select_stage(101006)
            self.pointer('GatherClick',click=False)
            self.mark('before-fault')
            self.media.roll('protect-selected')
            recorder=self.media.active[0].process
            def inject():
                self.journal('injection',pid=recorder.pid)
                recorder.terminate()
            timer=Timer(.6,inject)
            timer.start()
            try:
                # No task page is open. A pending non-click must cancel on lost recording.
                self.pointer('JumpClick',task=61201,click=False,scroll=False,timeout=8)
            finally:
                timer.join()
            raise AssertionError('Recorder fault did not block the outstanding request')


if __name__=='__main__' and len(sys.argv)==3 and sys.argv[-1]=='--execute':
    execute(WaitingLoss,'waiting-loss',verify(sys.argv[1]),
            BASE/'MW078/history/20261215-042511-late/0034-claimed-61201-natural-preferences.json',
            'c939083ec7e9de2b582469575f76babe45e4b1b1f84b5e5002ae296e038505c1')
