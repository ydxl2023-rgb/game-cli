from pathlib import Path
import sys,hashlib,shutil,csv,zipfile,json
base=Path(__file__).parent
local=Path('C:/MWP123a')
work=Path('D:/mwp123a')
def hashfile(f):
    with f.open('rb') as fp:return hashlib.file_digest(fp,'sha256').hexdigest()
dest=base/'raw'
dest.mkdir(exist_ok=True)
def archive(tag):
    source=local/tag
    if not (source/'verified.json').exists():raise ValueError(tag)
    allow={'launch.json','provenance.json','verified.json','names.json','hashes.json','game.log'}
    files=[f for f in source.rglob('*') if f.is_file() and f.parent in (source,source/'previous') and
           (f.name in allow or f.suffix in ('.bin','.tsv','.csv'))]
    with zipfile.ZipFile(dest/(tag+'.zip'),'x',zipfile.ZIP_DEFLATED,compresslevel=3) as z:
        for f in files:z.write(f,f.relative_to(source))
    print(tag,len(files))
for tag in sys.argv[1:]:archive(tag)
with (base/'evidence.csv').open('w',newline='') as fp:
    out=csv.writer(fp)
    out.writerow(['path','size','sha256'])
    for f in sorted(dest.glob('*')):
        if f.is_file():out.writerow([f.name,f.stat().st_size,hashfile(f)])
