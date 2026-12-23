from pathlib import Path
import json,hashlib,shutil
b=Path('tools/performance/phase1-game/p123a')
q=Path(__file__).parent
z=Path('D:/mwcfg23a/client')
d=Path('D:/mwp123a/client')
def sha(f):
    with f.open('rb') as fp:return hashlib.file_digest(fp,'sha256').hexdigest()
expected=json.loads((b/'projectfinal.json').read_bytes())
assert json.loads((q/'before.json').read_bytes())['match']
assert not z.exists()
for name in ['Assets','Packages','ProjectSettings','LocalPackages']:
    shutil.copytree(Path('client')/name,z/name,ignore=shutil.ignore_patterns('.git'))
actual={f.relative_to(z).as_posix():sha(f) for f in z.rglob('*') if f.is_file()}
delta=[k for k in expected.keys()|actual.keys() if actual.get(k)!=expected.get(k)]
(q/'snapshot.json').write_text(json.dumps(dict(count=len(actual),delta=delta),indent=2))
assert not delta,delta[:10]
f=z/'ProjectSettings/ProjectSettings.asset'
t=f.read_text()
assert t.count('companyName: GameCLI')==1
f.write_text(t.replace('companyName: GameCLI','companyName: MWCfg23a'))
k='Assets/Scripts/Systems/Home/Storage/MiniwowStore.cs'
f=z/k
t=f.read_text()
t=t.replace('#if UNITY_EDITOR\n    private static readonly string sandbox','#if UNITY_EDITOR || UNITY_STANDALONE_WIN\n    private static readonly string sandbox')
t=t.replace('string root = Application.persistentDataPath;', '''string root = sandbox ?? throw new InvalidOperationException("Missing sandbox");
        if (!Path.GetFullPath(root).StartsWith(@"C:\\MWCfg23a\\", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Invalid sandbox");
        Debug.Log("Isolated database " + Path.Combine(root, "miniwow.db"));''')
assert t==(d/k).read_text().replace('MWP123a','MWCfg23a')
f.write_text(t)
