from pathlib import Path
import subprocess,os,json,hashlib,sys,collections
repo=Path.cwd()
client=repo/'examples/unitys/miniwow/client'
out=Path(__file__).parent/sys.argv[1]
out.mkdir()
exe=repo/'clis/code-verify/bin/Release/net8.0/CodeVerify.dll'
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
assert sha(exe.with_name('rules.json'))==sha(repo/'clis/code-verify/rules.json')
runtime=[]; naming=[]; editor=[]; excluded=[]
for p in sorted((client/'Assets').rglob('*')):
 if p.is_dir() or p.suffix=='.meta': continue
 name=p.relative_to(client).as_posix()
 if any(part.lower() in ('plugins','thirdparty','third party','textmesh pro','textmeshpro') for part in p.parts) or name.startswith(('Assets/Scripts/Config/','Assets/Data/Jsons/Excels/')):
  excluded.append(name);continue
 source=p.read_text('utf-8-sig') if p.suffix=='.cs' else ''
 data={'path':name,'content':source}
 naming.append(data)
 if source and name.startswith('Assets/Scripts/'):runtime.append(data)
 if source and name.startswith('Assets/Editor/') and (any(k in p.stem for k in ('EquipmentPurchaseSetup','HeroEquipmentSetup','HeroPageSetup','Forge','MarketSetup','ShopResourcesSetup'))):editor.append(data)
record={'tool':str(exe),'toolSHA256':sha(exe),'policySHA256':sha(exe.with_name('rules.json')),'excluded':excluded}
for mode,files in [('code',runtime),('architecture',runtime),('naming',naming),('editor',editor)]:
 data=json.dumps(dict(files=files,mode=mode))
 p=subprocess.run(['dotnet',str(exe)],input=data.encode(),capture_output=True,env={**os.environ,'DOTNET_ROLL_FORWARD':'Major'})
 (out/(mode+'.json')).write_bytes(p.stdout);(out/(mode+'.stderr')).write_bytes(p.stderr)
 assert p.returncode==0,p.stderr
 issues=json.loads(p.stdout)['issues']
 summary=dict(collections.Counter(x['severity'] for x in issues))
 record[mode]={'exit':p.returncode,'files':len(files),'issues':summary,'source':{f['path']:hashlib.sha256(f['content'].encode()).hexdigest() for f in files}}
 print(mode,len(files),summary)
 if mode in ('code','architecture'):
  for i in issues:
   if i['severity']=='error':print(i['file'].split('/')[-1], i['line'],i['rule'],i['message'][:70])
(out/'checks.json').write_text(json.dumps(record,indent=1))
