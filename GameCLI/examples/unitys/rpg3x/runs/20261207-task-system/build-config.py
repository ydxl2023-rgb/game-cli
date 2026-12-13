import json,pathlib,openpyxl
p=pathlib.Path('GameCLI/examples/unitys/rpg3x'); source=p.parent/'miniwow/research/config-study/tables'
tasks={v['TaskID']:v for v in json.loads((source/'tbtask.json').read_text(encoding='utf-8'))}; ids=json.loads((source/'tbchaptertask.json').read_text(encoding='utf-8'))[0]['TaskId']
w=openpyxl.Workbook(); s=w.active;s.title='Task'
fields=['ID','NumID','Order','Description','Condition','Target','Parameters','GuideID','Rewards','AutoReceive']
s.append(fields);s.append(fields);s.append(['int','int','int','string','string','int','string','int','List<int:Id,long:Num>','int'])
for i,id in enumerate(ids,1):
 t=tasks[id];s.append([id,id,i,t['TaskDescription'],t['FinishConditionType']['name'],t['FinishValue'],json.dumps(t['FinishConditionValues'],ensure_ascii=False,separators=(',',':')),t['JumpType'],','.join('{%s,%s}'%(r['Id'],r['Num']) for r in t['Reward']) or None,int(id in (60003,60004))])
s=w.create_sheet('TaskChapter');s.append(['ID','NumID','TaskIDs']);s.append(['ID','NumID','TaskIDs']);s.append(['int','int','List<int>']);s.append([1,1,'{'+','.join(map(str,ids))+'}']);w.save(p/'config/propTask.xlsx')
f=p/'config/propFunctionSystem.xlsx';w=openpyxl.load_workbook(f);s=w.active
if not any(r[0]=='SYSTEM_TASK' for r in list(s.values)[3:]):s.append(['SYSTEM_TASK',max(r[1] for r in list(s.values)[3:])+1,'TaskSystem',1])
w.save(f)
print('created 18 tasks and first chapter; TaskSystem registered')
