"""Verify that the evidence gate rejects replacing CPU and GPU originals with the same value."""
from copy import deepcopy
import json
from pathlib import Path
from gles_reference import validate_clock_domains

frame = dict(cpuAndGpuTimeRestored=True, timeRestoration=dict(cpuVerified=True, gpuVerified=True,
    cpuBefore=[1,2,3,4], gpuBefore=[10,20,30,40], cpuAfterCpuRestore=[1,2,3,4],
    cpuAfterGpuRestore=[1,2,3,4], cpuAfterGpuReadback=[1,2,3,4], gpuAfterRestore=[10,20,30,40]))
validate_clock_domains(frame)
rejected = []
for case, field, value in [('cpu-covered-by-gpu','cpuAfterGpuRestore',[10,20,30,40]),
                           ('gpu-covered-by-cpu','gpuAfterRestore',[1,2,3,4])]:
    changed = deepcopy(frame)
    changed['timeRestoration'][field] = value
    try:
        validate_clock_domains(changed)
    except AssertionError:
        rejected.append(case)
assert len(rejected) == 2
report = dict(distinctCpuGpuOriginalsAccepted=True, wrongDomainRestoresRejected=rejected,
              actualUnityRestoreTestPerformed=False)
Path(__file__).with_name('time-contract-check.json').write_text(json.dumps(report, indent=2)+'\n', encoding='utf-8')
print(json.dumps(report))
