"""Read only complete, captured transactions. Never update or inject gameplay state."""
import hashlib
import json
from pathlib import Path
import subprocess
import uuid

if not __debug__:
    raise RuntimeError('Run with assertions enabled')
root = Path('client/Library/GameCLI/Joint5357')
old = root.parent/'Continuous'
paths = {}
sha = lambda x: hashlib.sha256(x).hexdigest()


def read(path):
    raw = path.read_bytes()
    paths[str(path)] = sha(raw)
    return json.loads(raw)


def ledger(path, active=True):
    doc = read(path)
    v = json.loads(doc['home.homeentity.village'])
    t = json.loads(doc['task.taskcollectionentity.chapterid'])
    m = v['manor']
    n = m['activeCounts'].get('64224',0)
    issued = [r for r in t['tasks'] if r['id']==64224]
    if active:
        assert t['chapterId']==114 and len(issued)==1 and issued[0]['progress']==n
        assert (issued[0]['status']==0)==(n<3)
    else:
        assert t['chapterId'] < 114 and not issued and n==0
    return m,v['items'],n


def point(m, key):
    return next((p for y in m['rivals'] for p in y['points'] if p['id']==key),None)


def winner(m, uid, key):
    return next(y for y in m['rivals'] if y['uid']==uid)['inventory'].get(key,0)


def receipt(m,key):
    result, = [s for s in m['receipts'].values() if s.startswith(f'ContestResult/{key}/')]
    return result


def verify_loss(pre,post,key):
    before,items,n = pre
    after,paid,k = post
    job = point(before,key)
    assert job['helpTarget'] and len(job['workers'])==1
    assert any(h['uid']==1 and h['target']==job['helpTarget'] and h['workerId'] in job['workers'] for h in job['helpers'])
    assert point(after,key) is None and n==k
    result, = [r for r in after['results'] if r['resourceId']==key]
    assert result['time']==job['endTime'] and result['helpTarget']==job['helpTarget']
    assert result['winner'] not in (1,job['helpTarget'])
    item = str(result['itemId'])
    assert items.get(item,0)==paid.get(item,0)
    assert winner(after,result['winner'],item)-winner(before,result['winner'],item)==result['amount']
    assert not any(w in p['workers'] for y in [after,*after['rivals']] for p in y['points'] for w in job['workers'])
    return receipt(after,key)


a = root/'184951-7908f315'
cancel,_,n0 = ledger(a/'ledger-cancel-1.json')
preview,_,n1 = ledger(a/'ledger-preview-1.json')
sent,_,n2 = ledger(a/'ledger-sent-1.json')
withdraw,_,n3 = ledger(a/'ledger-withdrawn-1.json')
assert cancel==preview and n0==n1==n2==n3==0
assert point(sent,35)['helpTarget']==26 and point(sent,35)['workers']==[3]
assert not any(h['uid']==1 for h in point(withdraw,35)['helpers'])
assert not point(withdraw,35)['workers'] and point(withdraw,35)['helpTarget']==0
b = root/'185017-07b15241'
before,_,n4 = ledger(b/'ledger-sent-2.json')
paid,_,n5 = ledger(b/'ledger-paid-2.json')
reviewed,_,n6 = ledger(b/'ledger-reviewed-2.json')
assert n4==0 and n5==n6==1 and point(before,63)['helpTarget']==52
assert receipt(paid,63)==receipt(reviewed,63)=='ContestResult/63/1798627897777/52/26/52/52/70064/2/2/0/0'
later,_,n7 = ledger(root/'185352-d2e52eb3/ledger-paid-5.json')
assert n7==1 and not point(later,35)
assert receipt(later,35)=='ContestResult/35/1798628111589/26/39/26/0/70064/3/3/0/0'
assert receipt(later,63)==receipt(paid,63)
source = old/'Plunder-R5AidMain/20261217-085458-f8917ab2/checkpoints/00022.json'
loss = ledger(source,False)
assert paths[str(source)]=='743bccc5487346b3dd9fe416e0952e5fd067f2f3aa6feb2899e9f35943f6051f'
losses = [verify_loss(loss,ledger(f,False),78) for f in sorted((old/'Plunder-R6LossMain/20261217-100719-5385659f/checkpoints').glob('*.json'))]
assert len(losses)==5 and len(set(losses))==1

name = 'client/Assets/Scripts/Systems/Home/HomeVillageEntity.ManorPlunder.cs'
historical = subprocess.check_output(['git','show','f89aa9211:GameCLI/examples/unitys/miniwow/'+name])
frozen = read(Path('tools/manor-plunder-cheer/candidates/R6.json'))['files'][name]
assert sha(historical.replace(b'\n',b'\r\n'))==frozen
current = Path(name).read_bytes()
paths[name] = sha(current)
guard = b'if (winner == point.helpTarget && point.helpers.Any(h => h.uid == 1 && h.target == winner))'
assert historical.count(guard)==current.count(guard)==1

direct = []
for sent_path in sorted(root.glob('*/ledger-sent-*.json')):
    paid_path = sent_path.with_name(sent_path.name.replace('-sent-','-paid-'))
    if not paid_path.exists() or not (paid_path.parent/'manifest.json').exists():
        continue
    sent_doc = read(sent_path)
    if json.loads(sent_doc['task.taskcollectionentity.chapterid'])['chapterId']!=114:
        continue
    village = json.loads(sent_doc['home.homeentity.village'])
    matching = [p for r in village['manor']['rivals'] for p in r['points'] if p['helpTarget']]
    for p in matching:
        result = next((r for r in ledger(paid_path)[0]['results'] if r['resourceId']==p['id']),None)
        if result and result['winner']!=p['helpTarget'] and result['helpTarget']==p['helpTarget']:
            direct.append(verify_loss(ledger(sent_path),ledger(paid_path),p['id']))

summary = dict(cancelled=n0,withdrawn=n3,withdrawnLaterWon=receipt(later,35),otherWin=receipt(later,63),afterBoth=n7,
               priorLoss=losses[0],priorSnapshots=len(losses),priorFrozenSha=frozen,chapter114Losses=direct)
print(json.dumps(summary,indent=2))
for path,digest in paths.items():
    assert sha(Path(path).read_bytes())==digest
output = root/('manor-outcomes-'+uuid.uuid4().hex[:8]+'.json')
with output.open('x',encoding='utf8') as fp:
    json.dump(dict(summary=summary,sha256=paths),fp,indent=2)
print(output)
