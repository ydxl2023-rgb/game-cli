"""Compile both runtime packages against an isolated Windows player's Bee response files."""
import hashlib,subprocess,sys
from pathlib import Path
here=Path(__file__).resolve().parent
client=Path(sys.argv[1]).resolve()
bee=next((client/'Library/Bee/artifacts').glob('*P.dag'))
sdk=Path(sys.argv[2]).resolve()
for project in ['miniwow','development']:
    local=here.parents[4]/project/'client'
    output=here/'raw'/sys.argv[3]/project
    output.mkdir(parents=True,exist_ok=False)
    for asm in ['Oathx.Widget','Oathx.Widget.Extension']:
        rsp=bee/(asm+'.rsp')
        lines=[]
        for line in rsp.read_text(encoding='utf-8-sig').splitlines():
            if line.startswith(('-out:','-refout:')):
                continue
            if line.startswith('"LocalPackages/'):
                line='"'+(local/line.strip('"')).as_posix()+'"'
            if line.endswith('/Oathx.Widget.ref.dll"'):
                line='-r:"'+(output/'Oathx.Widget.dll').as_posix()+'"'
            assert 'DEVELOPMENT_BUILD' not in line
            lines.append(line)
        dll=output/(asm+'.dll')
        arg=output/rsp.name
        arg.write_text('\n'.join(lines+[f'-out:"{dll}"']))
        subprocess.run([sdk/'NetCoreRuntime/dotnet.exe',sdk/'DotNetSdkRoslyn/csc.dll','@'+str(arg)],cwd=client,check=True)
        print(project,asm,hashlib.sha256(dll.read_bytes()).hexdigest(),flush=True)
