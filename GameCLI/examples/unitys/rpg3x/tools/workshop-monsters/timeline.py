"""Build the MonsterWorkshop Attack1/Attack2 entries. Use --write to update the catalog."""
import argparse
import gzip
import json
from pathlib import Path
from textwrap import indent

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
SOURCE = ROOT / 'art/MonsterWorkshop/Monsters'
DATA = ROOT / 'client/Assets/Data'
CATALOG = DATA / 'SkillTimelines/catalog.json'
EXCEL = DATA / 'Jsons/Excels'


def read(path):
    return json.loads(path.read_bytes())


def attacks(unit, skills, ranks):
    name = unit['name']
    path = f'Assets/Data/Monsters/{name}/{name}.OverrideController'
    skill = skills[str(unit['skill'])]
    rank = ranks[str(skill['Attr'] * 100 + 1)]
    # SkillAttackCheckType.Bullet dispatches the FrameEffects projectile at release.
    effects = json.loads(rank['FrameEffects'] or '[]')
    ranged = any(row[0] == 'Bullet' for row in effects)
    with gzip.open(SOURCE / name / (name + '.mesh.json.gz'), 'rt', encoding='utf-8') as f:
        source = json.load(f)

    # The workshop's Blender assets face -Y. Body translation keys use local bone axes.
    forward = source['rig']['Body']['bind'][1][:3]
    info = source['info']
    clips = {clip['name']: clip for clip in info['animations']}
    for state, motion in [('Attack1', 'Attack01'), ('Attack2', 'Attack02')]:
        first, last = clips[motion]['frames']
        poses = source['keys'][motion]
        impact = min(poses, key=lambda pose: sum(v * y for v, y in zip(pose['body'], forward)))
        frame = impact['frame']
        if not first < frame < last or skill['Clip'] not in ('Attack1', 'Attack2'):
            raise ValueError((name, motion, frame, skill['Clip']))
        yield {
            'controllerPath': path, 'animation': state, 'duration': (last - first) / info['fps'],
            'events': [{'time': (frame - first) / info['fps'], 'kind': 0, 'dataId': 1, 'checkType': int(ranged)}],
            'effects': [], 'hitEffects': [], 'sounds': []
        }


def key(skill):
    return skill['controllerPath'], skill['animation']


def generate():
    roster = read(HERE / 'roster.json')
    skills = read(EXCEL / 'SkillConfig.bytes')['data']
    ranks = read(EXCEL / 'SkillAttrConfig.bytes')['data']
    entries = [row for unit in roster for row in attacks(unit, skills, ranks)]
    generated = {key(row): row for row in entries}
    if len(generated) != 2 * len(roster):
        raise ValueError('Duplicate monster controller or attack state.')

    # Preserve unrelated records and their original formatting, including all Boy01 VFX.
    raw = CATALOG.read_bytes().decode('utf-8')
    catalog = json.loads(raw)
    decoder = json.JSONDecoder()
    start = raw.index('[', raw.index('"skills"')) + 1
    newline = '\r\n' if '\r\n' in raw else '\n'
    output = [raw[:start]]
    remaining = dict(generated)
    for item in catalog['skills']:
        pos = raw.index('{', start)
        _, end = decoder.raw_decode(raw, pos)
        code = key(item)
        if code in generated:
            output.append(raw[start:pos] + serialize(remaining.pop(code), newline))
        else:
            output.append(raw[start:end])
        start = end

    output.extend(',' + newline + '    ' + serialize(row, newline) for row in remaining.values())
    output.append(raw[start:])
    content = ''.join(output)
    records = json.loads(content)['skills']
    if {key(row):row for row in records if key(row) in generated} != generated:
        raise ValueError('Timeline mismatch')
    return raw, content, entries


def serialize(row, newline):
    return indent(json.dumps(row, indent=2), '    ').lstrip().replace('\n', newline)


if __name__ == '__main__':
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument('--write', action='store_true')
    options = args.parse_args()
    before, after, rows = generate()
    if before != after:
        if not options.write:
            raise SystemExit('Timelines need updating. Run with --write.')
        CATALOG.write_bytes(after.encode('utf-8'))
    print(f'{len(rows)} timelines, {sum(row["events"][0]["checkType"] for row in rows)} projectile releases.')

