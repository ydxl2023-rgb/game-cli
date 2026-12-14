"""Single native smoke route using the existing archive and window-video implementation."""
import hashlib
import json
import sys
import time
from pathlib import Path
from types import SimpleNamespace

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root/'tools/hero-system/acceptance'))
from preflight import HeroReview, verify_original, namespace
sys.path.insert(0, str(root/'tools/hospital-system/acceptance'))
from protect_current_user import protect_current_user


class Review(HeroReview):
    def button(self, name, click=True):
        self.wait_read(lambda: self.call('MiniwowIncomeRecruitProbe','IsButtonReady',name).lower()=='true',
                       'native raycast '+name,20)
        if click:
            assert self.call('MiniwowChapterProbe','ClickButton',name).lower()=='true',name

    def smoke(self, path):
        self.call('MiniwowPrebattleProbe','RestoreUser',str(path))
        self.full_restart()
        self.wait_read(lambda: self.observe()['input'],'actual Home input')
        self.record('home')
        self.save('geometry',json.loads(self.call('MiniwowHomeProbe','GameViewGeometry')))
        with self.video('map-search'):
            self.button('MapClick')
            self.button('MapMotion_SearchBtn')
            self.button('SearchBtn',False)
            self.record('opened')
            self.capture('actual-search')
            self.return_login('search')

    def cleanup(self):
        status=self.wait_read(lambda: s if (s:=self.cli('run','status'))['isPlaying']==s['isPlayingOrWillChangePlaymode'] else None,'stable editor',120)
        if status['isPlaying']:
            try:
                if self.call('MiniwowPrebattleProbe','IsLoginReady').lower()!='true':
                    self.return_login('cleanup')
            finally:
                try:
                    self.restore_latest()
                finally:
                    if self.cli('run','status')['isPlaying']:
                        if (root/'client/Library/MW024-player-backup.json').exists():
                            self.call('MiniwowFirstBattleProbe','Restore')
                        self.call('UnityEngine.PlayerPrefs','Save')
                        self.cli('run','stop')
                        self.wait_read(lambda: not self.cli('run','status')['isPlaying'],'stop')
        if self.cli('run','status')['isPaused']:
            self.cli('run','resume')
        self.save('final-console',self.cli('console','--type','error','--count','100'))
        status=self.cli('run','status')
        self.save('final-state',status)
        assert not any(status[k] for k in ('isPaused','isPlaying','isPlayingOrWillChangePlaymode'))
        verify_original(self.arguments.protection)
        print('exact restore verified', flush=True)


if __name__=='__main__':
    record=next(r for r in json.loads((root/'tools/growth-capability-batch/NEXT-INPUTS.json').read_bytes())['inputs']
                if r['key']=='natural-green-complete')
    path=root/record['path']
    assert len(path.read_bytes())==record['bytes'] and hashlib.sha256(path.read_bytes()).hexdigest()==record['sha256']
    args=SimpleNamespace(mode='072-preflight',protection=Path(protect_current_user()['protection']))
    verify_original(args.protection)
    review=Review(args)
    print(review.output,flush=True)
    review.save('source',record)
    start=time.monotonic()
    try:
        review.start()
        review.smoke(path)
    finally:
        try:
            review.cleanup()
        finally:
            review.save('duration',dict(seconds=time.monotonic()-start))

