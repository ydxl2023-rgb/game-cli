"""Detached TaskEntity state and real localized-width checks, separate from the full route."""
from pathlib import Path
import importlib.util
import json
import shutil
import sys
import time

sys.argv = [__file__, "task"]
path = Path(__file__).resolve().parent.parent / "independent-final2/run.py"
spec = importlib.util.spec_from_file_location("task_route", path)
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = Path(__file__).resolve().parent


def snapshot(label):
    value = json.loads(r.call("IndependentMapTask", "Snapshot"))
    r.save(label, value)
    return value


def check(value, state):
    assert value["projectedStatus"] == state and value["liveStatus"] == "Active"
    assert value["liveProgress"] == 0 and value["gold"] == baseline["gold"]
    assert value["durableJsonHash"] == baseline["durableJsonHash"]
    assert value["text"] == value["expectedText"]
    visible = state not in ["Claimed", "null"]
    assert value["visible"] == visible and value["selfActive"] == visible
    if not visible:
        return
    complete = state in ["Completed", "Claiming"]
    assert value["font"].endswith("fangzhenglanting.ttf") and value["fontSize"] == 30
    assert value["outlineOrShadowCount"] == 0 and not value["resizeTextForBestFit"]
    assert all(abs(a-b)<.00001 for a,b in zip(value["color"],[39/255,19/255,12/255,1]))
    assert abs(value["labelWidth"] - value["preferredWidth"]) < .02
    assert abs(value["rootSize"][0] - value["preferredWidth"] - 130.5) < .02
    assert abs(value["rootSize"][1] - 105) < .02
    assert value["labelPosition"] == [97.5,-30]
    assert value["icon"]["path"] == "Assets/Data/Widgets/Common/Icons/hub_button_14_0.png"
    assert value["icon"]["position"] == [25.5,-19.5] and value["icon"]["size"] == [54,58.5]
    tint = [162/255,124/255,58/255,1] if complete else [165/255,146/255,111/255,1]
    assert all(abs(a-b)<.00001 for a,b in zip(value["icon"]["color"],tint))
    assert value["backing"]["path"].endswith("common_bg_13_4.png" if complete else "common_bg_13_2.png")
    assert value["backing"]["type"] == "Sliced"
    assert all(abs(a-b)<.02 for a,b in zip(value["backing"]["size"],value["rootSize"]))
    assert value["backing"]["border"] == ([34,32,33,32] if complete else [34,34,33,31])
    assert value["tick"]["visible"] == complete
    assert value["tick"]["path"] == "Assets/Data/Widgets/Common/Icons/common_icon_4.png"
    assert value["tick"]["position"] == [39,-39] and value["tick"]["size"] == [55.5,46.5]


r.start_play()
checkpoint = json.loads(r.probe("Backup"))
r.save("backup", checkpoint)
capture = None
try:
    r.probe("Prepare", True)
    r.call("MiniwowTaskProbe", "EnterGame")
    time.sleep(5)
    r.call("System.Reflection.Assembly", "LoadFrom", str(r.HERE / "IndependentMapTask.dll"))
    capture = r.CLIENT / r.call("MiniwowBattleVisualCapture", "Begin")
    (r.HERE / "source.txt").write_text(str(capture), encoding="utf8")
    r.click("TaskClick")
    time.sleep(.3)
    assert r.call("MiniwowTaskGuideProbe", "ClickGuide", "Main/MainPage/ExploreBtn").lower() == "true"
    time.sleep(1.3)
    baseline = snapshot("actual-active")
    check(baseline,"Active")
    r.shot("actual-active")
    for state in ["Active","Completed","Claiming","Claimed","null","Active"]:
        r.call("IndependentMapTask", "Sample", state, 60111)
        time.sleep(.2)
        check(snapshot("synthetic-"+state+"-"+str(time.monotonic_ns())),state)
        r.shot("synthetic-"+state)
    tasks = json.loads((r.CLIENT/"Assets/Data/Jsons/Excels/TaskConfig.bytes").read_text(encoding="utf8"))["data"]
    language = json.loads((r.CLIENT/"Assets/Data/Jsons/Excels/LanguageConfig.bytes").read_text(encoding="utf8"))["data"]
    choices = [(int(key),language.get(str(row["Description"]),"")) for key,row in tasks.items()
               if row["FinishValue"]>0]
    choices = [row for row in choices if row[1] and not any(c in row[1] for c in "\r\n<>[]")]
    choices.sort(key=lambda row:len(row[1]))
    widths = []
    for label,(key,text) in zip(["short","long"],[choices[0],choices[-1]]):
        r.call("IndependentMapTask", "Sample", "Active", key)
        time.sleep(.2)
        value = snapshot("synthetic-width-"+label)
        check(value,"Active")
        widths.append(value["rootSize"][0])
        r.shot("synthetic-width-"+label)
    assert widths[1]>widths[0], widths
    r.call("IndependentMapTask", "RestoreActual")
    time.sleep(.2)
    check(snapshot("actual-restored"),"Active")
    r.click("CloseClick",retry=True)
    errors = r.cli("console","--type","error","--count","12")
    r.save("console",errors)
    assert errors["totalCount"]==0,errors
finally:
    try:
        if capture:
            r.end_capture()
            shutil.copyfile(capture/"frames.tsv",r.HERE/"frames.tsv")
    finally:
        r.restore(checkpoint)
if capture:
    spec = importlib.util.spec_from_file_location("encode",r.HERE.parent/"record.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    module.encode(capture,r.HERE)
r.save("result-status",{"passed":True,"states":["Active","Completed","Claiming","Claimed","null"],
                        "syntheticTaskStates":True,"claimTransactionPerformed":False})
print("independent TaskCom states/geometry/width/persistence passed")
