"""One manifest per integrated candidate, including source, exported data and native Assets."""
from pathlib import Path
import hashlib,json,sys,datetime
root=Path(__file__).resolve().parents[2]
cache=root/'client/Library/GameCLI/RandomDungeon'
candidate=sys.argv[1]
def digest(path):
    with path.open('rb') as file:
        return hashlib.file_digest(file,'sha256').hexdigest()
files=[f for parent in ('client/Assets','client/Packages','client/ProjectSettings','tools/random-dungeon-system')
       for f in (root/parent).rglob('*') if f.is_file() and '__pycache__' not in f.parts and f.suffix!='.md']
files+=list((root/'config').glob('*.xlsx'))+[cache/'observers'/candidate/'HeroReview.dll']
manifest={f.relative_to(root).as_posix():digest(f) for f in sorted(files)}
path=cache/(candidate+'.json')
with path.open('x',encoding='utf8') as out:
    json.dump(dict(start=datetime.datetime.now().isoformat(),files=manifest),out,ensure_ascii=False,indent=1)
print(candidate,len(manifest),digest(path))
