import json, subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[5]
dll=root/'clis/code-verify/bin/Release/net8.0/CodeVerify.dll'
checks=0
for name in ['OnStartup','OnUpdate','OnShutdown','OnActorDestroyed','PrepareActors','BeginLoad','Advance','BeginClose','OnReadyEnter','OnFightExit']:
    for correct in [True, False]:
        life=f'protected override void {name}() {{}}'
        ordinary='public void Work() {}'
        body=life+ordinary if correct else ordinary+life
        source='class Example : LogicWorld {'+body+'}'
        p=subprocess.run(['dotnet',str(dll)],input=json.dumps({'mode':'code','files':[{'path':'Example.cs','content':source}]}),text=True,capture_output=True,encoding='utf-8',check=True)
        order=[i for i in json.loads(p.stdout)['issues'] if i['rule']=='OX007']
        assert bool(order) != correct, (name,correct,order)
        checks+=1
# A same-name ordinary protected method remains after public methods.
source='class Example { public void Work() {} protected void OnStartup() {} }'
p=subprocess.run(['dotnet',str(dll)],input=json.dumps({'mode':'code','files':[{'path':'Example.cs','content':source}]}),text=True,capture_output=True,encoding='utf-8',check=True)
assert not [i for i in json.loads(p.stdout)['issues'] if i['rule']=='OX007']
print(json.dumps({'passed':True,'fixtures':checks+1}))

