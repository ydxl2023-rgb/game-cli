"""Run only by the designated Player operator from miniwow root."""
import sys
from pathlib import Path
import json
import hashlib
import subprocess

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here.parent))
import run

runs = {
    'sqltask': ('late', 'sqltask'),
    'sqlfault': ('double', 'sqlclaim'),
    'sqlclaim': ('double', 'sqlclaim'),
    'sqltrade': ('trade', 'sqldeal'),
    'sqlinn': ('chapter-113', 'sqlimprove'),
    'sqlheal': ('healing', 'sqlquick'),
    'sqldispatch': ('dispatch', 'sqlquick')
}

def launch(name):
    tag, _, attempt = name.partition('+')
    assert not attempt or attempt.isdecimal()
    case, script = runs[tag]
    if case == 'double':
        sys.path.insert(0, str(Path('tools/save-db').resolve()))
        import history
        key = '04be806d1ddd5f610b9b4c6b404c99836b05566643f5e0bd83cc702a186cdbd8'
        folder = run.source/'Closure03/20261218-090315-56fa7df8'
        source = json.loads((folder/'174-0160-claim-60869-checkpoint.json').read_bytes())
        next_row = json.loads((folder/'186-0175-claim-60974-checkpoint.json').read_bytes())
        assert source['label']=='restart-60869' and source['sha256']==key==next_row['parent']
        source['source'] = folder/'checkpoints/00013.json'
        assert Path(source['path'])==source['source'].resolve()
        for index,expected in [(12,source['parent']), (14,next_row['sha256'])]:
            assert hashlib.sha256((folder/f'checkpoints/{index:05d}.json').read_bytes()).hexdigest()==expected
        history.read(source)
        run.cases[case] = (source['source'],key)
    label = tag+attempt
    run.run(label, 'S2', case, script)
    folder = Path('C:/MWB23w')/label
    notes = (folder/'notes.tsv').read_text(encoding='utf-8-sig')
    assert 'SQL COMPLETE' in notes and 'FAIL' not in notes, notes[-700:]
    if tag == 'sqlfault':
        result = subprocess.check_output([sys.executable,'-B','tools/save-db/save_db.py','check',folder/'failure.db'])
        (folder/'failure.json').write_bytes(result)
        return
    for index in range(1,7):
        db = folder/f'round{index}.db'
        result = subprocess.check_output([sys.executable,'-B','tools/save-db/save_db.py','check',db])
        (folder/f'round{index}.json').write_bytes(result)

if __name__ == '__main__':
    assert sys.flags.optimize == 0
    for name,key in json.loads((here/'build2.json').read_bytes()).items():
        assert hashlib.sha256(Path(name).read_bytes()).hexdigest() == key, name
    for name in sys.argv[1:] or runs:
        launch(name)
