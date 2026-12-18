from freeze import *
assert manifest()==read(here/'R2.json')['files']
files=manifest()
for pattern in ['tools/mainline-chapters-41-113/tail.py','tools/mainline-chapters-41-113/check_tail.ps1','tools/mainline-chapters-41-113/freeze_tail.py','tools/mainline-chapters-41-113/index_runs.py','client/Library/GameCLI/MW052/synthetic/*/*.json','tools/mainline-chapters-01-10/route/cache/PlunderMW052TailNew-route/review.json','tools/mainline-chapters-01-10/route/cache/PlunderMW052TailNew-route/HeroReview.dll','tools/manor-resource-system/build.py','tools/manor-resource-system/ManorObservation.cs']:
    paths=list(root.glob(pattern))
    assert paths,pattern
    for path in paths:files[path.relative_to(root).as_posix()]=sha(path)
out=here/'R3.json'
if '--check' in sys.argv:assert read(out)['files']==files
else:
    with out.open('x',encoding='utf8') as f:json.dump(dict(head=read(here/'R2.json')['head'],time=datetime.datetime.now().astimezone().isoformat(),files=files),f,ensure_ascii=False,indent=2)
print(sha(out),len(files),read(out)['time'])
