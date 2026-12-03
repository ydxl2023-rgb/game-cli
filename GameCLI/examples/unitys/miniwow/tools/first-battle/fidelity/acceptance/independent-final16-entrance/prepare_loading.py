from pathlib import Path
import json,subprocess
BASE=Path(__file__).resolve().parent;ROOT=BASE.parents[4]
record=json.loads((BASE/'compile-observer.json').read_text(encoding='utf8'))
command=[a for a in record['command']if not a.startswith('/out:')and not a.lower().endswith('.cs')]
command+=['/out:'+str(BASE/'IndependentLoadingAudit16.dll'),str(BASE/'IndependentLoadingAudit16.cs')]
run=subprocess.run(command,cwd=ROOT,capture_output=True,encoding='utf8',errors='replace')
(BASE/'compile-loading-observer.json').write_text(json.dumps({'command':command,'exit':run.returncode,'stdout':run.stdout,'stderr':run.stderr},indent=2)+'\n',encoding='utf8')
assert run.returncode==0,run.stdout+run.stderr
old=BASE/'run.py';(BASE/'run-strong-only.py').write_bytes(old.read_bytes())
text=old.read_text(encoding='utf8')
text=text.replace("r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentEntranceAudit16.dll'))", "r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentEntranceAudit16.dll'))\n r.call('System.Reflection.Assembly','LoadFrom',str(BASE/'IndependentLoadingAudit16.dll'))")
text=text.replace("r.call('IndependentEntranceAudit16','Begin','independent-final16-'+stage)", "r.call('IndependentEntranceAudit16','Begin','independent-final16-'+stage)\n r.call('IndependentLoadingAudit16','Begin')")
text=text.replace("ended=json.loads(r.call('IndependentEntranceAudit16','End',str(HERE)))", "loading_ended=json.loads(r.call('IndependentLoadingAudit16','End',str(HERE)))\n    r.save('loading-observer-end',loading_ended)\n    ended=json.loads(r.call('IndependentEntranceAudit16','End',str(HERE)))")
text=text.replace("assert ended['errors']==0,ended", "assert ended['errors']==0 and loading_ended['errors']==0,(ended,loading_ended)")
compile(text,str(old),'exec');old.write_text(text,encoding='utf8');print('loading-only observer and remaining routes prepared')
