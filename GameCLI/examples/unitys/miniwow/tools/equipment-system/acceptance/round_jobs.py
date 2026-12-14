"""Isolated jobs in the same immutable handoff as the native groups. No player data access."""
from pathlib import Path
import json
import re
import shutil
import subprocess
import sys
import time
import traceback
from equipment_probe import ROOT, HERE, CACHE, sha, runner
from equipment_freeze import verify, utc
from cases import table

CLIENT=ROOT/'client'
PROBE=HERE.parent/'isolated/battle'
TASKS=HERE.parent/'isolated'
JOBS={
    'reference':([sys.executable,'-X','utf8',str(HERE.parent/'check_local_rules.py')],ROOT),
    'standards':([sys.executable,'-X','utf8',str(HERE/'quality/check.py')],ROOT.parents[2]),
    'resources':([sys.executable,'-X','utf8',str(HERE/'quality/native.py')],ROOT.parents[2]),
    'tasks':(['pwsh.exe','-NoProfile','-File',str(TASKS/'task/run.ps1')],ROOT),
    'entities':(['pwsh.exe','-NoProfile','-File',str(TASKS/'run.ps1')],ROOT),
    'fight':(['dotnet','run','--project',str(PROBE/'Probe.csproj')],CLIENT),
}


def save(path,value):
    with path.open('x',encoding='utf8') as out:
        json.dump(value,out,ensure_ascii=False,indent=2)


def detached(job,folder):
    command,cwd=JOBS[job]
    dest=folder/job
    dest.mkdir()
    if job in ('standards','resources'):
        command=command+[str(dest/'raw')]
    save(dest/'command.json',dict(command=command,cwd=str(cwd),start=utc()))
    with (dest/'stdout.log').open('xb') as stdout,(dest/'stderr.log').open('xb') as stderr:
        result=subprocess.run(command,cwd=cwd,stdout=stdout,stderr=stderr,timeout=240)
    save(dest/'exit.json',dict(exit=result.returncode,end=utc()))
    result.check_returncode()
    raw=(dest/'stdout.log').read_text(encoding='utf-8-sig',errors='replace')
    if job=='standards':
        checks=runner.read(dest/'raw/checks.json')
        assert all(checks[m]['issues'].get('error',0)==0 for m in ('code','architecture','naming','editor'))
    if job=='resources':
        assert not runner.read(dest/'raw/native.json')['issues']
    if job=='tasks':
        for name in ('build.json','input.json','receipts.json','result.log'):
            shutil.copy2(CACHE/'isolated/task'/name,dest/name)
        assert raw.replace('\ufeff','').rstrip().endswith('COMPLETE')
        rows=runner.read(dest/'receipts.json')['tasks']
        assert len({row['id'] for row in rows})==len(rows)==104
        any_forge=[row for row in rows if row.get('forgeBaseline') is not None]
        assert len(any_forge)==31 and all(row['forgeBaseline']==17 and row['progress']==3 for row in any_forge)
    if job=='entities':
        for name in ('build.json','result.log','EquipmentCheck.exe'):
            shutil.copy2(CACHE/'isolated'/name,dest/name)
        assert raw.replace('\ufeff','').rstrip().endswith('COMPLETE') and raw.count('PASS ')>=145
    if job=='fight':
        for name in ('Context.cs','Probe.cs','Probe.csproj'):
            shutil.copy2(PROBE/name,dest/name)
        assert all(name+' True' in raw for name in ['same attempt','zero compatibility','hunting detached','speed',
                   'taunt','crit','dot','penetration','combo','counter','evade','hit','steal & received heal'])
        assert ' False' not in raw
        direct={'4100','4101','4107','4112','4113','4114'}
        attrs=set(table('BlacksmithAttribute'))
        code=(PROBE/'Probe.cs').read_text(encoding='utf8')
        seen=set(re.findall(r'\b4\d{3}\b',code))&attrs
        save(dest/'coverage.json',dict(injectedMechanics=sorted(seen),directInAttributeInputs=sorted(direct),
                                       limitation='Context.cs supplies detached Hero and equipment input. Unity projection checked separately.'))
        assert len(attrs)==42 and attrs-direct==seen
    if job=='reference':
        assert 'OK' in (dest/'stderr.log').read_text(encoding='utf8',errors='replace')
    return {p.name:sha(p) for p in dest.iterdir() if p.is_file()}


def run_round(number,label,selected,groups,native):
    checks=verify(number,label)
    folder=CACHE/f'round{number:02}'
    folder.mkdir(exist_ok=False)
    start=time.monotonic()
    save(folder/'handoff.json',dict(number=number,candidate=checks,selected=selected,start=utc()))
    outputs={}
    previous={p.name for p in runner.RUNS.iterdir()}
    try:
        for job in JOBS:
            if job not in selected:
                continue
            at=time.monotonic()
            try:
                outputs[job]=dict(executed=True,files=detached(job,folder))
            except Exception:
                outputs[job]=dict(executed=False,error=traceback.format_exc())
                print(job,outputs[job]['error'],flush=True)
            finally:
                outputs[job]['seconds']=time.monotonic()-at
                save(folder/(job+'-result.json'),outputs[job])
        live=[name for name in selected if name in groups]
        if live:
            native(live)
        assert all(record['executed'] for record in outputs.values())
    finally:
        errors=[]
        try:
            closing=verify(number,label)
        except Exception:
            closing=None
            errors.append(traceback.format_exc())
        save(folder/'closed.json',dict(end=utc(),duration=time.monotonic()-start,isolated=outputs,
             newRuns=sorted(p.name for p in runner.RUNS.iterdir() if p.name not in previous),
             candidateAfter=closing,errors=errors,independentSignoff=False))
        if errors:
            raise RuntimeError(errors)
