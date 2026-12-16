"""Check exact installed and staged Spine binaries and replay animation names using the product reader."""
import json
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT/'tools/hero-system/completion'))
from prepare_playback_config import exported

WORK = ROOT/'client/Library/GameCLI/ArenaSystem/battle'
REF = ROOT/'tools/multi-party-battle/b'
PROBE = WORK/'spine'
PROBE.mkdir(exist_ok=True)
proj = (REF/'NativeGeometry.csproj').read_text().replace('../../../client/',(ROOT/'client').as_posix()+'/')
(PROBE/'NativeGeometry.csproj').write_text(proj)
manifest = json.loads((WORK/'assets.json').read_bytes())
source = (REF/'NativeGeometry.cs').read_text()
start = source.index('        string[] models')
stop = source.index('            reader.Scale')
source = source[:start]+'''        var records = new List<object>();
        foreach (string prefix in File.ReadAllLines(args[1]))
        {
            string model = Path.GetFileName(prefix);
            string binaryPath = prefix + ".skel.bytes";
            string assetPath = prefix + ".atlas.txt";
            float scale = 0.01f;
            var reader = new SkeletonBinary(new Atlas(assetPath, new LayoutTextureLoader()));
'''+source[stop:]
source = source.replace('tools/multi-party-battle/b/native-bounds.json','bounds.json')
source = source.replace('skeletonDataAssetSha256','atlasSha256')
(PROBE/'NativeGeometry.cs').write_text(source)
paths = {}
for row in manifest['models']:
    folder = Path(row['skeleton']).parent
    prefix = next(parent/folder/folder.name for parent in (ROOT/'client',WORK/'staging/client')
                  if (parent/folder/(folder.name+'.skel.bytes')).exists())
    paths[row['id']] = prefix
(PROBE/'paths.txt').write_text('\n'.join(map(str,paths.values())))
subprocess.run(['dotnet','run','--project',str(PROBE/'NativeGeometry.csproj'),'-c','Release','--',str(PROBE),str(PROBE/'paths.txt')],check=True)
rows = {row['model']:row for row in json.loads((PROBE/'bounds.json').read_bytes())['models']}
links = exported('HeroSkillMap')
models = exported('FightModel')
skills = exported('FightSkill')
plays = exported('FightPlay')
guards = exported('ArenaRobotHero')
enabled = exported('HeroResource')
issues=[]
checks=0
for hero, prefix in paths.items():
    actual = rows[prefix.name]
    assert actual['bounds'][3] > 0, actual
    known = {clip['name'] for clip in actual['clips']}
    stars={v['Star'] for v in guards.values() if v['Hero']==hero}
    if enabled[hero]['BattleReady']:
        stars.update(v['Star'] for v in links.values() if v['HeroID']==hero)
    required = {skills[skill]['PlayID'] for star in stars for skill in links[hero*1000+star]['Skills']}
    required.update((models[hero]['AttackPlayID'], models[hero]['RebirthPlayID']))
    required.discard(0)
    clips={clip for key in required for clip in plays[key]['AnimationClips']}
    clips.update(['run','battle_idle','death','hit','evade'])
    checks+=len(clips)
    if clips-known:
        issues.append((hero,sorted(clips-known)))
print(dict(heroes=len(rows),checks=checks,issues=issues))
assert not issues
