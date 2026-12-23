from pathlib import Path
import sys,run,json,hashlib
a=Path(__file__).parent
root=Path('C:/MWCfg23a')
sequence=[('sync1','B1'),('single1','B6'),('single2','B6'),('sync2','B1'),('sync3','B1'),('single3','B6'),('slowsafe','A3')]
for tag,mode in sequence:
    p=root/tag
    if not (p/'verified.json').exists():
        run.run(tag,mode,'chapter-113','delay' if mode=='A3' else 'boot')
    notes=(p/'notes.tsv').read_text(encoding='utf-8-sig')
    assert 'FAIL' not in notes and 'check Login\tTrue' in notes and 'check Home\tTrue' in notes,tag
    assert '1080x1920\t5\t1\tFalse\tFalse' in notes,tag
    values=(p/'values.tsv').read_bytes()
    assert len(values.splitlines())==143 and values==(root/'sync1/values.tsv').read_bytes(),tag
    print(tag,hashlib.sha256(values).hexdigest(),flush=True)
