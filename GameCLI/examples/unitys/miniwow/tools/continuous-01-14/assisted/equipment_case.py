"""User-approved equipment money for named buyers only. No inventory, rewards or game time changes."""
from flow import *
from late import ready, wallet
BUYERS=(137,138,141)
def funds(t,s):
    assert not paid(s) and t['chapterId'] in (11,12)
    assert set(BUYERS)<=({s['heroId'],*s['recruit']['heroes']}&ready)
    ledger={}
    for h in BUYERS:
        trade=config('BlacksmithHero')[str(h)]['Trade']
        need=[]
        for slot,key in enumerate(('armor','equipped','rings')):
            if str(h) in s['blacksmith'][key]:
                continue
            row,=[v for v in config('BlacksmithRecipe').values() if v['Slot']==slot and v['Tier']==1
                  and v['Quality']==0 and (slot!=1 or v['Trade']==trade)]
            assert row['Price']==113
            need.append((row['ID'],row['Price']))
        before=wallet(s,h)
        ledger[str(h)]={'before':before,'needs':need,'add':max(0,sum(p for i,p in need)-before)}
    assert sum(row['add'] for row in ledger.values())<=899
    return ledger

def derive(path,sha):
    assert digest(path)==sha
    checked_restore(path.parents[1])
    rows=lines(path.parents[1]/'transactions.jsonl')
    assert rows[-1]['sha256']==sha and Path(rows[-1]['path'])==path
    source=read(path)
    t,s=roundtrip(source)
    ledger=funds(t,s)
    print('Personal equipment budgets',ledger,flush=True)
    updated=s['heroGoldById'].copy()
    for h,row in ledger.items():
        assert updated[h]==row['before']
        updated[h]+=row['add']
    raw=source[vill]
    key='"heroGoldById":'
    off=raw.index(key)+len(key)
    previous,end=json.JSONDecoder().raw_decode(raw,off)
    assert previous==s['heroGoldById']
    data={**source,vill:raw[:off]+json.dumps(updated,separators=(',',':'))+raw[end:]}
    assert roundtrip(data)==(t,{**s,'heroGoldById':updated})
    return data,ledger

class Funded(Assisted):
    def representative(self):
        self.save('equipment-funds',read(self.arguments.source.parent/'input.json'))
        return super().representative()

if __name__=='__main__':
    src=ROOT/'assisted/20261215-063204-4a1b5201/checkpoints/00036.json'
    sha='4eeb76f2e3ac0c63b016c4544730f463b53caf7b845ecfa9757f130fb8c978e7'
    data,ledger=derive(src,sha)
    tasks,account=roundtrip(data)
    assert tasks['chapterId']==12 and current(tasks,61203)['progress']==7
    assert current(tasks,61201)['status']==2 and account['receipts'].count(61201)==1
    assert digest(src.with_name('00035.json'))==sha
    assert verify('T3')=='productANew'
    if sys.argv[1:]==['--execute']:
        out=ROOT/'assisted-input-b'
        out.mkdir()
        path=out/'preferences.json'
        publish(path,data)
        assert read(path)==data and digest(src)==sha
        publish(out/'input.json',dict(parent=sha,source=str(src),sha256=digest(path),
                wallets=ledger,case=digest(Path(__file__)),natural=False))
        execute(Funded,'assisted','productANew',path,digest(path))
