from pathlib import Path
import subprocess, json, time, sys
stage = sys.argv[1]
dst=Path(__file__).resolve().parent
log=dst/(stage+'.jsonl')
def cli(*args):
 proc=subprocess.run(["client/Library/UnityCLI/UnityCLI.exe","--project","./client","--format","json",*args],capture_output=True,encoding="utf8",timeout=100)
 with log.open("a",encoding="utf8") as f: print(json.dumps(dict(args=args,stdout=proc.stdout,stderr=proc.stderr),ensure_ascii=False),file=f)
 reply=json.loads(proc.stdout)
 if not reply["ok"]:raise RuntimeError(reply)
 return reply["data"]
def call(t,m,*a):return cli("call","--invoke-type",t,"--invoke-member",m,"--args-json",json.dumps(a))["returnSummary"]
def p(m,*a):return call("MiniwowFirstBattleProbe",m,*a)
def q(m):return call("MiniwowBattleSessionProbe",m)
def obs():return json.loads(q("Observe"))
def play():
 cli("run","play")
 time.sleep(2)
 call("MiniwowHomeProbe","SetResolution",720,1600)
 for _ in range(20):
  if json.loads(p("Diagnose"))["chapters"]:return
  time.sleep(.6)
 raise RuntimeError("startup did not load chapter table")
def stop():cli("run","stop");time.sleep(1.5)
def enter():call("MiniwowTaskProbe","EnterGame");time.sleep(6)
def click(m):assert call("MiniwowHospitalProbe","Click",m+"Click").lower()=="true"
def select_gather():
 call("MiniwowRecruitProbe","RepeatOpen");time.sleep(.6)
 for m in ["Stage","Select","Gather"]:click(m);time.sleep(.18)
 time.sleep(2.8)
def start():
 select_gather()
 depart()
def depart():
 for _ in range(30):
  try:
   state=json.loads(call("MiniwowFacilityProbe","InspectButton","DepartClick"))
  except RuntimeError as err:
   if "Sequence contains no matching element" not in str(err):raise
   time.sleep(.25)
   continue
  if state["active"] and state["interactable"]:
   click("Depart")
   wait_rooms()
   return
  time.sleep(.25)
 diagnostics=obs()
 cli("console","--type","error","--count","10")
 raise RuntimeError(f"Gathering never enabled departure: {diagnostics}")
def wait_rooms():
 for _ in range(32):
  state=obs()
  if state["rooms"]==3 and state["current"]:return
  time.sleep(.45)
 raise RuntimeError("The three rooms were not ready")
def finish(prev):
 for _ in range(90):
  s=obs()
  if s["attempt"] and s["attempt"]!=prev:return s
  time.sleep(.65)
 raise RuntimeError("session did not commit")
def shot(name):
 import shutil
 from PIL import Image
 unique=f"native1-{stage}-{name}-{time.monotonic_ns()}"
 image=Path("client/Library/MW024")/(unique+".png")
 call("MiniwowBattleSessionProbe","Capture",unique)
 for _ in range(40):
  if image.exists() and image.stat().st_size>0:break
  time.sleep(.15)
 with Image.open(image) as captured:
  captured.load()
  width,height=captured.size
 shutil.copyfile(image,dst/(unique+".png"))
 with (dst/"captures.jsonl").open("a",encoding="utf8") as output:
  print(json.dumps(dict(stage=stage,case=name,file=unique+".png",width=width,height=height)),file=output)
 assert (width,height)==(720,1600),(width,height)
def restore(before):
 p("Restore")
 try:
  actual=q("Fingerprint")
 finally:
  stop()
 assert actual==before,(actual,before)
def verify_cancel():
 def visible():
  data=json.loads(call("MiniwowBattleDeploymentProbe","Inspect"))
  return sorted((w["path"],w["source"]) for w in data["world"] if w["renderer"] and w["active"])
 town=visible()
 select_gather()
 deployed=visible()
 shot("gather-before-cancel")
 assert len([item for item in deployed if item[0].startswith("NativeGathering/Hero")])==3,deployed
 assert call("MiniwowHospitalProbe","Click","GatherBack").lower()=="true"
 time.sleep(1.5)
 restored=visible()
 assert restored==town,(town,restored)
 state=obs()
 assert not state["attempt"] and not state["passed"] and state["gold"]==19000
def verify(healthy):
 play()
 before=q("Fingerprint")
 p("Backup")
 try:
  p("Prepare",healthy);enter()
  town=obs()
  if healthy:
   verify_cancel()
   rs=json.loads(q("Rosters"));assert all(rs[k] for k in ["missing","unowned","duplicate","healing","identical"]),rs
   if stage=="replay":
    replay=json.loads(q("Replay"))
    a,b=replay["normal"],replay["fast"]
    assert a["trace"]==b["trace"] and a["finished"] and b["finished"]
    assert a["held"] and b["held"] and a["elapsedFrames"]>b["elapsedFrames"]
    assert a["trace"][0]["hp"][str(replay["effects"][0]["targets"][0]["instanceId"])]==replay["effects"][1]["targets"][0]["health"]
    return
   if stage=="rapid":
    q("FailLoad");time.sleep(.8)
    failed=obs();assert not failed["active"] and not failed["attempt"] and failed["cameras"]==town["cameras"]
    result=json.loads(q("Reenter"));assert result["wasLoading"] and result["retained"]
    time.sleep(1);depart(); live=obs();assert live["current"] and live["active"]==result["nextAttempt"] and live["rooms"]==3
    q("Close");time.sleep(1);closed=obs();assert not closed["attempt"] and closed["cameras"]==town["cameras"]
    return
  start();time.sleep(.7)
  active=obs();assert active["rooms"]==3 and not active["passed"] and active["gold"]==19000 and not active["attempt"],active
  click("Continue")
  shot("battle" if healthy else "weakened")
  s=finish(None)
  assert s["wins"]==(3 if healthy else 1) and s["gold"]==19000 and not s["claimed"]
  assert bool(s["passed"])==healthy and s["whistles"]==(3 if healthy else 0)
  report=json.loads(p("Report"))["battle"]
  health=[lane["encounters"][-1]["rounds"][-1]["actions"][-1]["heroHp"] for lane in report["formation"]]
  assert health==([65,58,44] if healthy else [0,0,44]),health
  shot("victory" if healthy else "loss")
  (dst/(stage+"-report.json")).write_text(p("Report"),encoding="utf8");first=q("KeepFirst")
  click("Continue");time.sleep(4.5)
  home=obs();assert home["rooms"]==0 and home["cameras"]==town["cameras"] and json.loads(home["town"])["homeReady"]
  if healthy:
   click("Task");time.sleep(.4)
   assert obs()["gold"]==19400
   p("RepeatClaim");assert obs()["gold"]==19400
  start();time.sleep(.5);click("Continue");second=finish(first)
  late=json.loads(q("LateFirst"));assert not late["accepted"] and json.loads(late["observed"])["attempt"]==second["attempt"]
  assert len(second["receipts"])==2 and second["whistles"]==(3 if healthy else 0)
  click("Continue");time.sleep(4.5);stop();play();enter()
  reload=obs();assert reload["attempt"]==second["attempt"] and reload["gold"]==(19400 if healthy else 19000)
  if healthy:p("RepeatClaim");assert obs()["gold"]==19400
 finally:
  restore(before)
if stage=="compile":
 cli("compile","--wait");print(cli("console","--type","error","--count","12"))
elif stage in ("healthy","weak","replay","rapid"):verify(stage!="weak")
elif stage=="legacy":
 play();before=q("Fingerprint");p("Backup")
 try:
  attempt=q("InstallLegacy");enter();s=obs();assert s["attempt"]==attempt and s["actions"] and s["claimed"] and s["gold"]==19400 and 101001 in s["passed"]
  p("RepeatClaim");assert obs()["gold"]==19400
 finally:
  restore(before)




elif stage=="load":
 play();before=q("Fingerprint");p("Backup")
 try:
  p("Prepare",True);enter();baseline=obs();q("InvalidModel");time.sleep(1.5)
  fault=json.loads(q("Retirement"));v=json.loads(fault["view"])
  assert fault["destroyed"] and not v["active"] and not v["attempt"] and v["rooms"]==0 and v["cameras"]==baseline["cameras"]
  cli("console","--type","error","--count","12")
  r=json.loads(q("Reenter"));time.sleep(1);depart();overlap=obs()
  assert overlap["active"]==r["nextAttempt"] and [p["participant"]["modelId"] for p in overlap["liveRoster"]]==[129,125,133]
  click("Continue");end=finish(None);assert end["attempt"]==r["nextAttempt"] and end["gold"]==19000
  report=json.loads(p("Report"))["battle"]
  assert [lane["encounters"][-1]["rounds"][-1]["actions"][-1]["heroHp"] for lane in report["formation"]]==[54,29,44]
  click("Continue");time.sleep(.8);out=obs();assert out["rooms"]==0 and out["cameras"]==baseline["cameras"]
 finally:
  restore(before)












