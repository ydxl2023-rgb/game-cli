"""Independent final acceptance, through real controls with retained raw evidence."""
from pathlib import Path
import hashlib
import importlib.util
import json
import shutil
import subprocess
import sys
import time

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[4]
CLIENT = ROOT / "client"
CLI = CLIENT / "Library/UnityCLI/UnityCLI.exe"
stage = sys.argv[1]
recording_ended = False


def cli(*args):
    run = subprocess.run([str(CLI), "--project", str(CLIENT), "--format", "json", *args],
                         capture_output=True, encoding="utf8", timeout=100)
    with (HERE / (stage + ".jsonl")).open("a", encoding="utf8") as log:
        log.write(json.dumps({"time": time.time(), "args": args,
                              "stdout": run.stdout, "stderr": run.stderr}, ensure_ascii=False) + "\n")
    response = json.loads(run.stdout)
    if not response["ok"]:
        raise RuntimeError(response)
    return response["data"]


def call(cls, method, *args):
    return cli("call", "--invoke-type", cls, "--invoke-member", method,
               "--args-json", json.dumps(args))["returnSummary"]


def probe(method, *args):
    return call("MiniwowFirstBattleProbe", method, *args)


def independent(method, *args):
    return call("MiniwowBattleSessionProbe", method, *args)


def save(name, value):
    (HERE / (stage + "-" + name + ".json")).write_text(json.dumps(value, indent=2), encoding="utf8")


def observe(name=None):
    value = json.loads(independent("Observe"))
    if name:
        save(name, value)
    return value


def button(name):
    return json.loads(call("MiniwowFacilityProbe", "InspectButton", name))


def click(name, retry=False):
    deadline = time.monotonic() + (12 if retry else 0)
    while True:
        try:
            if call("MiniwowHospitalProbe", "Click", name).lower() == "true":
                return
        except RuntimeError as error:
            if not retry or not any(text in str(error) for text in
                                    ("obscured", "Sequence contains no matching element")):
                raise
        if not retry or time.monotonic() >= deadline:
            raise RuntimeError("Control could not be raycast: " + name)
        time.sleep(.15)


def wait_depart():
    deadline = time.monotonic() + 15
    while time.monotonic() < deadline:
        try:
            data = button("DepartClick")
            if data["active"] and data["interactable"]:
                return
        except RuntimeError as error:
            if "Sequence contains no matching element" not in str(error):
                raise
        time.sleep(.18)
    raise RuntimeError("Deployment did not become ready")


def depart():
    wait_depart()
    click("DepartClick", retry=True)
    deadline = time.monotonic() + 15
    while time.monotonic() < deadline:
        data = observe()
        if data["current"] and data["rooms"] == 3:
            return data
        time.sleep(.3)
    raise RuntimeError("Three actual rooms never became ready")


def select(gather=True, natural=False):
    if natural:
        click("TaskClick")
        time.sleep(.4)
        assert call("MiniwowTaskGuideProbe", "ClickGuide", "Main/MainPage/ExploreBtn").lower() == "true"
        time.sleep(1.5)
    else:
        call("MiniwowRecruitProbe", "RepeatOpen")
        time.sleep(.5)
    click("StageClick", retry=True)
    time.sleep(.6)
    click("SelectClick", retry=True)
    time.sleep(.4)
    if natural:
        click("StageBackClick", retry=True)
        time.sleep(.5)
        shot("map-bottom")
        click("StageClick", retry=True)
        time.sleep(.6)
        click("FourthStageDrop", retry=True)
        time.sleep(.5)
        shot("locked-reward")
        click("DropTipClose", retry=True)
        time.sleep(.3)
    if gather:
        click("GatherClick", retry=True)


def shot(name):
    key = "final2-" + stage + "-" + name + "-" + str(time.monotonic_ns())
    independent("Capture", key)
    source = CLIENT / "Library/MW024" / (key + ".png")
    for _ in range(45):
        if source.exists() and source.stat().st_size:
            break
        time.sleep(.1)
    from PIL import Image
    with Image.open(source) as image:
        image.load()
        assert image.size == (720, 1600), image.size
    shutil.copyfile(source, HERE / (stage + "-" + name + ".png"))


def inspect(name):
    data = json.loads(call("MiniwowBattleDeploymentProbe", "Inspect"))
    save(name, data)
    assert data["render"] == {"width": 720, "height": 1600}
    party = [actor for actor in data["world"] if actor["renderer"]
             and any(key in actor["source"] for key in ("20025", "20029", "20033"))]
    assert len(party) == 3 and len({actor["source"] for actor in party}) == 3
    assert all("NativeGathering" in actor["path"].split("/") for actor in party)
    assert not any(any(key in actor["source"] for key in ("20025", "20029", "20033"))
                   for actor in data["graphics"])
    return data


def settle(previous=None):
    deadline = time.monotonic() + 130
    while time.monotonic() < deadline:
        data = observe()
        if data["attempt"] and data["attempt"] != previous:
            return data
        time.sleep(.6)
    raise RuntimeError("Battle did not commit")


def town(baseline):
    deadline = time.monotonic() + 10
    while time.monotonic() < deadline:
        data = observe()
        if not data["active"] and data["rooms"] == 0 and json.loads(data["town"])["homeReady"]:
            assert data["cameras"] == baseline["cameras"], data
            return data
        time.sleep(.25)
    raise RuntimeError("Town did not resume")


def start_play():
    cli("run", "play")
    time.sleep(2)
    save("console-before-clear", cli("console", "--type", "error", "--count", "12"))
    call("UnityEditor.LogEntries", "Clear")
    call("MiniwowHomeProbe", "SetResolution", 720, 1600)
    for _ in range(30):
        if json.loads(probe("Diagnose"))["chapters"]:
            return
        time.sleep(.3)
    raise RuntimeError("Configuration did not load")


def restore(checkpoint):
    probe("Restore")
    actual = independent("Fingerprint")
    cli("run", "stop")
    for _ in range(30):
        if not cli("run", "status")["isPlaying"]:
            break
        time.sleep(.15)
    assert actual == checkpoint["fingerprint"], (actual, checkpoint)


def end_capture():
    global recording_ended
    call("MiniwowBattleVisualCapture", "End")
    for _ in range(40):
        if call("MiniwowBattleVisualCapture", "Ready").lower() == "true":
            break
        time.sleep(.1)
    recording_ended = True


def gameplay(healthy):
    baseline = observe("baseline")
    select(natural=healthy)
    wait_depart()
    if healthy:
        time.sleep(2)
    inspect("gather")
    shot("gather")
    active = depart()
    assert not active["passed"] and active["gold"] == 19000 and not active["attempt"]
    shot("battle")
    if not healthy:
        click("ContinueClick")
    result = settle()
    save("result", result)
    assert result["wins"] == (3 if healthy else 1) and result["gold"] == 19000
    assert not result["claimed"] and bool(result["passed"]) == healthy
    report = json.loads(probe("Report"))["battle"]
    save("report", report)
    health = [lane["encounters"][-1]["rounds"][-1]["actions"][-1]["heroHp"]
              for lane in report["formation"]]
    assert health == ([65, 58, 44] if healthy else [0, 0, 44]), health
    time.sleep(1)
    shot("result")
    first = independent("KeepFirst")
    click("ContinueClick")
    home = town(baseline)
    assert home["gold"] == 19000
    shot("return")
    if healthy:
        click("TaskClick")
        time.sleep(.4)
        assert observe()["gold"] == 19400
        probe("RepeatClaim")
        assert observe()["gold"] == 19400
        end_capture()
    select()
    depart()
    click("ContinueClick")
    second = settle(first)
    late = json.loads(independent("LateFirst"))
    assert not late["accepted"] and json.loads(late["observed"])["attempt"] == second["attempt"]
    assert len(second["receipts"]) == 2
    click("ContinueClick")
    town(baseline)
    cli("run", "stop")
    time.sleep(1)
    start_play()
    call("MiniwowTaskProbe", "EnterGame")
    time.sleep(5)
    loaded = observe("reloaded")
    assert loaded["attempt"] == second["attempt"] and loaded["gold"] == (19400 if healthy else 19000)
    if healthy:
        probe("RepeatClaim")
        assert observe()["gold"] == 19400


def party_edit():
    baseline = observe("baseline")
    rosters = json.loads(independent("Rosters"))
    save("eligibility", rosters)
    assert all(rosters[key] for key in ("missing", "unowned", "duplicate", "healing", "identical"))
    assert json.loads(rosters["observed"])["gold"] == baseline["gold"]
    freeze = json.loads(independent("DeploymentFreeze"))
    save("freeze", freeze)
    assert freeze["unchanged"] and freeze["originalUnchanged"]
    assert freeze["attempt"] == freeze["originalAttempt"]
    assert freeze["ruleVersion"] == freeze["originalRuleVersion"] and freeze["remaining"] == 2
    freeze_again = json.loads(independent("DeploymentFreeze"))
    assert freeze_again["ruleVersion"] == freeze["ruleVersion"]
    assert freeze_again["formation"] == freeze["formation"]
    select()
    wait_depart()
    before = observe("gather-baseline")
    original_attempt = before["active"]
    inspect("before-edit")
    time.sleep(1)
    for number in range(4):
        click("Member0", retry=True)
        control = button("HeroSwap")
        save("swap-control-" + str(number), control)
        texts = json.loads(call("MiniwowBattleFidelitySetup", "InspectTexts"))
        save("texts-" + str(number), texts)
        if number < 3:
            assert control["active"] and control["interactable"]
            click("HeroSwap", retry=True)
            wait_depart()
            after = observe("swap-after-" + str(number))
            assert after["active"] == original_attempt and not after["attempt"]
            assert after["gold"] == 19000 and not after["receipts"]
            inspect("party-" + str(number))
            shot("swap-" + str(number))
            time.sleep(.7)
        else:
            assert control["active"] and not control["interactable"]
            shot("exhausted")
            click("HeroOperationClose", retry=True)
    active = depart()
    save("live-roster", active)
    assert active["active"] == original_attempt
    expected_models = [133, 129, 125]
    assert [row["participant"]["modelId"] for row in active["liveRoster"]] == expected_models
    assert [row["participant"]["health"] for row in active["liveRoster"]] == [100, 89, 71]
    for row in active["liveRoster"]:
        source = {125: "20025", 129: "20029", 133: "20033"}[row["participant"]["modelId"]]
        assert source in row["skeleton"]
    click("ContinueClick")
    result = settle()
    assert result["attempt"] == original_attempt
    report = json.loads(probe("Report"))["battle"]
    save("edited-report", report)
    displayed = sorted(report["formation"], key=lambda lane: lane["displayOrder"])
    assert [lane["hero"]["modelId"] for lane in displayed] == expected_models
    assert [lane["hero"]["health"] for lane in displayed] == [100, 89, 71]
    shot("edited-result")
    click("StatsClick0", retry=True)
    shot("edited-stats")
    click("StatsClose", retry=True)
    click("ContinueClick")
    town(baseline)


def boundary():
    baseline = observe("baseline")
    select()
    old = json.loads(independent("RememberEntrance"))
    assert old["wasLoading"]
    click("GatherBack", retry=True)
    select()
    time.sleep(.3)
    late = json.loads(independent("LateEntrance"))
    save("late", late)
    assert late["old"] == old["attempt"] and late["nextAttempt"] != old["attempt"]
    assert late["retained"] and late["contextBound"]
    state = json.loads(late["observed"])
    assert not state["attempt"] and not state["receipts"] and state["gold"] == 19000
    active = depart()
    assert active["active"] == late["nextAttempt"]
    independent("Close")
    town(baseline)
    track = json.loads(independent("Replay"))
    save("track", track)
    normal, fast = track["normal"], track["fast"]
    assert all(row["finished"] and row["pausedTrack"] and row["held"] for row in (normal, fast))
    assert normal["trace"] == fast["trace"] and normal["elapsedFrames"] > fast["elapsedFrames"]


def fault_cleanup():
    baseline = observe("baseline")
    select(gather=False)
    attempted = independent("InvalidEntranceModel")
    save("injected", {"attempt": attempted})
    deadline = time.monotonic() + 20
    while time.monotonic() < deadline:
        retirement = json.loads(independent("Retirement"))
        state = json.loads(retirement["view"])
        if retirement["destroyed"] and retirement["stopped"] and state["rooms"] == 0 and not state["active"]:
            break
        time.sleep(.3)
    else:
        raise RuntimeError("Failed model entrance was not retired")
    save("retirement", retirement)
    assert not state["attempt"] and not state["receipts"] and state["gold"] == 19000
    assert state["cameras"] == baseline["cameras"]
    select()
    depart()
    independent("Close")
    town(baseline)


def main():
    start_play()
    checkpoint = json.loads(probe("Backup"))
    save("backup", checkpoint)
    capture = None
    try:
        if stage == "legacy":
            attempt = independent("InstallLegacy")
        else:
            probe("Prepare", stage != "weak")
            if stage == "party":
                village_key = "home.homeentity.village"
                fixture = json.loads(call("UnityEngine.PlayerPrefs", "GetString", village_key))
                fixture["healthPercent"] = 71
                fixture["recruit"]["health"]["129"] = 89
                call("UnityEngine.PlayerPrefs", "SetString", village_key, json.dumps(fixture))
                call("UnityEngine.PlayerPrefs", "Save")
        call("MiniwowTaskProbe", "EnterGame")
        time.sleep(5)
        if stage in ("strong", "party"):
            capture = CLIENT / call("MiniwowBattleVisualCapture", "Begin")
            (HERE / (stage + "-source.txt")).write_text(str(capture), encoding="utf8")
        if stage in ("strong", "weak"):
            gameplay(stage == "strong")
        elif stage == "party":
            party_edit()
        elif stage == "boundary":
            boundary()
        elif stage == "fault":
            fault_cleanup()
        elif stage == "legacy":
            state = observe("loaded")
            assert state["attempt"] == attempt and state["actions"] and state["claimed"]
            assert state["gold"] == 19400 and 101001 in state["passed"]
            probe("RepeatClaim")
            assert observe()["gold"] == 19400
        errors = cli("console", "--type", "error", "--count", "12")
        save("console", errors)
        if stage == "fault":
            assert errors["totalCount"] > 0 and "2147483647" in json.dumps(errors), errors
        else:
            assert errors["totalCount"] == 0, errors
    finally:
        if capture:
            if not recording_ended:
                end_capture()
            shutil.copyfile(capture / "frames.tsv", HERE / (stage + "-frames.tsv"))
        restore(checkpoint)
    if capture:
        specification = importlib.util.spec_from_file_location("record", str(HERE.parent / "record.py"))
        module = importlib.util.module_from_spec(specification)
        specification.loader.exec_module(module)
        viewing = HERE / (stage + "-capture")
        viewing.mkdir(exist_ok=True)
        module.encode(capture, viewing)
    save("result-status", {"passed": True, "stage": stage})
    print("passed", stage)


if __name__ == "__main__":
    main()
