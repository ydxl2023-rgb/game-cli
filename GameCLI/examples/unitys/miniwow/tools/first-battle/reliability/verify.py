"""Run protected Unity play regressions for battle resource, snapshot and settlement ownership."""
from pathlib import Path
import datetime
import json
import subprocess
import time

ROOT = Path(__file__).resolve().parents[3]
CLIENT = ROOT / "client"
CLI = CLIENT / "Library/UnityCLI/UnityCLI.exe"
OUTPUT = CLIENT / "Library/GameCLI/BattleReliability" / datetime.datetime.now().strftime("%Y%m%d-%H%M%S")
OUTPUT.mkdir(parents=True, exist_ok=False)


def cli(*args):
    deadline = time.monotonic() + 30
    while True:
        process = subprocess.run([str(CLI), "--project", str(CLIENT), "--format", "json", *args],
                                 capture_output=True, encoding="utf-8", timeout=120)
        with (OUTPUT / "unity.jsonl").open("a", encoding="utf-8") as log:
            log.write(json.dumps({"args": args, "stdout": process.stdout, "stderr": process.stderr}, ensure_ascii=False) + "\n")
        response = json.loads(process.stdout) if process.stdout.strip() else None
        rejected = response and response.get("error", {}).get("code") == "unauthorized"
        transitioning = args[0] == "run" and response is None
        starting = any(method in args for method in ("Diagnose", "SetResolution")) and (response is None or not response["ok"])
        if (rejected or transitioning or starting) and time.monotonic() < deadline:
            time.sleep(.5)
            continue
        if response is None or not response["ok"]:
            raise RuntimeError(response or process.stderr)
        return response["data"]


def call(owner, method, *args):
    return cli("call", "--invoke-type", owner, "--invoke-member", method,
               "--args-json", json.dumps(args))["returnSummary"]


def probe(method, *args):
    return call("MiniwowFirstBattleProbe", method, *args)


def reliability(method, *args):
    return call("MiniwowBattleReliabilityProbe", method, *args)


def observe():
    return json.loads(call("MiniwowBattleSessionProbe", "Observe"))


def save(name, value):
    (OUTPUT / (name + ".json")).write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def wait_for(predicate, description, timeout=30):
    deadline = time.monotonic() + timeout
    while time.monotonic() < deadline:
        value = predicate()
        if value:
            return value
        time.sleep(.3)
    raise RuntimeError("Timed out: " + description)


def click(name):
    def attempt():
        try:
            return call("MiniwowHospitalProbe", "Click", name).lower() == "true"
        except RuntimeError as error:
            if any(text in str(error) for text in ("Sequence contains no matching element", "obscured")):
                return False
            raise
    wait_for(attempt, "click " + name)


def select(gather=True):
    call("MiniwowRecruitProbe", "RepeatOpen")
    click("StageClick")
    click("SelectClick")
    if gather:
        click("GatherClick")


def settled(previous=None):
    def read():
        state = observe()
        return state if state["attempt"] and state["attempt"] != previous else None
    return wait_for(read, "final battle settlement", timeout=240)


def return_to_town(baseline):
    click("ContinueClick")
    def read():
        state = observe()
        return state if not state["active"] and state["rooms"] == 0 else None
    state = wait_for(read, "release battlefield")
    assert state["cameras"] == baseline["cameras"], state
    assert json.loads(state["town"])["homeReady"], state
    return state


def scenario(healthy):
    label = "healthy" if healthy else "weak"
    backed_up = False
    try:
        cli("run", "play")
        time.sleep(2)
        call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
        wait_for(lambda: json.loads(probe("Diagnose")).get("chapters"), "configuration startup")
        wait_for(lambda: reliability("LoginReady").lower() == "true", "login startup", timeout=60)
        backup = json.loads(probe("Backup"))
        backed_up = True
        save(label + "-backup", backup)
        probe("Prepare", healthy)
        call("MiniwowTaskProbe", "EnterGame")
        wait_for(lambda: reliability("HomeReady").lower() == "true", "home ready")
        baseline = observe()
        save(label + "-baseline", baseline)
        if healthy:
            data = json.loads(reliability("DataChecks"))
            assert data["passed"], data
            save("data-checks", data)
            reliability("BeginResourceChecks")
            response = wait_for(lambda: (value if value != "running" else None)
                                if (value := reliability("ResourceStatus")) else None,
                                "resource completion tests")
            resources = json.loads(response)
            assert resources["passed"], resources
            save("resource-checks", resources)
            select(gather=False)
            reliability("ArmFightLoadFailure")
            try:
                click("GatherClick")
                def retired():
                    state = observe()
                    return state if not state["active"] and state["rooms"] == 0 else None
                failed = wait_for(retired, "failed widget retirement")
                assert not failed["active"] and not failed["attempt"] and failed["rooms"] == 0, failed
                assert failed["cameras"] == baseline["cameras"], failed
                save("real-widget-load-failure", failed)
            finally:
                reliability("DisarmFightLoadFailure")
            print("Resource failures, retries, callback ownership and data checks passed.", flush=True)

        select()
        if healthy:
            reliability("RemoveLiveConfiguration")
        try:
            before = observe()
            assert not before["passed"] and not before["attempt"] and before["gold"] == 19000, before
            click("DepartClick")
            wait_for(lambda: observe()["current"], "battle rooms ready")
            first = settled()
            assert first["wins"] == (3 if healthy else 1) and first["gold"] == 19000, first
            assert bool(first["passed"]) == healthy, first
            assert first["whistles"] == (3 if healthy else 0), first
            report = json.loads(probe("Report"))["battle"]
            assert report["formatVersion"] == 4, report
            save(label + "-normal-report", report)
            save(label + "-normal-settlement", first)
            print(label + " normal playback settled.", flush=True)
        finally:
            reliability("RestoreLiveConfiguration")
        call("MiniwowBattleSessionProbe", "KeepFirst")
        return_to_town(baseline)

        if healthy:
            select()
            click("DepartClick")
            wait_for(lambda: observe()["current"], "second battle rooms ready")
            click("ContinueClick")
            second = settled(first["attempt"])
            second_report = json.loads(probe("Report"))["battle"]
            assert second_report["formation"] == report["formation"], "Speed/configuration changed battle data."
            assert second_report["rewardCount"] == 0 and second["whistles"] == 3, second
            late = json.loads(call("MiniwowBattleSessionProbe", "LateFirst"))
            assert not late["accepted"] and json.loads(late["observed"])["attempt"] == second["attempt"], late
            save("healthy-fast-report", second_report)
            save("late-first-after-second", late)
            return_to_town(baseline)
            click("TaskClick")
            wait_for(lambda: observe()["gold"] == 19400, "manual task reward")
            probe("RepeatClaim")
            final = observe()
            assert final["gold"] == 19400 and final["whistles"] == 3, final
            save("manual-and-repeated-claim", final)
        save(label + "-console", cli("console", "--type", "error", "--count", "80"))
    finally:
        if backed_up:
            reliability("RestoreLiveConfiguration")
            reliability("DisarmFightLoadFailure")
            probe("Restore")
            fingerprint = call("MiniwowBattleSessionProbe", "Fingerprint")
            assert json.loads(fingerprint) == json.loads(backup["fingerprint"]), "Original preferences changed."
            save(label + "-restored", json.loads(fingerprint))
        cli("run", "stop")
    print(label + " scenario passed; original preferences restored.", flush=True)


if __name__ == "__main__":
    print("Evidence: " + str(OUTPUT), flush=True)
    scenario(True)
    scenario(False)
    save("result", {"passed": True, "healthy": True, "weak": True, "originalPreferencesRestored": True})
    print("All battle reliability regressions passed.", flush=True)
