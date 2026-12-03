"""Compare sealed manifests and make explicitly derived review images only."""
from pathlib import Path
from PIL import Image
import hashlib,json,zipfile,re
BASE=Path(__file__).resolve().parent;ROOT=BASE.parents[4]
def load(p):return json.loads(p.read_text(encoding='utf8'))
z=zipfile.ZipFile(BASE/'frozen-reviewed-sources.zip')
new=json.loads(z.read('tools/first-battle/fidelity/exact/CANDIDATE-native-final15.json'));new={r['path']:r['sha256'] for r in new['files']}
# Historical final14 manifest is immutable; do not inspect later live source contents.
old=load(ROOT/'tools/first-battle/fidelity/exact/CANDIDATE-native-final14.json');old={r['path']:r['sha256'] for r in old['files']}
selected=[]
for path,value in new.items():
    if any(s in path for s in ['BattlePassageView','UIBattleEntry.prefab','FightReport.cs','BattleEntryEntity.cs','TaskCollectionEntity.cs','TaskEntity.cs','TaskSystem.cs','HomeVillageEntity.cs','FightRuntime.cs','UIFight.prefab','UIFight.cs','BattleNumber','BattleBitmapText']):
        selected.append({'path':path,'final14':old.get(path),'final15':value,'unchanged':old.get(path)==value})
(BASE/'carryover-dependencies.json').write_text(json.dumps(selected,indent=2)+'\n',encoding='utf8')
name='client/Assets/Data/Widgets/BattleEntry/UIFight.prefab'
old13=zipfile.ZipFile(BASE.parent/'independent-final13-native-numbers/frozen-reviewed-sources.zip')
old_bytes=old13.read(name);assert hashlib.sha256(old_bytes).hexdigest()==old[name]
def sections(text):
    parts=re.split(r'(?m)^--- !u!(\d+) &(-?\d+)\r?\n',text.replace('\r\n','\n'))
    return {parts[i+1]:(int(parts[i]),parts[i+2]) for i in range(1,len(parts),3)}
before=sections(old_bytes.decode());after=sections(z.read(name).decode());rects=[];graphics=[];changed=[]
for identity,(kind,text) in before.items():
    if kind==224:
        normalized=lambda value:re.sub(r'(?m)^  m_Children:(?: \[\])?\n(?:  - \{fileID: -?\d+\}\n)*','',value)
        rects.append(identity)
        if identity not in after or normalized(text)!=normalized(after[identity][1]):changed.append(identity)
    if kind==114 and ('  m_Color:'in text or '  m_FontData:'in text):
        assert identity in after and text==after[identity][1],identity
        graphics.append(identity)
assert not changed,changed
(BASE/'existing-ui-geometry.json').write_text(json.dumps({'oldUIFightMatchesFinal14Manifest':True,'existingRectTransforms':len(rects),'changedExistingGeometry':changed,'identicalExistingGraphics':len(graphics)},indent=2)+'\n',encoding='utf8')
derivatives=[]
for case in ['strong','boundary','boss-window']:
    for path in (BASE/case).glob('independent-final15-*-frame-*.png'):
        if path.stem.endswith('-derived720'):continue
        image=Image.open(path);assert image.size==(1080,2400)
        out=path.with_name(path.stem+'-derived720.png');image.resize((720,1600),Image.Resampling.BILINEAR).save(out)
        derivatives.append({'original':path.relative_to(BASE).as_posix(),'originalSha256':hashlib.sha256(path.read_bytes()).hexdigest(),'derived':out.relative_to(BASE).as_posix(),'derivation':'Pillow bilinear1080x2400->720x1600; original unchanged'})
(BASE/'title-image-derivatives.json').write_text(json.dumps(derivatives,indent=2)+'\n',encoding='utf8')
for name in ['strong-attempt1','strong-attempt2']:
    case=BASE/name;lines=(case/'timestamps.tsv').read_text(encoding='utf8').splitlines()
    (case/'summary.json').write_text(json.dumps({'rawFrames':len(lines),'duration':float(lines[-1].split('\t')[0]),'rawZipSha256':hashlib.sha256((case/'original-frames.zip').read_bytes()).hexdigest(),'status':'retained tools-observer failure; not canonical console/font evidence'},indent=2)+'\n',encoding='utf8')
print(json.dumps({'selectedDependencies':len(selected),'changed':[r['path'] for r in selected if not r['unchanged']],'derivedTitleImages':len(derivatives)}))
