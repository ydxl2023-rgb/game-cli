"""Edit authoritative Excel through UnityCLI and export only the two related config tables."""
import json, shutil, subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[2];run=root/'runs/20261229-tank-threat';run.mkdir(parents=True,exist_ok=True)
backup=run/'configuration-before';backup.mkdir(exist_ok=True)
client=root/'client';cli=client/'Library/UnityCLI/UnityCLI.exe'
for name in ['propAI.xlsx','propBuff.xlsx']:
    if not (backup/name).exists():shutil.copy2(root/'config'/name,backup/name)
for name in ['AIConfig','BuffConfig']:
    if not (backup/(name+'.bytes')).exists():shutil.copy2(client/f'Assets/Data/Jsons/Excels/{name}.bytes',backup/(name+'.bytes'))
def excel(args,label):
    result=subprocess.run([str(cli),'--project',str(client),'--format','json','excel']+args,capture_output=True,text=True,encoding='utf-8',errors='replace')
    data=json.loads(result.stdout);(run/(label+'.json')).write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf-8')
    assert data.get('ok'),data
    return data['data']
ai=json.loads((backup/'AIConfig.bytes').read_text(encoding='utf-8-sig'))
policy=json.loads(ai['data']['10001']['GuardPolicy'])
policy.update(markBuff=30101,markSeconds=8,markIntervalMs=1000,markLeadAttack=100)
args=['set','--file',str(root/'config/propAI.xlsx'),'--key-field','ID','--key','10001','--field','GuardPolicy','--value',json.dumps(policy,separators=(',',':'))]
excel(args+['--dry-run'],'ai-dry-run');excel(args,'ai-write')
buff=dict(ID=30101,NumID=30101,GroupId=30101,Type=2,Quality=1,Cost='',GroupType=0,CombineType=1,Layer=1,MutexId='',Dispels='',Tooltip='',Duration=8,Effects='[]',Icon='',Skin='',AcquireSfx='',VanishSfx='',Version='',MissingFields='Cost,MutexId,Dispels,Tooltip,Icon,Skin,AcquireSfx,VanishSfx,Version')
args=['insert','--file',str(root/'config/propBuff.xlsx'),'--values-json',json.dumps(buff)]
excel(args+['--dry-run'],'buff-dry-run');excel(args,'buff-write')
stage=run/'export-input';stage.mkdir(exist_ok=True)
for p in (root/'config').glob('*.xlsx'):shutil.copy2(p,stage/p.name)
output=run/'export-output'
result=subprocess.run([str(root/'config/bin/Release/net8.0/e2cs.exe'),'-i',str(stage),'-o',str(output),'-f','Config','-l','propLanguage.xlsx'],cwd=root,capture_output=True,text=True,encoding='utf-8',errors='replace')
(run/'e2cs.log').write_text(result.stdout+'\n'+result.stderr,encoding='utf-8')
assert result.returncode==0
for name in ['AIConfig','BuffConfig']:
    data=json.loads((output/f'json/{name}.bytes').read_text(encoding='utf-8-sig'))
    before=json.loads((backup/(name+'.bytes')).read_text(encoding='utf-8-sig'))
    if name=='AIConfig':
        assert json.loads(data['data']['10001']['GuardPolicy'])==policy
        data['data']['10001']['GuardPolicy']=before['data']['10001']['GuardPolicy']
        assert data==before,'Unrelated AI data changed'
    else:
        assert data['data']['30101']['Duration']==8 and data['data']['30101']['Effects']=='[]'
        del data['data']['30101'];assert data==before,'Unrelated buff data changed'
    for sub in [f'json/{name}.bytes',f'jscode/{name}.js',f'csharp/client/{name}.cs']:shutil.copy2(output/sub,root/'config/data'/sub)
    shutil.copy2(output/f'json/{name}.bytes',client/f'Assets/Data/Jsons/Excels/{name}.bytes')
    shutil.copy2(output/f'csharp/client/{name}.cs',client/f'Assets/Scripts/Config/client/{name}.cs')
(run/'configuration-validation.json').write_text(json.dumps(dict(passed=True,policy=policy,buffId=30101,unrelatedChanges=0),indent=2),encoding='utf-8')
print('TANK_CONFIG_EXPORTED',json.dumps(policy))
