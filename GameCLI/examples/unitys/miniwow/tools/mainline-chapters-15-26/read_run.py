"""Summarize immutable route055 checkpoints. No Unity, CLI or preference writes."""
import argparse
from collections import Counter
from pathlib import Path
import csv
import hashlib
import json

here = Path(__file__).resolve().parent
root = here.parents[1]
base = root / 'client/Library/GameCLI/Continuous'
parser = argparse.ArgumentParser()
parser.add_argument('run', type=Path, help='One sealed run directory, relative to Continuous or absolute')
args = parser.parse_args()
run = (base / args.run).resolve(strict=True)
name = run.relative_to(base.resolve()).as_posix()
if len(run.relative_to(base.resolve()).parts) != 2 or not run.parent.name.startswith('MW055-'):
    raise ValueError('Expected Continuous/MW055-<case>/<run>')


def read(path):
    return json.loads(path.read_bytes())


def verify(path, expected):
    digest = hashlib.sha256()
    with path.open('rb') as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b''):
            digest.update(block)
    if digest.hexdigest() != expected:
        raise ValueError(f'Hash differs: {path}')


def checked(path):
    local = (root / path).resolve(strict=True)
    local.relative_to(base.resolve())
    return local


clips = []
for index in sorted(run.glob('recordings-*/video-index.json')):
    for clip in read(index)['clips']:
        video = checked(clip['video'])
        video.relative_to(run)
        verify(video, clip['sha256'])
        pts_path = video.with_name('video-timestamps.tsv')
        verify(pts_path, clip['ptsSha256'])
        pts = [float(line.split()[0]) for line in pts_path.read_text().splitlines() if line.strip()]
        clips.append((clip, video.relative_to(run).as_posix(), pts))


def nearest(stamp):
    for clip, path, pts in clips:
        if clip['first'] <= stamp <= clip['last']:
            local = stamp - clip['origin']
            frame = min(pts, key=lambda moment: abs(moment - local))
            return f'{path} PTS {frame:.6f} Δ{frame-local:+.3f}s'
    return '未覆盖'


source = read(run / 'source.json')
records = [json.loads(line) for line in (run / 'transactions.jsonl').read_text(encoding='utf-8-sig').splitlines() if line.strip()]
if not records:
    raise ValueError('No captured checkpoints')
positions = [(n, pos, task) for row in json.loads((root / 'research/config-study/tables/tbchaptertask.json').read_bytes())
             if 15 <= (n := row['ID']) <= 26 for pos, task in enumerate(row['TaskId'], 1)]
observations = {task: [] for n, pos, task in positions}
prev = None
for entry in [source, *records]:
    path = checked(entry['path'])
    if prev is not None and (entry['parent'] != prev or path.parent != run / 'checkpoints'):
        raise ValueError(f'Checkpoint lineage differs at {path.name}')
    verify(path, entry['sha256'])
    prev = entry['sha256']
    raw = read(path)
    chapter = json.loads(raw['task.taskcollectionentity.chapterid'])
    village = json.loads(raw['home.homeentity.village'])
    by_id = {r['id']: r for r in chapter['tasks']}
    if len(by_id) != len(chapter['tasks']):
        raise ValueError(f'Duplicate task at {path.name}')
    paid = Counter(village['receipts'])
    label = '输入' if entry is source else f"{path.stem} {entry['label']}"
    if entry is not source and (entry['chapter'] != chapter['chapterId'] or entry['receipts'] != village['receipts']):
        raise ValueError(f'Journal differs at {label}')
    pts = '' if entry is source else nearest(entry['unix'])
    for task, chain in observations.items():
        row = by_id.get(task)
        status = row['status'] if row else -1
        if paid[task] != int(status == 2) or (chain and chain[-1][0] == 2 and status != 2):
            raise ValueError(f'Receipt conflict for {task} at {label}')
        progress = row['progress'] if row else 0
        state = {-1:'未派发', 0:'进行', 1:'待领', 2:'已领'}[status]
        chain.append((status, f'{state}({progress})', paid[task], label, pts))

rows = []
for n, pos, task in positions:
    chain = observations[task]
    first = next((a[3] for a in chain if a[0] >= 0), '')
    received = next((idx for idx, a in enumerate(chain) if a[0] == 2), None)
    changes = [f'{a[3]} {a[1]}' for idx, a in enumerate(chain) if not idx or chain[idx-1][1] != a[1]]
    rows.append(dict(章=n, 位置=pos, 任务=task, 首见=first, 状态与进度=' → '.join(changes),
                     输入收据=chain[0][2], 末档收据=chain[-1][2], 本次实领增量=chain[-1][2]-chain[0][2],
                     领前检查点原片=chain[received-1][4] if received else '',
                     领后检查点原片=chain[received][4] if received else '',
                     最终状态=chain[-1][1], 运行=name, 输入SHA256=source['sha256'], 末档SHA256=prev))
output = here / 'matrix' / f'{run.parent.name}-{run.name}.csv'
with output.open('w', newline='', encoding='utf-8-sig') as file:
    writer = csv.DictWriter(file, fieldnames=rows[0].keys())
    writer.writeheader()
    writer.writerows(rows)
print(output.name, len(records), 'checkpoints,', len(clips), 'clips, newly claimed:',
      [row['任务'] for row in rows if row['本次实领增量']])
