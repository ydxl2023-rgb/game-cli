"""Install the 27→28 boundary only after the original stage prerequisites are present."""
import argparse
import csv
import datetime
import json
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root/'tools/explore-system/configuration'))
from prepare_regions import read_sheet, read_source, apply_plan, encode

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--open', action='store_true', help='Integration owner only. Preview and write via UnityCLI.')
parser.add_argument('--verify', action='store_true', help='Require the new boundary in Excel and installed bytes.')
args = parser.parse_args()
assert __debug__
chapters = {r['ID']: r['TaskId'] for r in read_source('tbchaptertask')}
assert chapters[26][-1] == 62610
assert chapters[27] == list(range(62701, 62709))
assert chapters[28] == list(range(62801, 62816))
opened = {27: chapters[27], 28: chapters[28][:10]}
tasks = {r['TaskID']: r for r in read_source('tbtask')}
guides = {r['ID']: r for r in read_source('tbguidetask')}
features = {r['ID']['value']: r for r in read_source('tbfeatureunlock')}
gate, = features[1074]['UnlockNeedCondition']
assert gate['Type']['name'] == 'ChapterTask' and gate['Value'] == 62701 and not features[1074]['ShowPopup']
with (root/'tools/development-tasks/chapter-task-capabilities.csv').open(encoding='utf-8-sig') as f:
    matrix = {int(r['task_id']):r for r in csv.DictReader(f)}

def config(name):
    return json.loads((root/f'client/Assets/Data/Jsons/Excels/{name}Config.bytes').read_bytes())['data']

def read_chapters():
    return {r['ID']:r for r in read_sheet('propTask.xlsx', 'TaskChapter')}

installed = config('Task')
installed_guides = config('TaskGuide')
rows = []
for chapter, order in opened.items():
    for pos, identity in enumerate(order, 1):
        t = tasks[identity]
        m = matrix[identity]
        c = installed[str(identity)]
        shape = t['FinishConditionValues']
        params = [shape.get(f'Param{i}',0) for i in range(1,4)]
        assert (int(m['chapter']), int(m['position'])) == (chapter,pos)
        assert m['description'] == t['TaskDescription'] and json.loads(m['parameters']) == shape
        assert m['condition'] == t['FinishConditionType']['name']
        assert c['SourceConditionType'] == t['FinishConditionType']['value']
        assert params == [c['Param1'], c['Param2'], c['Param3']]
        assert int(m['target_value']) == t['FinishValue'] == c['FinishValue']
        assert int(m['guide_entry']) == t['JumpType'] == c['GuideID']
        assert json.loads(m['reward']) == t['Reward']
        assert [(r['Id'],r['Num']) for r in c['Rewards']] == [(r['Id'],r['Num']) for r in t['Reward']]
        node = c['GuideID']
        chain = []
        while node > 0:
            assert node not in chain
            chain.append(node)
            original = guides[node]
            actual = installed_guides[str(node)]
            assert original['NextID'] == actual['NextID'] and original['FNextID'] == actual['FailureNextID']
            node = original['NextID']
        if chapter == 27 and pos <= 2:
            continue
        rows.append([chapter,pos,identity,m['description'],m['condition'],shape['$type'].split('.')[-1],*params,
                     c['FinishValue'],' '.join(map(str, chain)), ' '.join(f"{r['Id']}x{r['Num']}" for r in c['Rewards'])])
assert len(rows) == 16 and rows[-1][-2] == '1059001 1059002 1059003 1059004 1059005 1059006'
assert not any(t['TaskId'] in {r[2] for r in rows} for t in read_source('tbtaskunlock'))
before = read_chapters()
assert before[26]['TaskIDs'] == encode(chapters[26]) and before[26]['NextChapterID'] == 27
assert before[28]['NextChapterID'] == 0
assert (before[27]['TaskIDs'],before[27]['NextChapterID'],before[28]['TaskIDs']) in {
    (encode(chapters[27][:2]),0,encode(chapters[28])),
    (encode(chapters[27][:2]),0,encode(opened[28])),
    (encode(opened[27]),0,encode(opened[28])),
    (encode(opened[27]),28,encode(opened[28])),
}
with Path(__file__).with_name('conditions.csv').open('w', encoding='utf-8-sig',newline='') as f:
    csv.writer(f,lineterminator='\n').writerows([['chapter','position','task','description','condition','shape',
                                                 'p1','p2','p3','target','guideChain','rewards'],*rows])
plan = dict(sheets=[dict(file='propTask.xlsx', sheet='TaskChapter', fields=[],
                        rows=[dict(ID=28,TaskIDs=opened[28]),dict(ID=27,TaskIDs=opened[27],NextChapterID=28)])])
release = root/'tools/task-config/chapter-release.json'
if args.open:
    entries = read_sheet('propRecruit.xlsx', 'BattleEntry')
    assert [r['ID'] for r in entries if r['AreaID']==3 and r['Mode']==0] == list(range(103001,103007))
    out = root/'client/Library/GameCLI/LakeExpansion/chapter'/datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    out.mkdir(parents=True)
    apply_plan(plan,out)
    print(out)
if args.open or args.verify:
    actual = read_chapters()
    for chapter, order in opened.items():
        assert actual[chapter]['TaskIDs'] == encode(order)
        assert actual[chapter]['NextChapterID'] == (28 if chapter==27 else 0)
        if args.verify:
            loaded = config('TaskChapter')[str(chapter)]
            assert loaded['TaskIDs'] == order and loaded['NextChapterID'] == actual[chapter]['NextChapterID']
    assert all(str(i) in installed for i in chapters[28][10:])
    terminal = dict(chapter=28, count=len(opened[28]))
    if args.open:
        release.write_text(json.dumps(terminal, indent=2)+'\n', encoding='utf8')
    assert json.loads(release.read_bytes()) == terminal
print('Compared',len(rows),'source positions. Requested boundary',opened,'deferred',chapters[28][10:])

