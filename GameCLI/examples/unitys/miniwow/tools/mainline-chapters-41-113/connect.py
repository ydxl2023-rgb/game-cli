"""Open only the existing chapter edges through UnityCLI, then verify the official export."""
import sys,json,shutil,datetime
from pathlib import Path
here=Path(__file__).resolve().parent
root=here.parents[1]
sys.path.insert(0,str(root/'tools/explore-system/configuration'))
from prepare_regions import read_source,read_sheet,apply_plan,encode
from openpyxl import load_workbook
book=root/'config/propTask.xlsx'
release=root/'tools/task-config/chapter-release.json'
chapter={i['ID']:i['TaskId'] for i in read_source('tbchaptertask')}
batch=sum((chapter[i] for i in range(41,114)),[])
assert batch==json.loads((here/'raw/52.txt').read_bytes())['original_task_ids']
assert len(set(batch))==len(batch)==418
def check(last):
    rows=read_sheet(book.name,'TaskChapter')
    assert len(rows)==len(chapter)==114
    for r in rows:
        i=r['ID']
        assert r['TaskIDs']==encode(chapter[i])
        assert r['NextChapterID']==(i+1 if i<last else 0)
def contents(path):
    w=load_workbook(path,read_only=True)
    return {s.title:list(s.values) for s in w}
if __name__=='__main__':
    if sys.argv[1:]==['--apply']:
        check(40)
        assert json.loads(release.read_bytes())==dict(chapter=40,count=4)
        out=root/'client/Library/GameCLI/MW052'/datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
        out.mkdir(parents=True)
        for f in [book,book.with_name('propLanguage.xlsx')]:
            shutil.copy2(f,out/f.name)
        print(out,flush=True)
        updates=[dict(ID=i,NextChapterID=i+1) for i in range(112,39,-1)]
        apply_plan(dict(sheets=[dict(file=book.name,sheet='TaskChapter',fields=[],rows=updates)]),out)
        check(113)
        release.write_text(json.dumps(dict(chapter=113,count=len(chapter[113])),indent=2)+'\n',encoding='utf8')
    else:
        check(113)
        out=Path(sys.argv[1])
        for f in [book,book.with_name('propLanguage.xlsx')]:
            old,new=contents(out/f.name),contents(f)
            if f==book:
                a=old['TaskChapter']
                for k,row in enumerate(a):
                    if row[0] in range(40,113):
                        j=a[1].index('NextChapterID')
                        a[k]=(*row[:j],row[0]+1,*row[j+1:])
            assert old==new,f
        for n in ['TaskChapter','Task','TaskGuide','TaskUnlock','Language']:
            path=n+'Config.bytes'
            raw=(root/'client/Assets/Data/Jsons/Excels'/path).read_bytes()
            assert raw==(root/'client/Library/SceneConfigExport/output/json'/path).read_bytes()
            if n=='TaskChapter':
                data=json.loads(raw)['data']
                for i,ids in chapter.items():
                    assert data[str(i)]['TaskIDs']==ids and data[str(i)]['NextChapterID']==(i+1 if i<113 else 0)
        print('Source workbook and exports match, 73 edges only')
