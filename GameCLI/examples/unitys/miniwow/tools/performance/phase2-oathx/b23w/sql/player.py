"""Run only by the designated Player operator from miniwow root."""
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import traceback

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here.parent))
import run
import safety

runs = {
    'sqltask': ('late', 'sqltask'),
    'sqlclaim': ('double', 'sqlclaim'),
    'sqltrade': ('trade', 'sqldeal'),
    'sqlinn': ('chapter-113', 'sqlimprove'),
    'sqlmeal': ('dining', 'sqlquick'),
    'sqlheal': ('healing', 'sqlquick'),
    'sqldispatch': ('dispatch', 'sqlquick'),
    'sqlfault': ('double', 'sqlclaim'),
}

def checkpoint(case):
    """Use two adjacent original Continuous checkpoint receipts and verify all three file digests."""
    sys.path.insert(0, str(Path('tools/save-db').resolve()))
    import history
    if case == 'double':
        key = '04be806d1ddd5f610b9b4c6b404c99836b05566643f5e0bd83cc702a186cdbd8'
        folder = run.source/'Closure03/20261218-090315-56fa7df8'
        origin = folder/'174-0160-claim-60869-checkpoint.json'
        following = folder/'186-0175-claim-60974-checkpoint.json'
        expected, number = 'restart-60869', 13
    elif case == 'dining':
        key = '7c33d0566a19a1d1f45f7b9817b9f525bc441ebc0f1e9041357c697659c7a22f'
        folder = run.source/'MW055-R4/20261216-121206-613cd1e3'
        origin = folder/'068-0033-equip-129-210002-checkpoint.json'
        following = folder/'092-0068-equip-125-210011-checkpoint.json'
        expected, number = 'claimed-61709', 9
    else:
        return
    source = json.loads(origin.read_bytes())
    next_row = json.loads(following.read_bytes())
    assert source['label']==expected and source['sha256']==key==next_row['parent']
    source['source'] = folder/f'checkpoints/{number:05d}.json'
    assert Path(source['path'])==source['source'].resolve()
    for index,digest in [(number-1,source['parent']), (number+1,next_row['sha256'])]:
        assert hashlib.sha256((folder/f'checkpoints/{index:05d}.json').read_bytes()).hexdigest()==digest
    state = history.read(source)
    if case == 'dining':
        guest = state['inn']['visits']['139']
        assert guest['phase']==3 and guest['paidGold']==22 and guest['visitId']
    run.cases[case] = (source['source'],key)

def schedule(names):
    labels = {name.partition('+')[0] for name in names}
    assert labels <= set(runs)
    for name in names:
        tag, _, attempt = name.partition('+')
        assert not attempt or attempt.isdecimal()
        yield tag,tag+attempt
        if tag=='sqlinn' and 'sqlmeal' not in labels:
            yield 'sqlmeal','sqlmeal'+attempt

def launch(tag,label):
    case, script = runs[tag]
    checkpoint(case)
    run.run(label,'S3',case,script)
    folder = Path('C:/MWB23w')/label
    notes = (folder/'notes.tsv').read_text(encoding='utf-8-sig')
    assert 'SQL COMPLETE' in notes and 'FAIL' not in notes, notes[-700:]
    assert 'Isolated database '+str(folder/'miniwow.db') in (folder/'game.log').read_text(errors='replace')
    checks = ['failure'] if tag=='sqlfault' else [f'round{i}' for i in range(1,11)]
    for name in checks:
        db = folder/(name+'.db')
        result = subprocess.check_output([sys.executable,'-B','tools/save-db/save_db.py','check',db])
        with db.with_suffix('.json').open('xb') as file:
            file.write(result)
        assert json.loads(result)['isolated'] and json.loads(result)['integrity']=='ok'

def verify():
    for name,key in json.loads((here/'build3.json').read_bytes()).items():
        assert hashlib.sha256(Path(name).read_bytes()).hexdigest()==key, name

if __name__ == '__main__':
    assert sys.flags.optimize == 0
    failed = []
    jobs = list(schedule(sys.argv[1:] or ['sqltask+2',*list(runs)[1:]]))
    assert len({label for tag,label in jobs})==len(jobs)
    for tag,label in jobs:
        verify()
        print('SQL S3',label,flush=True)
        assert not (Path('C:/MWB23w')/label).exists(),label
        try:
            launch(tag,label)
        except Exception:
            traceback.print_exc()
            failed.append(label)
            if any(p.name()=='Audit.exe' for p in run.psutil.process_iter()):
                raise
            before = safety.here/(label+'before.json')
            after = safety.here/(label+'after.json')
            if before.exists():
                assert json.loads(before.read_bytes())['match']
                if not after.exists():
                    safety.protect(label+'after')
                assert json.loads(after.read_bytes())['match']
            elif (Path('C:/MWB23w')/label).exists():
                raise
    if failed:
        raise RuntimeError('Retained failed cases: '+', '.join(failed))
