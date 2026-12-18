"""Stage MW-071 original voice clips and independently check native references after import."""
import csv, hashlib, json, subprocess, sys, wave
from pathlib import Path
import imageio_ffmpeg, UnityPy

out = Path(__file__).resolve().parent
root = out.parents[1]
client = root/'client'
work = client/'Library/GameCLI/HeroRollout'
stage = work/'voices'
stage.mkdir(exist_ok=True)
def read(path):
    return json.loads(path.read_bytes())

def table(name):
    return {r['ID']:r for r in read(root/f'research/config-study/tables/tb{name}.json')}

def config(name):
    return read(client/f'Assets/Data/Jsons/Excels/{name}Config.bytes')['data']

def sha(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()

assert __debug__
heroes, sounds = table('hero'), table('herosound')
home = config('VillageSetting')['1']
owners = {r['ID']:r['ActorID'] for r in config('RecruitHero').values() if r['ActorID']}
owners[home['HeroID']] = home['ActorID']
assert set(owners)==set(heroes) and len(set(owners.values()))==57
groups = dict(heroDeathSounds=['death'],heroFleeSounds=['flee'])
actors = []
keys = {'death','flee'}
for hero,row in sorted(heroes.items()):
    sound = sounds[row['SoundID']]
    assert sound['DieVolume']==sound['FleeVolume']==0.5
    if sound['DieSound'] or sound['FleeSound']:
        assert sound['DieSound']==groups['heroDeathSounds'] and sound['FleeSound']==groups['heroFleeSounds']
    keys.update(sound['ClickSound'])
    actors.append(dict(hero=hero,actor=owners[hero],profile=sound['ID'],combat=bool(sound['DieSound']),clips=sound['ClickSound']))
rows = {r['key']:r for r in csv.DictReader((out/'skill-resources.csv').open(encoding='utf-8-sig')) if r['status']=='missing-dispatch'}
assert set(rows)==keys and len(keys)==22
bundle, = {root/r['source'] for r in rows.values()}
assert {sha(bundle)}=={r['sourceSHA256'] for r in rows.values()}
rooms = read(work.parent/'MW073/reactions.json')['rooms']
assert len(set(rooms))==len(rooms)==41
files = {}
for obj in UnityPy.load(str(bundle)).objects:
    if obj.type.name!='AudioClip':
        continue
    clip = obj.read()
    key = clip.m_Name
    if key not in keys:
        continue
    encoded, = clip.samples.values()
    file = stage/(key+'.wav')
    media = stage/(key+'.m4a')
    media.write_bytes(encoded)
    pcm = subprocess.check_output([imageio_ffmpeg.get_ffmpeg_exe(),'-loglevel','error','-xerror','-i',str(media),'-f','s16le','pipe:1'])
    assert pcm and key not in files
    with wave.open(str(file),'wb') as stream:
        stream.setparams((clip.m_Channels,2,clip.m_Frequency,0,'NONE','NONE'))
        stream.writeframes(pcm)
    files[key] = sha(file)
assert set(files)==keys
town = config('Scene')['10002']['Path']
plan = dict(rooms=rooms,volume=0.5,groups=groups,actors=actors,files=files,town=town)
(work/'voices.json').write_text(json.dumps(plan,indent=2))
if '--verify' in sys.argv:
    guid = {}
    for key,digest in files.items():
        asset = client/'Assets/Data/Widgets/Battle/Sounds'/(key+'.wav')
        assert sha(asset)==digest
        guid[key] = Path(str(asset)+'.meta').read_text().split('guid: ')[1][:32]
    assert len(set(guid.values()))==22
    combat = [row['hero'] for row in actors if row['combat']]
    assert len(combat)==50
    for path in rooms:
        raw = (client/path).read_text(encoding='utf-8-sig')
        assert raw.split('  voicedHeroIds: ')[1].splitlines()[0]==b''.join(i.to_bytes(4,'little') for i in combat).hex()
        assert '  reactionVolume: 0.5\n' in raw
        for field,(key,) in groups.items():
            assert 'guid: '+guid[key] in raw.split('  '+field+':\n')[1].splitlines()[0],path
    raw = (client/town).read_text(encoding='utf-8-sig')
    voices = raw.split('  heroVoices:\n')[1].split('  - visual: ')[1:]
    assert len(voices)==len(set(v.splitlines()[0] for v in voices))==57
    assert '  heroAudio: {fileID: 0}' not in raw and '  heroAudio: {fileID: ' in raw
    for entry,row in zip(voices,actors):
        assert not entry.startswith('{fileID: 0}')
        assert [line.split('guid: ')[1][:32] for line in entry.splitlines()[2:6]]==[guid[key] for key in row['clips']]
    (out/'voices-verified.json').write_text(json.dumps(dict(bundleSHA256=sha(bundle),guid=guid,**plan),indent=2))
print(len(files),len(actors),len(rooms))
