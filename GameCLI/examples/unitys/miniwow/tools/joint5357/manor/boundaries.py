"""Prove the extracted write's numeric bound, without loading Unity or creating task/save objects."""
from pathlib import Path
import hashlib
import json
import subprocess
import uuid

if not __debug__:
    raise RuntimeError('Assertions disabled')
client = Path('client')
dst = client/'Library/GameCLI/Joint5357'/('manor-boundary-'+uuid.uuid4().hex[:8])
dst.mkdir()
source = client/'Assets/Scripts/Systems/Home/HomeVillageEntity.ManorTasks.cs'
tables = client/'Assets/Data/Jsons/Excels'
original = Path('research/config-study/tables')
inputs = [source, tables/'TaskConfig.bytes', tables/'TaskChapterConfig.bytes',
          original/'tbtask.json',original/'tbchaptertask.json',Path(__file__)]
read = lambda path: json.loads(path.read_bytes())
rows = read(inputs[1])['data']
chapters = read(inputs[2])['data']
raw = {r['TaskID']: r for r in read(inputs[3])}
last = read(inputs[4])[-1]
assert last['ID'] == 114 and last['TaskId'] == chapters['114']['TaskIDs']
affected = []
for c in chapters.values():
    for i in c['TaskIDs']:
        r = rows[str(i)]
        cond = r['TaskConditionType']
        if cond not in (49,51,48):
            continue
        o = raw[i]
        expected = {49:'ManorGatherResourceTimes',51:'ManorPlunderResourceTimes',48:'ManorCheerOthersWinTimes'}[cond]
        assert o['FinishConditionType'] == dict(name=expected, value=r['SourceConditionType'])
        shape = 'TwoParamCondition' if cond==49 else 'EmptyCondition'
        assert o['FinishConditionValues']['$type'].endswith('.'+shape)
        assert r['TaskConditionShape'] == (5 if cond==49 else 1)
        assert [r[k] for k in ('Param1','Param2','Param3')] == [o['FinishConditionValues'].get(k,0) for k in ('Param1','Param2','Param3')] == [-int(cond==49),0,0]
        assert not r['ConditionItems'] and o['FinishValue'] == r['FinishValue'] > 0
        assert o['JumpType'] == r['GuideID']
        if i in last['TaskId']:
            assert r['Rewards'] == [{k:p[k] for k in ('Id','Num')} for p in o['Reward']] == [dict(Id=70001,Num=10000)]
        affected.append(dict(id=i,goal=r['FinishValue'],condition=expected,guide=r['GuideID']))
assert [r['id'] for r in affected if r['id'] in last['TaskId']] == last['TaskId'][1:4]
code = source.read_text(encoding='utf-8-sig')
start = code.index('            if (!manor.activeCounts.TryGetValue')
end = code.index('\n        }',start)
unit = code[start:end].replace('manor.activeCounts','values').replace('task.configuration.ID','id').replace('task.configuration.FinishValue','limit').replace('task.progress','start')
program = """
using System;
using System.Collections.Generic;
public static class ManorBound
{
    public static void Main(string[] limits)
    {
        foreach (string arg in limits)
        {
            int limit = int.Parse(arg);
            int id = 1;
            for (long start = 0; start < limit; start++)
            {
                var values = new Dictionary<int,long>();
                for (int n = 1; n <= limit + 6; n++)
                {
""" + unit + """
                    if (values[id] != Math.Min(start + n, limit))
                        throw new InvalidOperationException(arg);
                }
            }

            Console.WriteLine("bounded from each starting value below {0}, including six excess writes", limit);
        }
    }
}
"""
cs = dst/'ManorBound.cs'
cs.write_text(program, encoding='utf8')
mono = Path('D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge')
exe = dst/'ManorBound.exe'
subprocess.run([mono/'bin/mono.exe',mono/'lib/mono/4.5/csc.exe','/nologo','/out:'+str(exe),cs],check=True)
result = subprocess.run([mono/'bin/mono.exe',exe,*map(str,sorted({r['goal'] for r in affected}))],capture_output=True,check=True)
evidence = dict(affected=affected,result=result.stdout.decode('utf-8-sig'),sha256={str(p):hashlib.sha256(p.read_bytes()).hexdigest() for p in inputs+[cs,exe]})
(dst/'bounds.json').write_text(json.dumps(evidence,indent=2),encoding='utf8')
print(dst,len(affected),evidence['result'])
