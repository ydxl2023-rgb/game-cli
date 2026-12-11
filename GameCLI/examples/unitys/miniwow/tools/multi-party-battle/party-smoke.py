"""Protected M integration smoke; uses real deployment and battle controls, not independent acceptance."""
import datetime
import hashlib
import json
from pathlib import Path
import sys
import time
import traceback

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/chapter-one-closeout"))
from session import Session
import protect


class PartySession(Session):
    def __init__(self):
        self.output = ROOT / "client/Library/GameCLI/MultiPartyBattle/development" / (
            datetime.datetime.now().strftime("%Y%m%d-%H%M%S") + "-party")
        self.output.mkdir(parents=True, exist_ok=False)
        self.protection = protect.capture()
        self.backup = None
        self.save("protection", self.protection)


def snapshot(session, label=None):
    value = json.loads(session.call("MiniwowPartyBattleProbe", "Snapshot"))
    if label:
        session.save(label, value)
    return value


def restart(session):
    session.cli("run", "stop")
    session.wait_read(lambda: not session.cli("run", "status")["isPlaying"], "Stopped")
    session.cli("run", "play")
    session.wait_read(lambda: session.cli("run", "status")["isPlaying"], "Play Mode entered")
    for attempt in range(4):
        try:
            session.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
            break
        except RuntimeError as error:
            if "The operation was canceled" not in str(error) or attempt == 3:
                raise
            session.save("restart-resolution-retry-" + str(attempt), {"error": str(error),
                "scope": "idempotent environment resolution call canceled during Editor Play transition"})
            time.sleep(.5)
    session.wait_read(lambda: session.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true", "Login")
    session.call("MiniwowSessionProbe", "ClickStart")
    session.wait_read(lambda: session.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "Home")


def run(session):
    source = ROOT / "tools/chapter-two/acceptance/candidate04/fresh-final-01/fixture-preferences-before-restore.json"
    session.save("input-origin", {"source": str(source), "sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
        "changedGameplayFields": [], "scope": "retained natural checkpoint; M smoke, map opened at system boundary"})
    session.start()
    authoring = session.cli("console", "--type", "error", "--count", "100")
    session.save("authoring-console-before-business", authoring)
    if authoring["totalCount"]:
        assert authoring["totalCount"] == authoring["returnedCount"]
        assert all(("MissingComponentException" in row["message"] and "CanvasRenderer" in row["message"]
                    and "MiniwowBattleMemberHudSetup" in row["message"])
                   or ("Release of invalid GC handle. The handle is from a previous domain." in row["message"]
                       and not row.get("stackTrace")) for row in authoring["entries"]), authoring
        session.call("MiniwowUiAdaptationProbe", "ClearConsole")
    session.call("MiniwowPrebattleProbe", "RestoreUser", str(source))
    restart(session)
    staging = session.cli("console", "--type", "error", "--count", "80")
    session.save("console-before-business", staging)
    if staging["totalCount"]:
        assert all("Release of invalid GC handle. The handle is from a previous domain." in row["message"]
                   and not row.get("stackTrace") for row in staging["entries"]), staging
        session.call("MiniwowUiAdaptationProbe", "ClearConsole")
    initial = snapshot(session, "initial")
    assert initial["village"].get("deployment") is None
    session.save("real-heroes-entry", json.loads(session.call("MiniwowHomeProbe", "ClickEntry", 402)))
    session.wait_read(lambda: snapshot(session)["deploymentPages"] == 1, "actual deployment page")
    session.capture("deployment-before")
    session.wait_read(lambda: any(row["heroId"] == 139 for row in snapshot(session)["cards"]), "owned139 card")
    assert session.call("MiniwowPartyBattleProbe", "ClickHero", 139).lower() == "true"
    deployed = snapshot(session, "deployed")
    slots = deployed["village"]["deployment"]["slots"]
    assert len(slots) == 4 and len([row for row in slots if row["lane"] == 1]) == 2
    session.capture("deployment-four")
    session.click("CloseClick")
    session.call("MiniwowHomeProbe", "ClickEntry", 402)
    session.wait_read(lambda: snapshot(session)["deploymentPages"] == 1, "deployment reopened")
    assert snapshot(session)["village"]["deployment"]["slots"] == slots
    session.capture("deployment-reopened")
    session.click("CloseClick")
    session.call("MiniwowUiPolishProbe", "Open", 10011)
    session.click("StageClick")
    session.click("OldRoadClick")
    session.click("GatherClick")
    gathered = session.wait_read(lambda: value if (value := snapshot(session))["report"] else None,
                                "actual101002 report")
    session.save("gathered", gathered)
    report = gathered["report"]
    assert report["stageId"] == 101002 and report["ruleVersion"] == 3
    assert [len(row["members"]) for row in report["formation"]] == [2, 1, 1]
    assert report["won"], "Development input did not resolve to a genuine victory"
    session.capture("gathering-four")
    session.click("DepartClick")
    session.wait_read(lambda: len(snapshot(session)["rooms"]) == 3, "three actual battle rooms")
    time.sleep(1)
    session.capture("battle-four")
    session.click("ContinueClick")
    deadline = time.monotonic() + 240
    while True:
        value = snapshot(session)
        with (session.output / "playback.jsonl").open("a", encoding="utf8") as stream:
            stream.write(json.dumps(value, ensure_ascii=False) + "\n")
        if value["finished"]:
            break
        assert time.monotonic() < deadline, "Actual playback did not finish"
        time.sleep(1)
    session.save("finished", value)
    settled = value["village"]["lastFight"]
    assert settled["won"] and settled["stageId"] == 101002
    assert [(row["itemId"], row["amount"]) for row in settled["grantedRewards"]] == [(81001, 3), (70008, 100)]
    time.sleep(3)
    reward_audit = json.loads(session.call("MiniwowBattlePartyAudit", "AuditRewards"))
    session.save("victory-reward-audit", reward_audit)
    assert reward_audit["ok"], reward_audit
    session.capture("victory")
    session.save("victory-graphics", json.loads(session.call("MiniwowPartyBattleProbe", "Graphics")))
    session.click("ContinueClick")
    session.wait_read(lambda: not snapshot(session)["runtime"], "real return to Home")
    restart(session)
    restored = snapshot(session, "restarted")
    assert restored["village"]["deployment"] == value["village"]["deployment"]
    assert restored["village"]["lastFight"]["attemptId"] == settled["attemptId"]
    errors = session.cli("console", "--type", "error", "--count", "80")
    session.save("console", errors)
    assert errors["totalCount"] == 0, errors
    session.save("result", {"passed": True, "independentAcceptance": False,
        "scope": "M real deployment/101002 smoke; map boundary open does not prove final natural I01"})


if __name__ == "__main__":
    session = PartySession()
    print(session.output, flush=True)
    try:
        run(session)
    except Exception:
        session.save("failure", {"traceback": traceback.format_exc()})
        session.save("failure-console", session.cli("console", "--type", "error", "--count", "80"))
        try:
            session.capture("failure")
        except Exception:
            pass
        raise
    finally:
        session.finish()
        session.save("console-after-stop", session.cli("console", "--type", "error", "--count", "80"))
        original = json.loads((ROOT / "client/Library/GameCLI/MultiPartyBattle/s0-baseline/protection.json").read_text())
        session.save("s0-user-restored", protect.verify(original))
