"""Source comparison, native authoring inputs and independent serialized readback for battle sound reactions."""
import hashlib,json,sys,re,subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[2]
client=root/'client'
work=client/'Library/GameCLI/MW073'
def table(n):
    return json.loads((root/f'research/config-study/tables/tb{n}.json').read_bytes())
def guid(p):
    return re.search(r'^guid: (\w+)',Path(str(p)+'.meta').read_text(),re.M)[1]
def digest(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()
profiles=[]
for owner in ['hero','monster']:
    ids={row['SoundID'] for row in table(owner)}
    sounds={row['ID']:row for row in table(owner+'sound')}
    profiles.extend(sounds[i] for i in sorted(ids))
groups={}
volumes=set()
for field,kind in [('blockSounds','Block'),('missSounds','Miss'),('missSounds','Evade'),('criticalSounds','Crit')]:
    for profile in profiles:
        values=profile[kind+'Sound']
        assert values and groups.setdefault(field,values)==values
        volumes.add(profile[kind+'Volume'])
volume,=volumes
assert volume==0.5
clips={k:client/'Assets/Data/Widgets/Battle/Sounds'/(k+'.wav') for g in groups.values() for k in g}
assert len(clips)==6
script=guid(client/'Assets/Scripts/Systems/Battle/BattleLaneEffects.cs')
rooms=sorted(subprocess.check_output(['rg','-l',script,'Assets','-g','*.prefab','-g','*.unity'],cwd=client).decode().replace('\\','/').splitlines())
assert len(rooms)==41 and all(r.endswith('.prefab') for r in rooms)
plan=dict(groups=groups,volume=volume,rooms=rooms)
if '--prepare' in sys.argv:
    (work/'reactions.json').write_text(json.dumps(plan,indent=2))
    (work/'before-audio.json').write_text(json.dumps({r:[guid(client/r),digest(client/r)] for r in rooms},indent=2))
else:
    assert plan==json.loads((work/'reactions.json').read_bytes())
    original=json.loads((work/'before-audio.json').read_bytes())
    for r in rooms:
        path=client/r
        assert guid(path)==original[r][0]
        body,=[s for s in path.read_text(encoding='utf8').split('--- !u!') if script in s]
        assert '  reactionVolume: 0.5\n' in body and re.search(r'battleAudio: {fileID: -?[1-9]',body)
        for field,names in groups.items():
            rows=re.search('  '+field+r':\n((?:  - [^\n]+\n)+)',body)[1]
            assert re.findall(r'guid: (\w+)',rows)==[guid(clips[k]) for k in names],r
    print('native references OK')
print(len(rooms),len(profiles),groups,volume)
