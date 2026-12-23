import os,sys,time,json,subprocess as sp
from pathlib import Path
import run,instrument,psutil
q=Path(__file__).resolve().parent
z=instrument.z
root=Path('C:/MWCfg23a')
def validate(tag,mode,stage):
    p=root/tag
    notes=(p/'notes.tsv').read_text(encoding='utf-8-sig')
    assert 'FAIL' not in notes and 'check Login\tTrue' in notes and 'check Home\tTrue' in notes,tag
    assert 'exit\t' in notes and '1080x1920\t5\t1\tFalse\tFalse' in notes
    assert mode!='A4' or 'allocTest 1 4152' in notes,tag
    v=json.loads((p/'verified.json').read_bytes())
    assert v['isolated'] and v['integrity']=='ok'
    assert (str(p/'miniwow.db') in (p/'game.log').read_text(errors='ignore').replace('/','\\')),tag
    sample=(p/'config.tsv').read_text().splitlines()
    a,frame,ok,n,t,hz,cost,it=map(int,sample[1].split())
    assert (a,ok,n,t)==(1,1,2,0) if mode=='A2' else (a,ok,n,t)==(1,1,1147,143)
    print(tag,stage,frame,round((int(sample[-1].split()[1])-int(sample[3].split()[1]))*1000/hz,3),flush=True)
if __name__=='__main__':
    if len(sys.argv)>1:
        proc=psutil.Process(int(sys.argv[1]))
        assert proc.name()=='Unity.exe' and str(z/'client').lower() in ' '.join(proc.cmdline()).replace('/','\\').lower()
        proc.wait()
    assert not (z/'client/Temp/UnityLockfile').exists()
    assert 'Build Finished, Result: Success.' in (z/'A1/log.txt').read_text(errors='replace')
    for mode in ['A2','A3','A4']:
        if not (q/(mode+'-hashes.json')).exists():instrument.compile_player(mode)
        for k,h in json.loads((q/(mode+'-hashes.json')).read_text()).items():
            assert instrument.sha(z/mode/k)==h
    for i,order in enumerate([['A2','A3','A4'],['A4','A2','A3'],['A3','A4','A2']],1):
        for mode in order:
            tag={'A2':'outer','A3':'timing','A4':'alloc'}[mode]+str(i)
            if tag=='outer1':tag='outer1b'
            stages=['chapter-113','restart'] if mode=='A3' else ['chapter-113']
            for stage in stages:
                p=root/tag
                if stage=='chapter-113' and (p/'previous').exists():continue
                if not (p/'verified.json').exists() or (stage=='restart' and not (p/'previous').exists()):
                    run.run(tag,mode,stage,'boot')
                validate(tag,mode,stage)
