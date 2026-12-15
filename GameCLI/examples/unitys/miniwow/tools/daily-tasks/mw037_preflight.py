"""Use only the protected MW-036 shared-interface preflight, with MW-037 read-only assertions."""
from pathlib import Path
import json,sys
root=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/'tools/first-recharge/review'))
import run
run.cache=root/'client/Library/GameCLI/MW037'
original=run.archive

def archive(r,label):
    result=original(r,label)
    values=json.loads(r.call('MiniwowChapterProbe','CapturePreferences'))
    village=json.loads(values['home.homeentity.village'])
    locked=json.loads(r.call('DailyObservation','Locked'))
    r.note(label+'-daily',dict(**locked,period=village.get('daily'),createdDay=village.get('createdDay')))
    assert not village.get('daily') and not locked['visible'] and not locked['open']
    assert locked['result']=='Invalid' and not locked['claimed']
    return result

run.archive=archive
if __name__=='__main__':
    assert sys.argv[1]=='preflight'
    run.main()
