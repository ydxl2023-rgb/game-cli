from pathlib import Path
import json,sys,shutil
sys.path.insert(0,'tools/mainline-chapters-41-113')
from connect import check,book,release,chapter,apply_plan,contents,root
output=root/'client/Library/GameCLI/Joint5357/source'
if sys.argv[1:]==['--apply']:
    check(113)
    assert json.loads(release.read_bytes())==dict(chapter=113,count=5)
    assert len(chapter[114])==7 and max(chapter)==114
    output.mkdir()
    for f in [book,book.with_name('propLanguage.xlsx')]:
        shutil.copy2(f,output/f.name)
    apply_plan(dict(sheets=[dict(file=book.name,sheet='TaskChapter',fields=[],rows=[dict(ID=113,NextChapterID=114)])]),output)
    check(114)
    release.write_text(json.dumps(dict(chapter=114,count=len(chapter[114])),indent=2)+'\n',encoding='utf8')
else:
    check(114)
    for f in [book,book.with_name('propLanguage.xlsx')]:
        old=contents(output/f.name)
        if f==book:
            a=old['TaskChapter']
            j=a[1].index('NextChapterID')
            for k,row in enumerate(a):
                if row[0]==113:
                    assert row[j]==0
                    a[k]=(*row[:j],114,*row[j+1:])
        assert old==contents(f),f
    for n in ['TaskChapter','Task','TaskGuide','TaskUnlock','Language']:
        path=n+'Config.bytes'
        raw=(root/'client/Assets/Data/Jsons/Excels'/path).read_bytes()
        assert raw==(root/'client/Library/SceneConfigExport/output/json'/path).read_bytes()
        if n=='TaskChapter':
            rows=json.loads(raw)['data']
            for i,ids in chapter.items():
                assert rows[str(i)]['TaskIDs']==ids and rows[str(i)]['NextChapterID']==(i+1 if i<114 else 0)
    print('Verified 114 chapters, one successor change')
