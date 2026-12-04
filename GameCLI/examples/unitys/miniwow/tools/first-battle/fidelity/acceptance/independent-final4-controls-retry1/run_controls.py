from pathlib import Path
import sys,importlib.util,json,time,shutil
sys.argv=[__file__,"controls"]
p=Path(__file__).resolve().parent.parent/"independent-final2/run.py"
spec=importlib.util.spec_from_file_location("controls_route",p);r=importlib.util.module_from_spec(spec);spec.loader.exec_module(r)
r.HERE=Path(__file__).resolve().parent
r.start_play();checkpoint=json.loads(r.probe("Backup"));r.save("backup",checkpoint)
capture=None
try:
 r.probe("Prepare",True);r.call("MiniwowTaskProbe","EnterGame");time.sleep(5)
 r.call("System.Reflection.Assembly","LoadFrom",str(r.HERE/"IndependentMapControls.dll"))
 capture=r.CLIENT/r.call("MiniwowBattleVisualCapture","Begin");(r.HERE/"source.txt").write_text(str(capture))
 for cycle in range(2):
  if cycle==0:
   r.click("TaskClick");time.sleep(.3);assert r.call("MiniwowTaskGuideProbe","ClickGuide","Main/MainPage/ExploreBtn").lower()=="true"
  else:r.call("MiniwowRecruitProbe","RepeatOpen")
  samples=[]
  for i in range(12):
   state=json.loads(r.call("IndependentMapControls","Snapshot"));samples.append(state)
   if state["entranceTime"]>1.05:break
   time.sleep(.035)
  r.save("cycle-"+str(cycle),samples)
  state=samples[-1]
  assert state["width"]==720 and state["height"]==1600
  for key,size,center,scale in [("close",[81.2,67.2],[60,1529],.7),("region",[238,94.35],[360,1520.5],.85)]:
   actual=state[key]
   assert actual["active"] and all(abs(a-b)<.15 for a,b in zip(actual["screenSize"],size)),actual
   assert all(abs(a-b)<.15 for a,b in zip(actual["screenCenterFromTop"],center)),actual
   assert all(abs(a-scale)<.001 for a in actual["localScale"]),actual
  assert state["fontSize"]==69 and state["fontPath"].endswith("hanyijingkai.ttf")
  assert all(abs(a-b)<.001 for a,b in zip(state["color"],[1,1,1,1]))
  assert all(abs(a-b)<.001 for a,b in zip(state["outlineColor"],[125/255,18/255,18/255,1]))
  assert state["outlineDistance"]==[3,-3]
  r.shot("stable-"+str(cycle));r.click("CloseClick",retry=True);time.sleep(.2)
 errors=r.cli("console","--type","error","--count","12");r.save("console",errors);assert errors["totalCount"]==0,errors
finally:
 if capture:
  r.end_capture();shutil.copyfile(capture/"frames.tsv",r.HERE/"frames.tsv")
 r.restore(checkpoint)
if capture:
 spec=importlib.util.spec_from_file_location("encode",r.HERE.parent/"record.py");m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m);m.encode(capture,r.HERE)
r.save("result-status",{"passed":True,"cycles":2});print("independent footer geometry/style/clicks passed")
