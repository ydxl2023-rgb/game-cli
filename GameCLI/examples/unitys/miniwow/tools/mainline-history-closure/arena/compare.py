from pathlib import Path
from hashlib import sha256
import sys,json
out=Path(__file__).resolve().parent
client=out.parents[2]/'client'
copy=Path(sys.argv[1])
files=[*sorted((client/'Assets/Scripts').rglob('*.cs')), *sorted((client/'Assets').rglob('*.bytes')), client/'Assets/Editor/MiniwowChapterProbe.cs',client/'Assets/Scenes/App.unity',client/'Assets/Scenes/Home.unity',client/'LocalPackages/com.oathx.widget.extension/Runtime/Scripts/UISystem.cs']
def index(base):
    return {p.relative_to(client).as_posix():sha256((base/p.relative_to(client)).read_bytes()).hexdigest() for p in files}
a=index(client)
b=index(copy)
delta=[k for k in a if a[k]!=b[k]]
assert not delta,delta
print(len(files),sha256(json.dumps(a,sort_keys=True).encode()).hexdigest())
