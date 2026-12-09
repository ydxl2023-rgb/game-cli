"""Protected M checks for scoped fixes; system-boundary entry is not final natural acceptance."""
import hashlib
import importlib.util
import json
from pathlib import Path
import time
import traceback

specification = importlib.util.spec_from_file_location("party_smoke", Path(__file__).with_name("party-smoke.py"))
party = importlib.util.module_from_spec(specification)
specification.loader.exec_module(party)
PartySession = party.PartySession
restart = party.restart
snapshot = party.snapshot
ROOT = party.ROOT


def observe(session, name=None):
    value = json.loads(session.call("MiniwowChapterProbe", "Observe"))
    if name:
        session.save(name, value)
    return value


def load_input(session, path, label):
    session.save(label + "-origin", {"path": str(path),
        "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
        "modifiedGameplayFields": [], "scope": "M scoped input; not a final natural I01 claim"})
    if session.call("MiniwowPrebattleProbe", "IsLoginReady").lower() != "true":
        session.cli("run", "stop")
        session.wait_read(lambda: not session.cli("run", "status")["isPlaying"], "Stopped before input restore")
        session.cli("run", "play")
        session.wait_read(lambda: session.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
                          "normal Login before input restore")
        session.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
    session.call("MiniwowPrebattleProbe", "RestoreUser", str(path))
    restart(session)
    errors = session.cli("console", "--type", "error", "--count", "80")
    session.save(label + "-environment-console", errors)
    if errors["totalCount"]:
        assert errors["totalCount"] == errors["returnedCount"]
        assert all("Release of invalid GC handle. The handle is from a previous domain." in row["message"]
                   and not row.get("stackTrace") for row in errors["entries"])
        session.call("MiniwowUiAdaptationProbe", "ClearConsole")


def run(session):
    session.start()
    load_input(session, ROOT / "tools/chapter-two/acceptance/candidate04/fresh-final-01/fixture-preferences-before-restore.json",
               "resize-source")
    session.call("MiniwowHomeProbe", "ClickEntry", 402)
    session.wait_read(lambda: snapshot(session)["deploymentPages"] == 1, "actual source deployment")
    for height in [2400, 1920, 2160, 2340, 2400, 1920]:
        session.call("MiniwowHomeProbe", "SetResolution", 1080, height)
        time.sleep(.4)
    session.save("resize-graphics", json.loads(session.call("MiniwowPartyBattleProbe", "Graphics")))
    session.capture("resize-return1920")
    assert session.call("MiniwowPartyBattleProbe", "ClickHero", 139).lower() == "true"
    deployed = snapshot(session, "resize-actual139-added")
    assert len(deployed["village"]["deployment"]["slots"]) == 4
    session.click("CloseClick")

    prefix = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/20261204-162835-party-natural-I01-prefix/fixture-preferences.json"
    load_input(session, prefix, "real-prefix-source")
    initial = observe(session, "construction-before")
    assert next(row for row in initial["tasks"] if row["id"] == 60329)["status"] == "Claimed"
    assert initial["save"]["buildings"].get("60002", 0) == 0
    session.call("MiniwowUiPolishProbe", "Open", 10008)
    session.wait_read(lambda: json.loads(session.call("MiniwowBlacksmithProbe", "Snapshot"))["pages"] == 1,
                      "actual forge repair page")
    session.click("RepairClick")
    repaired = observe(session, "construction-after-real-repair")
    assert repaired["save"]["buildings"]["60002"] == 1
    assert repaired["save"]["items"]["70001"] == initial["save"]["items"]["70001"] - 1100
    assert repaired["tracked"] == 10010 and repaired["status"] == "Completed"
    assert 10010 not in repaired["save"]["receipts"]
    session.click("CloseClick")
    session.capture("construction-completed-hud")
    session.click("TaskClick")
    claimed = observe(session, "construction-after-real-claim")
    for item, amount in [(76002, 10), (81005, 100)]:
        assert claimed["save"]["items"][str(item)] == initial["save"]["items"].get(str(item), 0) + amount
    assert 10010 in claimed["save"]["receipts"]
    assert next(row for row in claimed["tasks"] if row["id"] == 10010)["status"] == "Claimed"
    session.capture("construction-real-reward-queue")
    time.sleep(4)
    session.call("MiniwowUiPolishProbe", "Open", 10008)
    session.wait_read(lambda: json.loads(session.call("MiniwowBlacksmithProbe", "Snapshot"))["pages"] == 1,
                      "reopened repaired forge")
    session.click("CloseClick")
    restart(session)
    restored = observe(session, "construction-restarted")
    for item in [76002, 81005]:
        assert restored["save"]["items"][str(item)] == claimed["save"]["items"][str(item)]
    assert next(row for row in restored["tasks"] if row["id"] == 10010)["status"] == "Claimed"
    errors = session.cli("console", "--type", "error", "--count", "80")
    session.save("console", errors)
    assert errors["totalCount"] == 0, errors
    session.save("result", {"passed": True, "independentAcceptance": False,
        "scope": "M resize + actual construction/claim/reopen/restart; declared facility system entry, no final natural I01"})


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
        import protect
        session.save("s0-user-restored", protect.verify(json.loads(
            (ROOT / "client/Library/GameCLI/MultiPartyBattle/s0-baseline/protection.json").read_text())))
