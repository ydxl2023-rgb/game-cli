"""Reuses Continuous capture and the existing protected, isolated chapter 40 checkpoint."""
import sys, json, time, subprocess, csv
from pathlib import Path

here = Path(__file__).resolve().parent
tools = here.parent
sys.path.insert(0,str(tools/'fixed-battle-expansion/area06-106009-106016'))
from live import Batch, r, idle, BACKUP

cache = tools/'mainline-chapters-01-10/route/cache'
work = tools.parent/'client/Library/GameCLI/HeroRollout'
source = r.ROOT/'DFIX-R2/20261218-022305-3140aa53/checkpoints/00029.json'
sha = '767d4026a0ed5e8e5c8dbe17c9773984ff9aee790adbe1ef85ff0b72a4534cf1'

def build(label):
    dst = cache/(label+'-route')
    dst.mkdir()
    dll = dst/'HeroReview.dll'
    cmd = r.read(cache/'DFIXDNew-route/compile.json')['command']
    cmd = ['/out:'+str(dll) if a.startswith('/out:') else a for a in cmd]+[str(here/'HeroDetailObserver.cs')]
    # Carry the existing arena offer-button selector into this route's local observer.
    index, = [i for i,arg in enumerate(cmd) if arg.endswith('MiniwowPointerProbe.cs')]
    code = Path(cmd[index]).read_text(encoding='utf-8-sig')
    anchor = '        bool matchedOwner = string.IsNullOrEmpty(owner) && identity == 0;'
    assert code.count(anchor)==1
    selector = """
        if (request.Value<string>("arenaField") == "offerButtons")
        {
            var arena = button.GetComponentInParent<UIArena>();
            if (!arena || Read<Button[]>(arena, "offerButtons").ElementAtOrDefault(request.Value<int>("slot")) != button)
                return false;
        }
"""
    local = dst/'MiniwowPointerProbe.cs'
    local.write_text(code.replace(anchor,selector+anchor),encoding='utf8')
    cmd[index]=str(local)
    subprocess.run(cmd,cwd=tools.parent,check=True)
    review = dict(dll=str(dll),sha256=r.digest(dll),references={a[11:]:r.digest(tools.parent/a[11:]) for a in cmd if a.startswith('/reference:')},
                  sources={a:r.digest(tools.parent/a) for a in cmd if a.endswith('.cs')})
    (dst/'review.json').write_text(json.dumps(review,indent=2))

class HeroRoute(Batch):
    budget = 900
    branch = 'heroes'

    def details(self, count):
        def rows(name):
            with (here/name).open(encoding='utf-8-sig') as stream:
                return list(csv.DictReader(stream))
        native = {v['guid']:v['asset'].removeprefix('client/') for v in rows('model-resources.csv')}
        paths = {int(v['heroId']):native[v['UIHero']] for v in rows('models.csv')}
        self.pointer('OpenClick',owner='UIHomeEntry',identity=402)
        self.wait(lambda:self.shown('UIHero') and self.ready('Filter0Click'),'roster',25)
        time.sleep(.6)
        self.press('UIHeroCard','SelectClick')
        self.wait(lambda:self.ready('BackClick'),'detail',20)
        seen = set()
        for i in range(count):
            if i:
                self.pointer('NextClick',owner='UIHero')
            row = json.loads(self.call('HeroDetailObserver','Detail'))
            self.journal('details',**row)
            assert row['active'] and row['asset']==paths[row['id']] and row['animation']=='idle' and row['visible']==1
            assert row['id'] not in seen
            seen.add(row['id'])
        self.pointer('BackClick',owner='UIHero')
        self.pointer('CloseClick',owner='UIHero')
        self.home()

    def independent(self):
        self.home()
        idle(self.previous[1])
        with self.video('heroes',True):
            api=self.note('int64',self.parsed('EquipmentContracts',str(2**53+1)))
            assert api['listing']['item']['id']==2**53+1
            self.details(2)
        self.redeploy()
        self.fight(106016,True)
        before=self.previous[1]
        self.restart()
        after=self.previous[1]
        for key in ('lastFight','fightReceipts','passedStages','receipts','deployment','recruit'):
            assert before[key]==after[key],key
        idle(after)

if __name__=='__main__':
    assert __debug__ and not BACKUP.exists()
    assert r.digest(source)==sha and r.read(source.parents[1]/'restoration.json')['exactNamespace']
    idle(r.roundtrip(r.read(source))[1])
    label=sys.argv[2]
    assert label.isalnum()
    if sys.argv[1]=='--build':
        build(label)
    elif sys.argv[1]=='--execute':
        assert not (r.ROOT/label).exists()
        r.execute(HeroRoute,label,label,source,sha)
