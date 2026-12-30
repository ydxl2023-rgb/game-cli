import sys,json,hashlib
sys.path.insert(0,'tools/relic-system/closeout')
from time_stage import *
origin=r.parent/'Continuous/Plunder-R5Main/20261217-085710-a7bf465a/checkpoints/00170.json'
report=db.stage(origin,r/'isolated-closeout-day1','6947128b80b8179ff31224373f93842644613c81887d385e865cc0edae0cd302')
file=r/'isolated-closeout-day1/home.homeentity.village.json'
v=json.loads(file.read_bytes())
x=v['explore']['createdDayTicks']
assert x==639327744000000000
y=x+16*864000000000
assert file.read_bytes().count(str(x).encode())>=1
import re
data,n=re.subn(rb'("createdDayTicks"\s*:\s*)639327744000000000',lambda m:m[1]+str(y).encode(),file.read_bytes())
v['explore']['createdDayTicks']=y
assert n==1 and v==json.loads(data)
file.write_bytes(data)
(safe/'day1.json').write_text(json.dumps(dict(source=report,diff={'explore.createdDayTicks':[x,y]},staged=db.digest(file))))
src=r/'trial-d76a9beea7b84eb194ac7a72a18f48bf/ready/miniwow.db'
assert db.digest(src)=='21947c9db2b9dd770f9e228acee5584abf995650a210e049ce8c15db77f3fdb6'
f,_=db.duplicate(src,r/'isolated-closeout-trial')
(safe/'trial.json').write_text(json.dumps(dict(parent=str(src),source=db.digest(src),staged=db.digest(f))))
print(db.digest(f))
