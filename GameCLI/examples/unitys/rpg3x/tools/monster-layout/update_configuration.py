"""Stage spreadsheet path edits, run e2cs, then sync only the related generated files."""
import json, shutil, zipfile, subprocess, sys
from pathlib import Path
from xml.etree import ElementTree as ET
root=Path(__file__).resolve().parents[2]
run=root/'runs/20261229-monsters-layout'
mapping={r['source']:r['destination'] for r in json.loads((root/'tools/monster-layout/plan.json').read_text(encoding='utf-8'))['files']}
sources=json.loads((run/'excel-sources.json').read_text(encoding='utf-8'))
stage=run/'export-input';stage.mkdir(exist_ok=True)
for path in (root/'config').glob('*.xlsx'):shutil.copy2(path,stage/path.name)
def cell_values(path):
    ns={'s':'http://schemas.openxmlformats.org/spreadsheetml/2006/main'}
    values={}
    with zipfile.ZipFile(path) as z:
        shared=[]
        if 'xl/sharedStrings.xml' in z.namelist():
            shared=[''.join(i.itertext()) for i in ET.fromstring(z.read('xl/sharedStrings.xml'))]
        for name in z.namelist():
            if name.startswith('xl/worksheets/sheet') and name.endswith('.xml'):
                for cell in ET.fromstring(z.read(name)).findall('.//s:c',ns):
                    node=cell.find('s:v',ns);value=node.text if node is not None else None
                    if cell.get('t')=='s' and value is not None:value=shared[int(value)]
                    if cell.get('t')=='inlineStr':value=''.join(cell.find('s:is',ns).itertext())
                    values[(name,cell.get('r'))]=value
    return values
changes=[]
for item in sources:
    original=run/'configuration-before'/item['file'];target=stage/item['file'];temporary=stage/(item['file']+'.tmp')
    before=cell_values(original)
    with zipfile.ZipFile(target) as source,zipfile.ZipFile(temporary,'w') as destination:
        for info in source.infolist():
            data=source.read(info.filename)
            if info.filename.endswith('.xml') and b'Assets/Data/Monster/' in data:
                text=data.decode('utf-8')
                for old,new in mapping.items():text=text.replace(old,new)
                assert 'Assets/Data/Monster/' not in text
                data=text.encode('utf-8')
            destination.writestr(info,data)
    temporary.replace(target)
    after=cell_values(target);assert before.keys()==after.keys()
    for cell,old in before.items():
        if old!=after[cell]:
            assert old in mapping and after[cell]==mapping[old],(cell,old,after[cell])
            changes.append(dict(file=item['file'],sheet=cell[0],cell=cell[1],old=old,new=after[cell]))
(run/'excel-cell-changes.json').write_text(json.dumps(changes,ensure_ascii=False,indent=2),encoding='utf-8')
exe=root/'config/bin/Release/net8.0/e2cs.exe';output=run/'export-output'
result=subprocess.run([str(exe),'-i',str(stage),'-o',str(output),'-f','Config','-l','propLanguage.xlsx'],cwd=root,capture_output=True,text=True,encoding='utf-8',errors='replace')
(run/'e2cs.log').write_text(result.stdout+'\n'+result.stderr,encoding='utf-8')
assert result.returncode==0,result.stderr
generated=output/'json/CharacterConfig.bytes'
assert generated.exists(),'e2cs did not generate CharacterConfig; read e2cs.log'
def rewrite(value):
    if isinstance(value,str):return mapping.get(value,value)
    if isinstance(value,list):return [rewrite(v) for v in value]
    if isinstance(value,dict):return {k:rewrite(v) for k,v in value.items()}
    return value
def differences(a,b,path=''):
    if type(a)!=type(b):return [(path,a,b)]
    if isinstance(a,dict):
        return [(path,'keys',list(a.keys()^b.keys()))] if a.keys()!=b.keys() else [d for k in a for d in differences(a[k],b[k],path+'/'+k)]
    if isinstance(a,list):return [(path,'length',len(b))] if len(a)!=len(b) else [d for i,(x,y) in enumerate(zip(a,b)) for d in differences(x,y,path+'/'+str(i))]
    return [] if a==b else [(path,a,b)]
previous=json.loads((root/'client/Assets/Data/Jsons/Excels/CharacterConfig.bytes').read_text(encoding='utf-8-sig'))
next_data=json.loads(generated.read_text(encoding='utf-8-sig'))
diff=differences(rewrite(previous),next_data)
(run/'configuration-semantic-differences.json').write_text(json.dumps(diff,ensure_ascii=False,indent=2),encoding='utf-8')
if diff:
    print(json.dumps(dict(staged=True,cellChanges=len(changes),unexpectedDifferences=diff[:12]),ensure_ascii=False));sys.exit(2)
if '--apply' in sys.argv:
    for item in sources:shutil.copy2(stage/item['file'],root/'config'/item['file'])
    for sub in ['json/CharacterConfig.bytes','jscode/CharacterConfig.js','csharp/client/CharacterConfig.cs']:
        shutil.copy2(output/sub,root/'config/data'/sub)
    shutil.copy2(generated,root/'client/Assets/Data/Jsons/Excels/CharacterConfig.bytes')
    shutil.copy2(output/'csharp/client/CharacterConfig.cs',root/'client/Assets/Scripts/Config/client/CharacterConfig.cs')
    catalog=root/'client/Assets/Data/SkillTimelines/catalog.json'
    text=catalog.read_text(encoding='utf-8')
    for old,new in mapping.items():text=text.replace(old,new)
    assert 'Assets/Data/Monster/' not in text
    catalog.write_text(text,encoding='utf-8')
print(json.dumps(dict(passed=True,applied='--apply' in sys.argv,changedCells=len(changes),unexpectedSemanticDifferences=0)))
