import sys,subprocess,json
from pathlib import Path
sys.path.insert(0,'tools/mainline-chapters-41-113')
from boundary import *
import preflight_chain as pc
here=Path(__file__).resolve().parent
cache=pc.LEGACY/'cache'
base=cache/'JointArenaBNew-route'
dest=cache/'Joint057CNew-route'
dest.mkdir(exist_ok=True)
old=r.read(base/'review.json')
cmd=r.read(base/'compile.json')['command']
dll=dest/'HeroReview.dll'
cmd=[('/out:'+str(dll) if x.startswith('/out:') else x) for x in cmd]
ref=next(x for x in cmd if x.endswith('UnityEngine.AudioModule.dll'))
cmd += [ref.replace('AudioModule','PhysicsModule'),str(here/'HeroVoiceProbe.cs')]
manor=cache/'DFIXDNew-route'
src=next(x for x in cmd if x.endswith('MiniwowPointerProbe.cs'))
a=Path(src).read_text()
b=(manor/'MiniwowPointerProbe.cs').read_text()
block=b[b.index('        string field = request.Value<string>("manorField");'):b.index('        bool matchedOwner')]
a=a.replace('        bool matchedOwner',block.replace('field','manorSelector')+'        bool matchedOwner')
a=a.replace('            case VMChapterTaskRow row:', '            case VMManorRival rival: return rival.sourceIndex >= 0 ? (long?)rival.uid : null;\n            case VMManorWorker worker: return worker.identity;\n            case VMChapterTaskRow row:')
new=dest/'MiniwowPointerProbe.cs'
new.write_text(a)
cmd[cmd.index(src)]=str(new)
cmd.append(str(manor/'ManorObservation.cs'))

subprocess.run(cmd,check=True)
sources={x:r.digest(Path(x)) for x in cmd if x.endswith('.cs')}
refs={x.split(':',1)[1]:r.digest(Path(x.split(':',1)[1])) for x in cmd if x.startswith('/reference:')}
review=dict(dll=str(dll),sha256=r.digest(dll),sources=sources,references=refs)
for path in (dest/'review.json',here/'raw/observer.json'):path.write_text(json.dumps(review,indent=2))
print(len(sources),len(refs),r.digest(dll))
