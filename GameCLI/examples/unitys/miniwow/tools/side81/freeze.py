"""Freeze product changes alone, leaving unrelated town assets and shared files untouched."""
import hashlib,pathlib,json,subprocess,sys
root=pathlib.Path.cwd()
p=pathlib.Path
names=subprocess.check_output(['git','ls-files','--modified','--others','--exclude-standard','-z','--','client/Assets/Scripts','client/Assets/Editor','client/Assets/Data/Widgets']).decode().strip('\0').split('\0')
names=[n for n in names if n not in ('client/Assets/Editor/SideBundleCheck.cs','client/Assets/Editor/SideBundleCheck.cs.meta')]
def digest(path):return hashlib.sha256(path.read_bytes()).hexdigest()
files={name:digest(p(name)) for name in sorted(set(names))}
for k in ('Task','TaskUnlock','TaskGuide','TaskChapter','TaskSetting','ShopGoods','BlacksmithEnhance','RelicPool'):
 f=p('client/Assets/Data/Jsons/Excels')/(k+'Config.bytes')
 files[f.as_posix()]=digest(f)
data=dict(head=subprocess.check_output(['git','rev-parse','HEAD']).decode().strip(),files=files)
fingerprint=hashlib.sha256(json.dumps(data,sort_keys=True).encode()).hexdigest()
data['candidate']=fingerprint
out=p(__file__).parent/(sys.argv[1]+'.json')
if out.exists():assert json.loads(out.read_bytes())==data
else:out.write_text(json.dumps(data,indent=2))
print(out,len(files),fingerprint)
