"""R3. Each isolated cursor is read by a fresh HomeEntity, never by a warm login."""
import ctypes
from sample056 import Sample, Path, r, idle, verify_start, ready, BACKUP, argparse, time, json

class Cold(Sample):
    def enter(self,path):
        super().enter(path)
        if not self.branch:
            assert self.previous[1]['tower']['currentId']==self.target
            self.picture('before-target')
    def independent(self):
        if self.branch=='wheel':
            super().independent()
        else:
            assert self.branch=='replay' and self.previous[1]['tower']['victories']['10071']=='tower:146'
            assert self.previous[1]['receipts']==self.original['receipts']
    def tower_run(self,i,target):
        assert target==self.target==self.previous[1]['tower']['currentId']
        super().tower_run(i,target)
    def restart(self):
        super().restart()
        with self.video('terminal'):
            self.note('final-bar',self.progress())
            self.picture('final-bar')
            view=r.page(self)
            self.note('terminal-state',view)
            if any(x.get('name')=='TaskChapterPlate' for x in self.progress()['buttons']):
                self.pointer('TaskChapterPlate')
                page=r.ready(self,'chapter',lambda p:p['chapter'])
                self.note('final-page',page)
                time.sleep(1)
                self.picture('final-page')
                self.pointer('BackClick',owner='UIChapterTask')
                self.home()

def prepare(src,target,write):
    raw=r.read(src)
    t,v=r.roundtrip(raw)
    idle(v)
    old=v['tower']
    current=old['currentId']
    assert (len(v['receipts']),current,target) in ((310,10072,10145),(318,10146,10175))
    assert old['clearedId']==current-1 and str(target) not in old['victories']
    change=dict(old,currentId=target)
    text=raw[r.vill]
    key='"tower":'
    assert text.count(key)==1
    index=text.index(key)+len(key)
    previous,end=json.JSONDecoder().raw_decode(text,index)
    assert previous==old
    out={**raw,r.vill:text[:index]+json.dumps(change,ensure_ascii=False,separators=(',',':'))+text[end:]}
    assert r.roundtrip(out)==(t,{**v,'tower':change})
    folder=r.BASE/'MW056'/'cold'/r.digest(src)
    path=folder/'preferences.json'
    if write:
        folder.mkdir(parents=True,exist_ok=True)
        if not path.exists():
            r.publish(path,out)
        assert r.read(path)==out
        delta=dict(input=r.digest(src),output=r.digest(path),target=target,delta={'tower.currentId':[current,target]})
        if not (folder/'delta.json').exists():
            r.publish(folder/'delta.json',delta)
        assert r.read(folder/'delta.json')==delta
    return path

def last(case):
    folder,=(r.ROOT/('MW056-'+case)).iterdir()
    assert r.read(folder/'restoration.json')['exactNamespace'] and r.read(folder/'restoration.json')['exactTyped']
    return r.links(folder,Path(r.read(folder/'source.json')['path']))[-1]

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('part',choices=['wheel','replay','145','175'])
    parser.add_argument('--execute')
    args=parser.parse_args()
    verify_start()
    ready(63825)
    source=last('R2')
    assert r.digest(source)=='dcace9403195d87eac15be2127e01e399041bdf87d9f1d750a84455612cba300'
    if args.part in ('wheel','replay'):
        Cold.branch=args.part
        case='MW056-SideR3'+args.part
        path=last('R1Continue')
        assert r.digest(path)=='d234ac8ec345130e3b41e4819b900aec65218a68d4f01524299e33845299495a'
        if args.part=='wheel':
            path=path.parent/'00035.json'
            assert r.digest(path)=='491bfa80dc50fcd9c61570196a446e63541452c4e6a0c14de10e5b4eaae43c0c'
    else:
        case='MW056-R3A' if args.part=='145' else 'MW056-R3B'
        Cold.target=10000+int(args.part)
        if args.part=='145':
            Cold.until=63817
        else:
            source=last('R3A')
            assert (source.parent.parent/'completed.json').exists()
            assert r.roundtrip(r.read(source))[1]['receipts'][-1]==63817
        path=prepare(source,Cold.target,bool(args.execute))
    if args.execute:
        assert not BACKUP.exists() and not (r.ROOT/case).exists()
        # Hold the display awake only for this recording process. No system settings changed.
        state=ctypes.windll.kernel32.SetThreadExecutionState
        try:
            state(0x80000003)
            r.execute(Cold,case,args.execute,path,r.digest(path))
        finally:
            state(0x80000000)
