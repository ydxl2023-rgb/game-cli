from pathlib import Path
import subprocess,json
root=Path.cwd();repo=root.parents[2];out=root/'tools/growth-capability-batch/b';candidate=out/'candidate'
files=[dict(path=p.relative_to(candidate/'client').as_posix(),content=p.read_text(encoding='utf-8-sig')) for p in candidate.rglob('*.cs')]
result=subprocess.run(['dotnet','--roll-forward','Major',str(repo/'clis/code-verify/bin/Release/net8.0/CodeVerify.dll')],input=json.dumps({'files':files}),capture_output=True,encoding='utf8');(out/'code-review.json').write_text(result.stdout,encoding='utf8');d=json.loads(result.stdout);print(json.dumps(d.get('issues'),ensure_ascii=True))
