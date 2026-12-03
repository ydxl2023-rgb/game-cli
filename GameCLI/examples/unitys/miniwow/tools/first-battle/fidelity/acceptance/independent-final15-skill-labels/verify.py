from pathlib import Path
import subprocess,json,os
BASE=Path(__file__).resolve().parent
ROOT=BASE.parents[4]
env=dict(os.environ);env['DOTNET_ROLL_FORWARD']='Major'
for kind in ['code','architecture']:
    command=['node',str(ROOT.parents[2]/'integrations/codex/cli/gamecli.mjs'),'verify',kind,'--project','p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3','--output',str(BASE/(kind+'.json'))]
    result=subprocess.run(command,cwd=ROOT.parents[2],env=env,capture_output=True,encoding='utf8',errors='replace')
    (BASE/(kind+'-invocation.json')).write_text(json.dumps({'command':command,'envOverride':{'DOTNET_ROLL_FORWARD':'Major'},'exit':result.returncode,'stdout':result.stdout,'stderr':result.stderr},indent=2)+'\n',encoding='utf8')
    assert result.returncode==0,result.stderr
    print(kind+' passed')
