import json,hashlib,pathlib,subprocess,os,openpyxl,sys
P=pathlib.Path
here=P('tools/idle-production/independent/standards')
candidate=here.parents[1]/(sys.argv[1]+'.json')
sha=lambda f:hashlib.sha256(P(f).read_bytes()).hexdigest()
o={'candidate':sha(candidate)}
files=json.loads(candidate.read_bytes())['hashes']
o.update(count=len(files),mismatch=[p for p,h in files.items() if not P(p).exists() or sha(p)!=h])
for key in ['code','architecture']:
 path=P('client/Library/GameCLI/IdleProduction')/(key+'-'+sys.argv[1]+'.txt')
 doc=json.loads(path.read_text(encoding='utf-8-sig'))
 bad=[entry['path'] for entry in doc['sources'] if sha(P('client')/entry['path'])!=entry['sha256']]
 o[key]=dict(path=str(path),sha256=sha(path),passed=doc['passed'],issues=len(doc['issues']),project=doc['projectId'],sourceCount=len(doc['sources']),mismatchedSources=bad,limitations=doc['limitations'])
payload=[dict(path=e['path'],content=(P('client')/e['path']).read_bytes().decode('utf8')) for e in doc['sources']]
binary=P('../../../clis/code-verify/bin/Release/net8.0/CodeVerify.dll')
assert sha(binary.with_name('rules.json'))==sha('../../../clis/code-verify/rules.json')
o['analyzer']=sha(binary)
for mode in [None,'architecture']:
 r=subprocess.run(['dotnet',str(binary)],input=json.dumps(dict(files=payload,mode=mode)).encode(),capture_output=True,env=dict(os.environ,DOTNET_ROLL_FORWARD='Major'))
 out=here/(sys.argv[1]+'-'+(mode or 'code')+'.json')
 out.write_bytes(r.stdout)
 assert r.returncode==0,r.stderr
 report=json.loads(r.stdout)
 o[mode or 'code']['offlineIssues']=len(report['issues'])
def table(name):
 return json.loads(P(f'research/config-study/tables/tb{name}.json').read_bytes())
def output(name):
 return json.loads(P(f'client/Assets/Data/Jsons/Excels/{name}Config.bytes').read_bytes())['data']
w=openpyxl.load_workbook('config/propVillage.xlsx',read_only=True)
rows=list(w['IdleProduction'].values)[3:]
fixed=output('BattleEntry')
idle=output('IdleProduction')
language=output('Language')
assert len(idle)==len(rows)==len(table('idleproduction'))==90
for i,(entry,row) in enumerate(zip(table('idleproduction'),rows),1):
 item,=entry['Production']
 assert row==(entry['ID'],i,item['Id'],item['Num'],entry['UpTxt'] or None)
 data=idle[str(entry['ID'])]
 assert (data['ID'],data['SourceOrder'],data['ItemID'],data['Hourly'],language.get(data['UpTxt']))==row
assert list(w['IdleSetting'].values)[3:]==[(1048,60212,10,57600)]
assert output('IdleSetting')['1048']==dict(ID=1048,RequiredTaskID=60212,MinSeconds=10,MaxSeconds=57600)
common=output('CommonText')
texts=list(openpyxl.load_workbook('config/propCommonText.xlsx',read_only=True).active.values)[3:]
o['textMismatch']=[a for a,k,t in texts if a and a.startswith('TEXT_IDLE_') and language[common[str(k)]['Context']]!=t]
o['sourceRows']=len(rows)
o['battleEntriesPresent']=len(set(fixed)&set(idle))
assets=json.loads((here.parents[1]/'widgets.json').read_bytes())['images']
o['imageCount']=len(assets)
o['imageMismatch']=[id for id,v in assets.items() if not sha(v['source'])==sha(P('client')/v['path'])==v['sha256']]
(here/(sys.argv[1]+'-audit.json')).write_text(json.dumps(o,ensure_ascii=False,indent=2),encoding='utf8')
for k,v in o.items():
 if k in ('code','architecture'): print(k,v['passed'],v['issues'],v['offlineIssues'],v['sourceCount'],len(v['mismatchedSources']))
 else: print(k,v)
