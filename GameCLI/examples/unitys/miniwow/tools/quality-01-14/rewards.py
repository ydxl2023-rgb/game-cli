"""Offline source-table migration. Copy only validated source deltas and e2cs products."""
from pathlib import Path
import json,subprocess,shutil,hashlib,sys,openpyxl
root=Path(__file__).resolve().parents[2]
client=root/'client'
dest=client/'Library/GameCLI/Quality/Q17c'
folder=dest/'input'
out=dest/'output'
def rows(p):
    w=openpyxl.load_workbook(p,read_only=True).active
    w.reset_dimensions()
    result=list(w.values)
    w.parent.close()
    return result
def sha(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()
def source(t):
    return json.loads((root/'research/config-study/tables'/('tb'+t+'.json')).read_bytes())
key=next(x['Name'] for x in source('item') if x['Id']==70001)
coin=next(x['SimpleChinese'] for x in source('language') if x['ID']==key)
books=['CommonText','Language','Hero','Scene','Task','Village']
def book(n):return 'prop'+n+'.xlsx'
if sys.argv[1]=='stage':
    folder.mkdir(parents=True,exist_ok=False)
    for n in books:
        shutil.copy2(root/'config'/book(n),folder)
    f=folder/book('CommonText')
    edits=[row for row in rows(f) if row and str(row[0]).startswith('TEXT_RANDOM_REWARD_') and key in str(row[2])]
    assert len(edits)==18
    for alias,number,val,*_ in edits:
        for dry in [True,False]:
            a=[client/'Library/UnityCLI/UnityCLI.exe','--project',client,'--format','json','excel','set','--file',f,'--sheet','CommonText','--header-row','2','--key-field','ID','--key',alias,'--field','Context','--value',val.replace(key,coin)]
            proc=subprocess.run(a+(['--dry-run'] if dry else []),capture_output=True)
            (dest/(alias+str(dry)+'.json')).write_bytes(proc.stdout+proc.stderr)
            proc.check_returncode()
            rec=json.loads(proc.stdout)
            assert rec['ok'] and not rec['data'].get('issues')
if sys.argv[1] in ('stage','export'):
    with (dest/'export.log').open('wb') as log:
        subprocess.run([root/'config/bin/Debug/net8.0/e2cs.exe','-i',folder,'-o',out,'-f','Config'],stdout=log,stderr=log,check=True,cwd=root/'config')
verified={}
for name,kind,num in [('CommonText','client',18),('Language','language',3)]:
    for old,new in [(root/'config'/book(name),folder/book(name)),(client/'Assets/Data/Jsons/Excels'/(name+'Config.bytes'),out/'json'/(name+'Config.bytes')),(client/'Assets/Scripts/Config'/kind/(name+'Config.cs'),out/'csharp'/kind/(name+'Config.cs'))]:
        if old.suffix=='.xlsx':
            a,b=rows(old),rows(new)
            diff=[i+1 for i,(x,y) in enumerate(zip(a,b)) if x!=y]
            print(name,len(a),len(b),len(diff),diff[:5])
            assert len(diff)==num and len(a)==len(b)
            for x,y in zip(a,b):
                assert tuple(z.replace(key,coin) if isinstance(z,str) else z for z in x)==y
        else:
            a,b=old.read_bytes(),new.read_bytes()
            print(old.name,a.count(key.encode()),b.count(key.encode()),a==b)
            assert a.replace(key.encode(),coin.encode())==b
        verified[old]=(new,sha(old),sha(new))
(dest/'delta.json').write_text(json.dumps({p.name:[a,b] for p,(_,a,b) in verified.items()},indent=2))
if sys.argv[1]=='publish':
    backup=dest/'backup'
    backup.mkdir()
    for p,(src,a,b) in verified.items():
        assert sha(p)==a
        shutil.copy2(p,backup)
    for p,(src,a,b) in verified.items():
        if a!=b:shutil.copy2(src,p)
        assert sha(p)==b


