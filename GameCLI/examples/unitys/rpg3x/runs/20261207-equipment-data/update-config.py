import json,subprocess,time,shutil
from pathlib import Path
root=Path(__file__).resolve().parents[2]
run=Path(__file__).resolve().parent
cli=str(root/'client/Library/GameCLI/CLI/unity-cli.exe')
ops=json.loads((run/'config-changes.json').read_text(encoding='utf-8'))
for name in ['Character','Item']:shutil.copy2(root/f'config/prop{name}.xlsx',run/f'prop{name}.before.xlsx')
with (run/'excel-writes.jsonl').open('w',encoding='utf-8') as log:
 for i,op in enumerate(ops):
  args=[cli,'excel','set','--file',f"../config/prop{op['table']}.xlsx",'--header-row','2','--key-field','NumID','--key',op['id'],'--field',op['field'],'--value',op['value'],'--project',str(root/'client'),'--json']
  for dry in [True,False]:
   result=subprocess.run(args+(['--dry-run'] if dry else []),capture_output=True,text=True,encoding='utf-8')
   data=json.loads(result.stdout);log.write(json.dumps(data,ensure_ascii=False)+'\n');log.flush()
   if not data['ok']:raise RuntimeError(result.stdout)
  if i%50==0:print(str(i+1)+'/'+str(len(ops)),flush=True)
print('PASS',len(ops),'updates',flush=True)
