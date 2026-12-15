"""User-authorized material-assisted test case. Uses frozen T3 without changing natural evidence."""
import sys, json, argparse
from collections import Counter
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'product'))
from mainline import Campaign, BASE, verify, execute, current, config, paid, require, IDS
from late import vill, roundtrip, balance, read
from report import checked_restore,lines,digest
from media import publish
ROOT=BASE/'Continuous'
PREV=ROOT/'natural/20261215-060537-ad9345db'
ORIGINAL=PREV/'checkpoints/00012.json'
HASH='51afbb2d8b71026fa31adf696cf105130a1bad8c4dd3abd24ad8a4f63cb36534'
DATA=ROOT/'assisted-input-a'
# White gear can return to the shelf. Reserve the distinct weapon trades, reuse one white armor and ring each.
PLAN={110001:2,110011:4,110021:4,110101:3,110111:5,110121:5,110201:3,110211:3,110221:3}

def prepare():
    checked_restore(PREV)
    assert digest(ORIGINAL)==HASH
    records=lines(PREV/'transactions.jsonl')
    assert records[-1]['sha256']==records[-2]['sha256']==HASH
    assert records[-1]['label']=='interrupted' and records[-2]['label']=='returned-tax'
    assert not (PREV/'observation-error.json').exists()
    source=read(ORIGINAL)
    tasks,home=roundtrip(source)
    assert current(tasks,60980)['progress']==2 and not paid(home)
    assert home['items']['76005']==3 and len(home['fightReceipts'])==12
    budget=Counter()
    for row in config('BlacksmithCost').values():
        if row['RecipeID'] in PLAN and 76001<=row['ItemID']<=76010:
            budget[row['ItemID']]+=row['Amount']*PLAN[row['RecipeID']]
    for i in IDS[47:]:
        for reward in config('Task')[str(i)]['Rewards']:
            if reward['Id'] in budget:
                budget[reward['Id']]-=reward['Num']
    costs={k:max(0,n-balance(home,k)) for k,n in budget.items() if n>balance(home,k)}
    assert costs[76005]==13 and set(costs)<=set(range(76001,76011))
    items=home['items'].copy()
    for k,n in costs.items():
        items[str(k)]=items.get(str(k),0)+n
    # Change only the top-level inventory JSON; preserve every other preference byte.
    raw=source[vill]
    off=raw.index('"items":{')+len('"items":')
    previous,end=json.JSONDecoder().raw_decode(raw,off)
    assert previous==home['items']
    staged={**source,vill:raw[:off]+json.dumps(items,separators=(',',':'))+raw[end:]}
    assert roundtrip(staged)==(tasks,{**home,'items':items})
    print('60980 2/3, stock short by 5 on next craft. Net supply for remaining gear:',costs,flush=True)
    return staged,costs

class Assisted(Campaign):
    def dungeon(self,desired=2):
        state=self.progress()
        target=state['tracked']
        require(target in (60979,61308,61417) and current(state,target)['status']=='Active',
                'No optional battles in this scenario')
        if target==61417 and self.money()['tax']['balance']:
            with self.segment('required-tax'):
                if not self.ready('TaxClick'):
                    self.walk_to(60020)
                self.button('TaxClick')
                self.collect_income()
                self.home()
            return
        if not hasattr(self,'attempted'):
            self.attempted=set()
        require(target not in self.attempted,'No repeated dungeon for materials')
        self.attempted.add(target)
        self.note('required-objective',dict(task=target))
        return super().dungeon(desired)

    def fixed(self):
        assert self.progress()['tracked'] in (60981,61194)
        assert 101005 not in self.money()['passedStages']
        return super().fixed()

    def representative(self):
        self.save('assistance',read(DATA/'input.json'))
        return super().representative()

if __name__=='__main__':
    assert __debug__ and digest(ROOT/'T3.json')=='c6b60a4d639175ad40c7e82a922fa94afac3a56885dbada37dcd209ce95ef970'
    observer=verify('T3')
    assert observer=='productANew'
    data,costs=prepare()
    if sys.argv[1:]==['--execute']:
        DATA.mkdir()
        path=DATA/'preferences.json'
        publish(path,data)
        assert read(path)==data and digest(ORIGINAL)==HASH
        publish(DATA/'input.json',dict(parent=HASH,source=str(ORIGINAL),sha256=digest(path),
            items=costs,plan=PLAN,case=digest(Path(__file__)),natural=False))
        execute(Assisted,'assisted',observer,path,digest(path))
