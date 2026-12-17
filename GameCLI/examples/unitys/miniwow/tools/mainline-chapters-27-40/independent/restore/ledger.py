"""Independently cross-check chapter configuration and adjacent on-disk reward transactions."""
import csv
import hashlib
import json
from pathlib import Path
import sys

import openpyxl

assert __debug__
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
BASE = ROOT / 'client/Library/GameCLI/Continuous'


def read(path):
    return json.loads(path.read_bytes())


def source(name):
    return read(ROOT / f'research/config-study/tables/tb{name}.json')


def exported(name):
    return read(ROOT / f'client/Assets/Data/Jsons/Excels/{name}Config.bytes')['data']


def checksum(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def sheet(book, key):
    rows = book[key].iter_rows(min_row=2, values_only=True)
    names = next(rows)
    next(rows)
    result = {}
    for row in rows:
        if row[0] is None:
            continue
        assert row[0] not in result
        result[row[0]] = dict(zip(names, row))
    return result


chapters = {r['ID']:r['TaskId'] for r in source('chaptertask')}
order = [i for n in range(27,41) for i in chapters[n]]
assert len(set(order)) == len(order) == 145 and order[77:79] == [62908,63303]
tasks = {x['TaskID']:x for x in source('task') if x['TaskID'] in order}
items = {x['Id']:x for x in source('item')}


def check_tables():
    book = openpyxl.load_workbook(ROOT/'config/propTask.xlsx', read_only=True, data_only=True)
    xc, xt, xg = [sheet(book, name) for name in ('TaskChapter','Task','TaskGuide')]
    book.close()
    cc, ct, cg, lang = map(exported, ['TaskChapter','Task','TaskGuide','Language'])
    guides = {r['ID']:r for r in source('guidetask')}
    capability = ROOT/'tools/development-tasks/chapter-task-capabilities.csv'
    with capability.open(encoding='utf-8-sig') as f:
        matrix = {int(x['task_id']):x for x in csv.DictReader(f)}
    assert len(ct) == len(xt)
    for n in range(27,41):
        assert xc[n]['NextChapterID'] == cc[str(n)]['NextChapterID'] == (n+1 if n<40 else 0)
        assert json.loads(xc[n]['TaskIDs'].replace('{','[').replace('}',']')) == cc[str(n)]['TaskIDs'] == chapters[n]
        for pos, i in enumerate(chapters[n],1):
            x, c, t, m = xt[i], ct[str(i)], tasks[i], matrix[i]
            assert (int(m['chapter']),int(m['position'])) == (n,pos)
            assert x['Description'] == t['TaskDescription'] == m['description'] == lang.get(c['Description'],c['Description']),i
            assert x['TaskConditionType'] == t['FinishConditionType']['name'] == m['condition']
            assert x['SourceConditionType'] == c['SourceConditionType'] == t['FinishConditionType']['value']
            shape = t['FinishConditionValues']
            assert shape == json.loads(m['parameters'])
            assert x['TaskConditionShape'] == shape['$type'].split('.')[-1]
            for key in ('Param1','Param2','Param3'):
                assert x[key] == c[key] == shape.get(key,0)
            for key in ('FinishValue','ShowTips','QuestValue','Priority','NPCTalkID','TipsDelayTime','GuideConversationDelayTime','GuideConversationID'):
                assert x[key] == c[key] == t[key],(i,key)
            assert int(m['target_value']) == t['FinishValue']
            assert x['GuideID'] == c['GuideID'] == t['JumpType'] == int(m['guide_entry'])
            assert json.loads(m['reward']) == t['Reward']
            rewards = [(r['Id'],r['Num']) for r in t['Reward']]
            assert not any(items[k]['AutoUse'] for k,_ in rewards)
            assert x['Rewards'] == ','.join('{%d,%d}' % pair for pair in rewards)
            assert [(r['Id'],r['Num']) for r in c['Rewards']] == rewards
            node, seen = t['JumpType'], set()
            while node > 0:
                assert node not in seen
                seen.add(node)
                s, a, b = guides[node], xg[node], cg[str(node)]
                for key in ('NextID','NeedSave','GroupID'):
                    assert s[key] == a[key] == b[key]
                assert s['FNextID'] == a['FailureNextID'] == b['FailureNextID']
                assert a['ActionExpression'] == b['ActionExpression']
                assert a['SourceGuideType'] == s['GuideType']['value'] == b['SourceGuideType']
                node = s['NextID']
    assert not any(x['TaskId'] in order for x in source('taskunlock'))
    assert all(str(i) in ct and i in xt for i in chapters[41])
    print('verified=145 boundary=40 next=0 chapter41=retained')


def snapshot(record):
    path = Path(record['path'])
    assert BASE in path.parents and checksum(path) == record['sha256']
    data = read(path)
    t = json.loads(data['task.taskcollectionentity.chapterid'])
    v = json.loads(data['home.homeentity.village'])
    rows = {x['id']:x for x in t['tasks']}
    assert len(t['tasks']) == len(rows)
    assert len(set(v['receipts'])) == len(v['receipts']) and record['receipts'] == v['receipts']
    return rows, v


def receipts(runs, ids):
    found = {}
    for run in runs:
        records = [json.loads(l) for l in (run/'transactions.jsonl').read_bytes().splitlines()]
        for before, after in zip(records, records[1:]):
            assert before['sha256'] == after['parent']
            additions = set(after['receipts']) - set(before['receipts'])
            for i in additions.intersection(ids):
                assert i not in found and additions == {i}, (i,additions)
                ta, a = snapshot(before)
                tb, b = snapshot(after)
                assert ta[i]['status'] == 1 and tb[i]['status'] == 2
                assert ta[i]['progress'] == tb[i]['progress'] == tasks[i]['FinishValue']
                assert set(a['receipts']) | {i} == set(b['receipts'])
                reward = []
                for r in tasks[i]['Reward']:
                    k = str(r['Id'])
                    start, end = a['items'].get(k,0), b['items'].get(k,0)
                    assert end - start == r['Num'], (i,k,start,end,r)
                    reward.append(f'{k}={start}+{r["Num"]}={end}')
                found[i] = [i, run.parent.name, run.name, Path(before['path']).stem, Path(after['path']).stem,
                            ta[i]['progress'], ' '.join(reward), before['sha256'], after['sha256']]
    print('verified adjacent claims',len(found),'of',len(ids))
    return found


def save(name, found):
    with (HERE/name).open('w',newline='',encoding='utf-8') as out:
        writer = csv.writer(out,lineterminator='\n')
        writer.writerow(('task','case','run','pending','claimed','progress','reward','before_sha256','after_sha256'))
        writer.writerows(found[i] for i in order if i in found)


if __name__ == '__main__':
    if sys.argv[1:] == ['--history']:
        names = ['Manor-R1','Manor-R2','Mystic-Preflight',*[f'Mystic-Preflight{i}' for i in range(2,6)],
                 'Mystic-Entry','Campaign-R2Main','Plunder-MainCheck',*[f'Plunder-R{i}Main' for i in range(1,6)]]
        history = []
        for name in names:
            run, = (BASE/name).glob('*/transactions.jsonl')
            history.append(run.parent)
        old = receipts(history, order[:78])
        assert set(old) == set(order[:78])
        save('history.csv',old)
    else:
        check_tables()
        if len(sys.argv)>2:
            assert sys.argv[1] in ('R1','R2','R3')
            new = receipts([BASE/run for run in sys.argv[2:]],order[78:])
            save(sys.argv[1]+'-claims.csv',new)
