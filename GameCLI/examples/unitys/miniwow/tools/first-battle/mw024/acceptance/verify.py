from pathlib import Path
import subprocess, json, time, sys
stage = sys.argv[1]
dst=Path("tools/first-battle/mw024/acceptance")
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
 call("MiniwowHomeProbe","SetResolution",1080,1920)
 for _ in range(20):
  if json.loads(p("Diagnose"))["chapters"]:return
  time.sleep(.6)
 raise RuntimeError("startup did not load chapter table")
def stop():cli("run","stop");time.sleep(1.5)
def enter():call("MiniwowTaskProbe","EnterGame");time.sleep(6)
def click(m):assert call("MiniwowHospitalProbe","Click",m+"Click").lower()=="true"
def start():
 call("MiniwowRecruitProbe","RepeatOpen");time.sleep(.6)
 for m in ["Stage","Select","Gather"]:click(m);time.sleep(.18)
def finish(prev):
 for _ in range(90):
  s=obs()
  if s["attempt"] and s["attempt"]!=prev:return s
  time.sleep(.65)
 raise RuntimeError("session did not commit")
def shot(name):
 import shutil
 image=Path("Library/MW024")/(name+".png")
 image=Path("Library/MW024")/("independent-"+name+".png")
 call("MiniwowBattleSessionProbe","Capture","independent-"+name)
 for _ in range(30):
  if (Path("client")/image).exists():break
  time.sleep(.15)
 shutil.copyfile(Path("client")/image, dst/(name+".png"))
def verify(healthy):
 play()
 before=q("Fingerprint")
 p("Backup")
 try:
  p("Prepare",healthy);enter()
  town=obs()
  if healthy:
   rs=json.loads(q("Rosters"));assert all(rs[k] for k in ["missing","unowned","duplicate","healing","identical"]),rs
   replay=json.loads(q("Replay"))
   a,b=replay["normal"],replay["fast"]
   assert a["trace"]==b["trace"] and a["finished"] and b["finished"]
   assert a["held"] and b["held"] and a["elapsedFrames"]>b["elapsedFrames"]
   assert a["trace"][0]["hp"][str(replay["effects"][0]["targets"][0]["instanceId"])]==replay["effects"][1]["targets"][0]["health"]
   q("FailLoad");time.sleep(.8)
   failed=obs();assert not failed["active"] and not failed["attempt"] and failed["cameras"]==town["cameras"]
   result=json.loads(q("Reenter"));assert result["wasLoading"] and result["retained"]
   time.sleep(3); live=obs();assert live["current"] and live["active"]==result["nextAttempt"] and live["rooms"]==3
   q("Close");time.sleep(1);closed=obs();assert not closed["attempt"] and closed["cameras"]==town["cameras"]
  start();time.sleep(.7)
  active=obs();assert active["rooms"]==3 and not active["passed"] and active["gold"]==19000 and not active["attempt"],active
  click("Continue")
  shot("battle" if healthy else "weakened")
  s=finish(None)
  assert s["wins"]==(3 if healthy else 1) and s["gold"]==19000 and not s["claimed"]
  assert bool(s["passed"])==healthy
  shot("victory" if healthy else "loss")
  first=q("KeepFirst")
  click("Continue");time.sleep(.6)
  home=obs();assert home["rooms"]==0 and home["cameras"]==town["cameras"] and json.loads(home["town"])["homeReady"]
  if healthy:
   click("Task");time.sleep(.4)
   assert obs()["gold"]==19400
   p("RepeatClaim");assert obs()["gold"]==19400
  start();time.sleep(.5);click("Continue");second=finish(first)
  late=json.loads(q("LateFirst"));assert not late["accepted"] and json.loads(late["observed"])["attempt"]==second["attempt"]
  assert len(second["receipts"])==2
  click("Continue");stop();play();enter()
  reload=obs();assert reload["attempt"]==second["attempt"] and reload["gold"]==(19400 if healthy else 19000)
  if healthy:p("RepeatClaim");assert obs()["gold"]==19400
 finally:
  p("Restore");assert q("Fingerprint")==before;stop()
if stage=="compile":
 cli("compile","--wait");print(cli("console","--type","error","--count","12"))
elif stage in ("healthy","weak"):verify(stage=="healthy")
elif stage=="legacy":
 play();before=q("Fingerprint");p("Backup")
 try:
  attempt=q("InstallLegacy");enter();s=obs();assert s["attempt"]==attempt and s["actions"] and s["claimed"] and s["gold"]==19400 and 101001 in s["passed"]
  p("RepeatClaim");assert obs()["gold"]==19400
 finally:
  p("Restore");assert q("Fingerprint")==before;stop()




elif stage=="load":
 play();before=q("Fingerprint");p("Backup")
 try:
  p("Prepare",True);enter();baseline=obs();q("InvalidModel");time.sleep(1.5)
  fault=json.loads(q("Retirement"));v=json.loads(fault["view"])
  assert fault["destroyed"] and not v["active"] and not v["attempt"] and v["rooms"]==0 and v["cameras"]==baseline["cameras"]
  cli("console","--type","error","--count","12")
  r=json.loads(q("Reenter"));time.sleep(2);overlap=obs()
  assert overlap["active"]==r["nextAttempt"] and [p["participant"]["modelId"] for p in overlap["liveRoster"]]==[129,125,133]
  click("Continue");end=finish(None);assert end["attempt"]==r["nextAttempt"] and end["gold"]==19000
  report=json.loads(p("Report"))["battle"]
  assert [lane["encounters"][-1]["rounds"][-1]["actions"][-1]["heroHp"] for lane in report["formation"]]==[54,29,44]
  click("Continue");time.sleep(.8);out=obs();assert out["rooms"]==0 and out["cameras"]==baseline["cameras"]
 finally:
  p("Restore");assert q("Fingerprint")==before;stop()
