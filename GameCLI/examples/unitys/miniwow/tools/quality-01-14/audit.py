"""Offline provenance and serialized UI inventory. No editor calls."""
from pathlib import Path
import csv, re, sys, hashlib, collections
HERE=Path(__file__).resolve().parent
PRODUCT=HERE.parents[1]
OLD=HERE.parent/'continuous-01-14'
BASE=PRODUCT/'client/Library/GameCLI'
sys.path.insert(0,str(OLD))
from report import checked_restore,read,digest
def rows(name):
    return list(csv.DictReader((OLD/'results'/name).open(encoding='utf-8-sig')))
def save(name,data):
    with (HERE/name).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=data[0])
        w.writeheader()
        w.writerows(data)
for row in rows('closure-runs.csv'):
    run=BASE/'Continuous'/row['mode']/row['run']
    checked_restore(run)
    assert [digest(p) for p in run.rglob('*.mp4')]==[row['mp4']]
for run in (BASE/'Continuous/natural').iterdir():
    checked_restore(run)
matrix=rows('delivery-96.csv')
assert len(set(x['任务'] for x in matrix))==96
result=[]
for r in matrix:
    src=r['自然依据'].removeprefix('原链 ') if r['自然状态']=='已领' else ''
    if src:
        p=BASE/src
    else:
        p=BASE/'Continuous'/r['辅助流程新增'].split()[0]
        p=p.parent/'checkpoints'/p.name
    result.append(dict(id=r['任务'],condition=r['条件'],consumer=r['消费者'],natural=r['自然状态'],file=p.relative_to(BASE).as_posix(),
        sha256=digest(p) if p.is_file() else '待定位',reward=r['自然奖励回执'] if src else r['辅助奖励实差'],gap=r['上批缺口'],
        reuse='仅历史业务，活动及交易需分支复验' if re.search('装备|交易|签到|试炼|每日|礼包|招募|副本',r['说明']+r['消费者']) else '仅历史业务，画面另核'))
save('tasks.csv',result)
print(collections.Counter(x['sha256']=='待定位' for x in result))
assets=PRODUCT/'client/Assets'
stats=[]
for p in sorted(assets.rglob('UI*.prefab')):
    s=p.read_text(encoding='utf-8-sig')
    stats.append(dict(widget=p.stem,path=p.relative_to(assets).as_posix(),sha256=digest(p),rays=s.count('m_RaycastTarget: 1'),
        sliced=s.count('m_Type: 1\n'),noSprite=s.count('m_Sprite: {fileID: 0}'),overflow=s.count('m_HorizontalOverflow: 1'),
        smallFonts=len(re.findall(r'm_FontSize: (?:[1-9]|1[0-5])\n',s)),masks=s.count('m_Maskable: 1'),zeroSize=s.count('m_SizeDelta: {x: 0, y: 0}')))
save('static.csv',stats)
print(len(stats))

