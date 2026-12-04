"""Development integration smoke with declared protected equipment inputs; not independent acceptance."""
import copy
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


class EquipmentSession(Session):
    def __init__(self):
        self.output = ROOT / "client/Library/GameCLI/MultiPartyBattle/development" / (
            datetime.datetime.now().strftime("%Y%m%d-%H%M%S") + "-equipment")
        self.output.mkdir(parents=True, exist_ok=False)
        self.protection = protect.capture()
        self.backup = None
        self.save("protection", self.protection)


def restart(session):
    session.cli("run", "stop")
    session.wait_read(lambda: not session.cli("run", "status")["isPlaying"], "Stopped")
    session.cli("run", "play")
    session.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
    session.wait_read(lambda: session.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true", "Login")
    session.call("MiniwowSessionProbe", "ClickStart")
    session.wait_read(lambda: session.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "Home")


def snapshot(session, label):
    value = json.loads(session.call("MiniwowBlacksmithProbe", "Snapshot"))
    session.save(label, value)
    return value


def run(session):
    source = ROOT / "tools/chapter-two/acceptance/candidate04/fresh-final-01/fixture-preferences-before-restore.json"
    preferences = json.loads(source.read_text(encoding="utf8"))
    fixture = copy.deepcopy(preferences)
    village = json.loads(fixture["home.homeentity.village"])
    village["buildings"]["60002"] = 1
    village["items"].update({"70001": 10000, "76001": 240, "76002": 100})
    village["heroGold"] = 113
    village.setdefault("heroGoldById", {})["129"] = 226
    village["blacksmith"] = {"nextId": 1, "shelf": [], "equipped": {}, "forged": {}, "sold": {}, "revenue": 0}
    fixture["home.homeentity.village"] = json.dumps(village)
    task_key = next(key for key, value in fixture.items() if isinstance(value, str) and '"tasks"' in value)
    tasks = json.loads(fixture[task_key])
    tasks["tasks"] = [row for row in tasks["tasks"] if row["id"] != 60329]
    # TaskEntity.cs declares Active=0, Completed=1, Claimed=2, Claiming=3.
    tasks["tasks"].append({"id": 60329, "progress": 1, "status": 2})
    fixture[task_key] = json.dumps(tasks)
    path = session.output / "isolated-equipment-input.json"
    path.write_text(json.dumps(fixture, ensure_ascii=False, indent=2), encoding="utf8")
    session.save("fixture-origin", {"source": str(source), "sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
        "changedKeys": [key for key in fixture if fixture[key] != preferences[key]],
        "scope": "protected declared capability inputs; no natural chapter or I01 claim",
        "staging": "60329 claimed and forge built, materials, personal balances; actual forge/sale uses UI"})
    session.start()
    session.call("MiniwowPrebattleProbe", "RestoreUser", str(path))
    restart(session)
    staging_console = session.cli("console", "--type", "error", "--count", "80")
    session.save("console-after-staging-before-business", staging_console)
    if staging_console["totalCount"]:
        assert all("Release of invalid GC handle. The handle is from a previous domain." in row["message"]
                   and not row.get("stackTrace") for row in staging_console["entries"]), staging_console
        session.call("MiniwowUiAdaptationProbe", "ClearConsole")
    session.save("console-business-baseline", session.cli("console", "--type", "error", "--count", "80"))
    session.call("MiniwowUiPolishProbe", "Open", 10008)
    session.wait_read(lambda: snapshot(session, "opened")["pages"] == 1, "forge page")
    for hero, recipe, equipment in [(125, 110001, 1), (129, 110002, 2)]:
        session.click("RecipesClick")
        assert session.call("MiniwowBlacksmithProbe", "ClickEntry", recipe, False).lower() == "true"
        session.click("ConfirmClick")
        session.wait(lambda: any(row["id"] == equipment for row in snapshot(session, "forged-" + str(hero))
                                ["village"]["blacksmith"]["shelf"]), "real equipment instance")
        session.click("HeroClick")
        time.sleep(.5)
        session.capture("buyers-" + str(hero))
        assert session.call("MiniwowEquipmentProbe", "ClickHeroEntry", hero).lower() == "true"
        assert session.call("MiniwowBlacksmithProbe", "ClickEntry", equipment, True).lower() == "true"
        session.click("ConfirmClick")
        session.wait(lambda: str(hero) in snapshot(session, "sold-" + str(hero))["village"]["blacksmith"]["equipped"],
                     "ownership commit")
        attributes = json.loads(session.call("MiniwowEquipmentProbe", "CaptureAttributes", hero))
        session.save("attributes-" + str(hero), attributes)
        assert attributes["attributes"]["equipmentIds"] == [equipment]
    state = snapshot(session, "completed")
    assert state["village"]["heroGold"] == 0
    assert state["village"]["heroGoldById"]["129"] == 113
    console = session.cli("console", "--type", "error", "--count", "40")
    session.save("console", console)
    assert console["totalCount"] == 0
    session.save("result", {"passed": True, "scope": "M development smoke, not independent acceptance"})


if __name__ == "__main__":
    session = EquipmentSession()
    print(str(session.output), flush=True)
    try:
        run(session)
    except Exception:
        session.save("failure", {"traceback": traceback.format_exc()})
        session.save("failure-console", session.cli("console", "--type", "error", "--count", "40"))
        raise
    finally:
        session.finish()
        session.save("console-after-stop", session.cli("console", "--type", "error", "--count", "40"))
        original = json.loads((ROOT / "client/Library/GameCLI/MultiPartyBattle/s0-baseline/protection.json").read_text())
        session.save("s0-user-restored", protect.verify(original))
