from pathlib import Path as P
import os,hashlib,json,subprocess,re,datetime
out=P(__file__).resolve().parent
os.chdir(out.parents[1])
def sh(*a):return subprocess.check_output(a).decode('utf8').strip()
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def run():
 d=P('tools/development-tasks');r=P('../../../skills/oathx/references/development')
 paths=[P('../../../AGENTS.md'),P('AGENTS.md'),P('skills/miniwow-project/SKILL.md'),r.parent.parent/'development-rules/SKILL.md',*r.glob('*.md'),*d.glob('*.md'),d/'chapter-task-capabilities.csv',d/'tasks.json',P('tools/RESOURCE-DATABASE.md'),P('research/RESOURCE-EXTRACTION.md'),P('ART-REPLACEMENT.md'),*P('research/config-study').glob('*.*'),*P('research/code-study').glob('*.*'),*P('tools/mainline-chapters-27-40').glob('*.md')]
 docs={}
 for p in paths:
  if p.is_file() and p.suffix in ['.md','.csv','.json']:
   s=p.read_text(encoding='utf-8-sig')
   if p.suffix=='.json':json.loads(s)
   docs[str(p)]=[sha(p),len(s),len(re.findall('^#',s,re.M))]
 drift=json.loads(subprocess.run(['python','-B',str(r/'index_sources.py')],capture_output=True).stdout)
 db=lambda *a:json.loads(sh('node',str(d/'tasks-db.mjs'),*a))
 data=db('--list')
 roots=['research/code-study/managed/decompiled/HotUpdate','research/config-study/tables','client/Assets/Scripts','config','server','research/code-study/packages','client/LocalPackages/com.oathx.widget.extension/Runtime/Scripts']
 trees={}
 for root in roots:
  files=sorted(p for p in P(root).rglob('*') if p.suffix in ['.cs','.xlsx','.json','.js','.md','.bytes'] and not p.name.startswith('~'))
  trees[root]=[len(files),hashlib.sha256(''.join(str(p)+sha(p) for p in files).encode()).hexdigest()]
 b=dict(head=sh('git','rev-parse','HEAD'),branch=sh('git','branch','--show-current'),status=sh('git','status','--short','--','.','../../../',':!tools/full-game-gap-audit'),docs=docs,trees=trees,drift=drift,check=db('--check'),ready=[i['id'] for i in db('--ready')],dbhash=hashlib.sha256(json.dumps(data,sort_keys=True).encode()).hexdigest())
 f=out/'baseline.json'
 if f.exists():
  first=json.loads(f.read_text(encoding='utf8'))
  print('changed:',[k for k in b if b[k]!=first[k]])
 else:
  b['date']=datetime.datetime.now().astimezone().isoformat()
  f.write_text(json.dumps(b,ensure_ascii=False,indent=1),encoding='utf8')
 print(len(docs),trees,len(drift['changed']),b['ready'])
if __name__=='__main__':run()
