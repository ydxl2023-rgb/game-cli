"""Independent final9 targeted actual loading-label sample; no completed return-gameplay route."""
from pathlib import Path
import importlib.util,json,sys,time,shutil
sys.argv=[__file__,"loading-literal"]
p=Path(__file__).resolve().parent.parent/"independent-final2/run.py"
s=importlib.util.spec_from_file_location("loading_literal",p);r=importlib.util.module_from_spec(s);s.loader.exec_module(r)
r.HERE=Path(__file__).resolve().parent
r.start_play()
checkpoint=json.loads(r.probe("Backup"));r.save("backup",checkpoint)
capture=None
try:
    r.probe("Prepare",True);r.call("MiniwowTaskProbe","EnterGame");time.sleep(5)
    r.select(natural=True);r.wait_depart()
    before=r.observe("before");assert before["gold"]==19000 and not before["attempt"]
    capture=r.CLIENT/r.call("MiniwowBattleVisualCapture","Begin")
    (r.HERE/"source.txt").write_text(str(capture),encoding="utf8")
    r.call("BattlePassageView","ReturnToTown")
    r.call("BattlePassageView","TickReturn",.4)
    time.sleep(.2)
    actual=json.loads(r.call("MiniwowBattleResultSetup","RuntimeAudit"));r.save("formatting",actual)
    label=next(n for n in actual["screenNodes"] if n["name"]=="LoadingLabel")
    assert label["text"]=="\u8f7d\u5165\u4e2d...",label
    r.shot("loading-current");time.sleep(.8)
    after=r.observe("after");assert after["gold"]==19000 and not after["attempt"]
    assert all(before[k]==after[k] for k in ["gold","attempt","passed","receipts","claimed","whistles"])
    errors=r.cli("console","--type","error","--count","8");r.save("console",errors);assert errors["totalCount"]==0,errors
finally:
    try:
        if capture:r.end_capture();shutil.copyfile(capture/"frames.tsv",r.HERE/"frames.tsv")
    finally:r.restore(checkpoint)
if capture:
    s=importlib.util.spec_from_file_location("encoding",r.HERE.parent/"record.py");m=importlib.util.module_from_spec(s);s.loader.exec_module(m);m.encode(capture,r.HERE)
r.save("result",{"passed":True,"scope":"targeted actual loading presentation only","textCodepoints":[ord(c) for c in label["text"]],"noFightCommitted":True})
print("actual loading literal sample passed")
