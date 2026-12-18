"""Run from miniwow. Recompute all positions and compare source, Excel and runtime."""
import csv,json,openpyxl
from pathlib import Path
here=Path(__file__).parent
def raw(name):
    return json.loads(Path('research/config-study/tables',name+'.json').read_bytes())
def cfg(name):
    return json.loads(Path('client/Assets/Data/Jsons/Excels',name+'Config.bytes').read_bytes())['data']
def sheet(w,name):
    return {int(row[0]):(n,row) for n,row in enumerate(w[name].values,1) if n>3 and row[0]}
w=openpyxl.load_workbook('config/propTask.xlsx',read_only=True,data_only=True)
T,C,G=[sheet(w,k) for k in ('Task','TaskChapter','TaskGuide')]
ts,cs,gs=[cfg(k) for k in ('Task','TaskChapter','TaskGuide')]
orig={a['TaskID']:a for a in raw('tbtask')}
guide={a['ID']:a for a in raw('tbguidetask')}
rows=[]
for ch in raw('tbchaptertask'):
    c=ch['ID']
    ids=ch['TaskId']
    for p,i in enumerate(ids,1):
        a=orig[i]
        if a['FinishConditionType']['name']!='ForgeAnyEquipment':continue
        row,x=T[i]
        b=ts[str(i)]
        assert x[5:11]==('ForgeAnyEquipment',163,'EmptyCondition',0,0,0)
        assert b['SourceConditionType']==a['FinishConditionType']['value']==163 and b['TaskConditionType']==33
        assert b['TaskConditionShape']==1 and not b['ConditionItems'] and not any(b['Param'+k] for k in '123')
        assert a['FinishConditionValues']=={'$type':'Zombie.Table.task.EmptyCondition'}
        assert x[12]==a['FinishValue']==b['FinishValue']==3
        assert x[3]==a['TaskDescription'] and x[14]==a['JumpType']==b['GuideID']==1041001
        assert x[23]==a['GuideConversationID']==b['GuideConversationID']==0
        assert cs[str(c)]['TaskIDs']==ids and C[c][1][2]=='{'+','.join(map(str,ids))+'}'
        assert C[c][1][3]==cs[str(c)]['NextChapterID']==0
        rewards=','.join('{%d,%d}'%(j['Id'],j['Num']) for j in a['Reward'])
        assert rewards==x[15]==','.join('{%d,%d}'%(j['Id'],j['Num']) for j in b['Rewards'])
        chain=[]
        k=a['JumpType']
        while k>0:
            g=guide[k];d=gs[str(k)];y=G[k][1]
            assert y[8]==g['NextID']==d['NextID'] and y[9]==g['FNextID']==d['FailureNextID']==0
            assert y[7]==d['ActionExpression']
            chain.append(str(k)+' '+y[7])
            k=g['NextID']
        assert len(chain)==10
        rows.append(dict(chapter=c,position=p,id=i,next=ids[p] if p<len(ids) else '',condition=x[5],shape=x[7],target=3,
            activation='签发后按件',guide=' | '.join(chain),reward=rewards,auto_use='无',excel=f'Task!{row} TaskChapter!{C[c][0]}',
            export='TaskConfig / TaskChapterConfig / TaskGuideConfig',consumer='BlacksmithEntity.Forge → ReportEquipment → TaskEntity.Apply',
            verification='三方静态一致，未自然派发'))
assert len(rows)==len(set(a['id'] for a in rows))==31
with (here/'forge-tasks.csv').open('w',encoding='utf-8-sig',newline='') as f:
    out=csv.DictWriter(f,fieldnames=rows[0]);out.writeheader();out.writerows(rows)
print(len(rows),rows[0]['id'],rows[-1]['id'],set(a['reward'] for a in rows))
