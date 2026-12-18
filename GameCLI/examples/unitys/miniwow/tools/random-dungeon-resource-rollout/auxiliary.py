"""Stage original 30002 clips and source-sized random portraits for Unity import."""
import csv,json,hashlib,sys
from pathlib import Path
from PIL import Image
import UnityPy
here=Path(__file__).resolve().parent
root=here.parents[1]
work=root/'client/Library/GameCLI/MW073'
directory=work/'auxiliary'
directory.mkdir(exist_ok=True)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
records=[]
bundle,=(root/'client/Library/GameCLI/Continuous/cache106').glob('assets_data_audios_sound_*.bundle')
assert hashlib.md5(bundle.read_bytes()).hexdigest()==bundle.stem.rsplit('_',1)[1]
audio={obj.path_id:obj for obj in UnityPy.load(str(bundle)).objects if obj.type.name=='AudioClip'}
for r in csv.DictReader((here/'resources.csv').open(encoding='utf-8-sig')):
    if r['kind']=='audio':
        obj=audio[int(r['pathIDs'])]
        assert obj.peek_name().lower()==r['name'].lower()
        wav,=obj.read().samples.values()
        import imageio_ffmpeg,subprocess
        if wav[4:8]==b"ftyp":
            raw=directory/(r["name"]+".m4a")
            raw.write_bytes(wav)
            target=raw.with_suffix(".wav")
            subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),"-v","error","-i",str(raw),"-c:a","pcm_s16le","-f","wav","-y",str(target)],check=True)
            wav=target.read_bytes()
        assert wav[:4]==b"RIFF" and wav[8:12]==b"WAVE"
        path=directory/(r['name']+'.wav')
        path.write_bytes(wav)
        folder='Sounds'
    elif r['kind']=='portrait':
        name=r['name'].split('/')[-1]
        original=root/'extracted-resources/fairygui/CharacterIcon/MonsterHead'/(name+'.png')
        info=json.loads(original.with_suffix('.json').read_bytes())
        sprite=info['sprite']
        assert r['item'].endswith(sprite['item_id']) and info['crop_orientation']=='upright',name
        image=Image.new('RGBA',sprite['original_size'])
        with Image.open(original) as crop:
            image.alpha_composite(crop.convert('RGBA'),tuple(sprite['offset']))
        path=directory/original.name
        image.save(path)
        folder='Images'
    else:continue
    dest='Assets/Data/Widgets/Battle/'+folder+'/'+path.name
    records.append(dict(source=str(path),destination=dest,sha256=sha(path),kind=r['kind']))
assert len(records)==127
(work/'auxiliary.json').write_text(json.dumps(records,indent=2))


