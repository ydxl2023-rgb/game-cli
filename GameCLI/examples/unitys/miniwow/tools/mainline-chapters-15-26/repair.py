"""Only unresolved MW055 visual samples and guide outcomes. No campaign continuation."""
import ctypes
import json
import sys
import time
import traceback
from supplement import Supplemental, cases, source, root, execute, BACKUP, read, roundtrip, current

# Restore each missing receipt picture from its immediate pending checkpoint.
cases.update({62002:(6,8),62003:(6,14),62004:(6,20),62005:(6,26),62108:(6,37),
              62101:(6,40),62107:(6,63),62104:(6,67),62105:(6,71),62106:(6,75),
              62111:(6,78),62112:(6,84)})
groups={62202:[62202],137:[137],61912:[61912],62006:[62006],
        62002:[62002,62003,62004,62005],62108:[62108,62101,62107,62104],
        62105:[62105,62106,62111,62112]}

class Repair(Supplemental):
    def picture(self,label):
        # Keep only sealed GameView captures. Desktop foreground is unrelated to these cases.
        time.sleep(.3)
        self.note('view-'+label,self.progress())

    def pointer(self,name,*args,**kw):
        if self.subject==62202 and name.endswith('/StatueEquipAndRuneCom/Bags/0'):
            # Source snapshot has occupied slots 1 and 2. Third bag entry is instance 5.
            name=name[:-1]+'2'
        return super().pointer(name,*args,**kw)

    def restore_draw(self):
        for _ in range(4):
            time.sleep(.85)
            top=self.progress()['top']
            if self.shown('UISevenDaySign'):
                self.pointer('CloseClick',owner='UISevenDaySign')
                self.wait(lambda:not self.shown('UISevenDaySign'),'dismiss sign',10)
            elif self.shown('UIFirstRecharge'):
                self.close_first()
            elif self.heroes.ready('UIRecruitCall','ResultCloseClick'):
                break
            else:
                self.note('overlay',top)
        super().restore_draw()

    def representative(self):
        for n,i in enumerate(self.samples):
            self.subject=i
            if n:
                with self.video('return-to-login'):
                    self.login()
                p,sha=source(i)
                self.arguments.source=p
                self.previous=roundtrip(read(p))
                self.parent=sha
                self.journal('branches',task=i,path=str(p),sha256=sha,offset=self.serial)
            super().representative()
            if i==62202:
                t,v=self.previous
                assert current(t,i)['progress']==3
                assert sorted(int(k) for k,x in v['totems'].items() if x.get('inStatue'))==[2,5,7]

if __name__=='__main__':
    assert __debug__ and not BACKUP.exists()
    targets=list(map(int,sys.argv[2:])) or list(groups)
    inputs={i:source(i) for k in targets for i in groups[k]}
    print('verified',list(inputs),flush=True)
    if len(sys.argv)==1: sys.exit()
    assert sys.argv[1]=='--execute'
    state=ctypes.windll.kernel32.SetThreadExecutionState
    try:
        state(0x80000003)
        for i in targets:
            case='MW055-R12-'+str(i)
            assert not BACKUP.exists() and not (root/case).exists()
            Repair.samples=groups[i]
            try:
                execute(Repair,case,'PlunderMW055KNew',*inputs[i])
            except Exception:
                traceback.print_exc()
            folder,=(root/case).iterdir()
            end=read(folder/'restoration.json')
            assert end['exactNamespace'] and end['exactTyped'] and not end['backupActive']
            assert not end['recordingPids'] and not end.get('errors') and not BACKUP.exists()
            assert not read(folder/'final-console.json')['totalCount']
            if not (folder/'completed.json').exists():
                assert (folder/'checkpoints/00001.json').exists()
                print('Incomplete isolated branch',i,flush=True)
    finally:
        state(0x80000000)
