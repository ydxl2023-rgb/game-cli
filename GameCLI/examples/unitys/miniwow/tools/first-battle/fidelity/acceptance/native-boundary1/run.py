from pathlib import Path
import json, time, sys, runpy
here = Path(__file__).resolve().parent
stage = sys.argv[1]
helpers = runpy.run_path(str(here.parent/"native-round1/regression.py"),run_name="boundary_helpers") if stage not in ("replay","healthy","weak","rapid","legacy","load","compile") else None
p,q,call,click,obs,play,restore,enter,depart,cli=(helpers[k] for k in ("p","q","call","click","obs","play","restore","enter","depart","cli"))
cli.__globals__["log"]=here/(stage+".jsonl")
def select():
 call("MiniwowRecruitProbe","RepeatOpen")
 time.sleep(.55)
 click("Stage")
 time.sleep(.18)
 click("Select")
 time.sleep(.18)
def check_home(baseline):
 s=obs()
 assert s["rooms"]==0 and s["cameras"]==baseline["cameras"] and not s["active"] and not s["attempt"] and not s["passed"] and s["gold"]==19000 and not s["receipts"] and json.loads(s["town"])["homeReady"],s
def boundary():
 baseline=obs()
 select()
 click("Gather")
 previous=json.loads(q("RememberEntrance"))
 assert previous["wasLoading"]
 for _ in range(30):
  try:
   assert call("MiniwowHospitalProbe","Click","GatherBack").lower()=="true"
   break
  except RuntimeError as error:
   if "obscured: GatherBack" not in str(error):raise
   time.sleep(.12)
 else:raise RuntimeError("GatherBack remained obscured")
 select()
 click("Gather")
 time.sleep(.3)
 late=json.loads(q("LateEntrance"))
 assert late["old"]==previous["attempt"] and late["nextAttempt"]!=late["old"] and late["retained"] and late["contextBound"],late
 pending=json.loads(late["observed"])
 assert not pending["attempt"] and not pending["receipts"] and pending["gold"]==19000
 depart()
 active=obs()
 assert active["active"]==late["nextAttempt"] and active["rooms"]==3 and not active["attempt"] and active["progress"]!=[1,1,1]
 q("Close")
 time.sleep(.75)
 check_home(baseline)
 select()
 bad=q("InvalidEntranceModel")
 for _ in range(32):
  r=json.loads(q("Retirement"))
  if r["destroyed"] and r["stopped"]:break
  time.sleep(.25)
 assert r["destroyed"] and r["stopped"],r
 check_home(baseline)
 cli("console","--type","error","--count","10")
 select()
 click("Gather")
 depart()
 active=obs()
 assert active["active"]!=bad and active["current"] and active["rooms"]==3 and not active["attempt"]
 q("Close")
 time.sleep(.75)
 check_home(baseline)
def playback():
 data=json.loads(q("Replay")); a,b=data["normal"],data["fast"]
 assert all(x["finished"] and x["pausedTrack"] and x["pausedClip"] and x["held"] for x in (a,b)),[(x["pausedClip"],x["held"]) for x in (a,b)]
 assert a["trace"]==b["trace"] and a["elapsedFrames"]>b["elapsedFrames"]
 effects=data["effects"]
 assert len(effects[0]["targets"])==2 and len(effects[1]["targets"])==1
 assert a["trace"][0]["hp"][str(effects[0]["targets"][0]["instanceId"])]==effects[1]["targets"][0]["health"]
play()
before=q("Fingerprint")
p("Backup")
try:
 p("Prepare",True)
 enter()
 (boundary if stage=="entrance" else playback)()
finally:
 restore(before)
print("passed",stage)

