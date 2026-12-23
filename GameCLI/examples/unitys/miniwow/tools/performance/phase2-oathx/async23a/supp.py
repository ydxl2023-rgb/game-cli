from pathlib import Path
import psutil,sys,json
import failrun,run
root=Path('C:/MWCfg23a')
if psutil.pid_exists(8120):psutil.Process(8120).wait()
assert (root/'slowsafe/verified.json').exists()
run.run('sync4','B1','chapter-113','boot')
failrun.run('failcfg','A4','chapter-113','fail')
