"""Run scoped independent S2 evidence through protected sessions and actual UI clicks.

This script does not install synthetic game progress or mark a work order done. A fixture
must be supplied with its provenance. Run only after M transfers the shared Unity lease.
"""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import sys
import time
import traceback

ROOT = Path(__file__).resolve().parents[3]
CLIENT = ROOT / "client"
sys.path.insert(0, str(ROOT / "tools/chapter-one-closeout"))
from session import Session
import protect


def read_json(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))


def check_manifest(path):
    manifest = read_json(path)
    identity = read_json(CLIENT / "ProjectSettings/GameCLIProject.json")
    assert manifest["identity"] == identity, "Candidate belongs to another Unity project."
    changed = []
    for row in manifest["files"]:
        target = ROOT / row["path"]
        actual = hashlib.sha256(target.read_bytes()).hexdigest() if target.is_file() else None
        if actual != row["sha256"]:
            changed.append(row["path"])
    assert not changed, {"candidateChanged": changed}
    return {"path": str(path), "sha256": hashlib.sha256(Path(path).read_bytes()).hexdigest(),
            "fileCount": len(manifest["files"]), "changed": changed}


class AcceptanceSession(Session):
    """Reuse Session's native protection, VideoStartupGuard and raw CLI records."""

    def __init__(self, label, original_protection):
        self.output = CLIENT / "Library/GameCLI/MultiPartyBattle/acceptance" / (
            datetime.datetime.now().strftime("%Y%m%d-%H%M%S") + "-" + label)
        self.output.mkdir(parents=True, exist_ok=False)
        self.original_protection = read_json(original_protection)
        protect.verify(self.original_protection)
        self.protection = protect.capture()
        self.backup = None
        self.save("protection", self.protection)

    def record(self, name):
        value = self.observe()
        self.save(name, value)
        return value

    def full_restart(self):
        self.cli("run", "stop")
        self.wait_read(lambda: not (state := self.cli("run", "status"))["isPlaying"]
                       and not state["isPlayingOrWillChangePlaymode"], "full Stop complete", 30)
        self.cli("run", "play")
        # The existing viewport probe also restores this Editor session's approved
        # runInBackground setting. A full Play restart resets that runtime value.
        for attempt in range(4):
            try:
                self.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
                break
            except RuntimeError as error:
                if not any(message in str(error) for message in ["The operation was canceled", "A task was canceled"]) or attempt == 3:
                    raise
                self.save("restart-resolution-idempotent-retry-" + str(time.monotonic_ns()), {
                    "attempt": attempt, "error": str(error),
                    "scope": "Only idempotent viewport environment call canceled by Editor domain transition; no business retry"})
                time.sleep(.5)
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
                       "Login ready after full restart", 45)
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
                       "Home ready after full restart", 45)


def wait_button(session, name, timeout=25):
    return session.wait(lambda: session.call("MiniwowIncomeRecruitProbe", "IsButtonReady", name).lower()
                        == "true", "raycast-ready button " + name, timeout)


def open_recruit(session, buttons):
    for name in buttons:
        session.click(name)
    deadline = time.monotonic() + 30
    while time.monotonic() < deadline:
        if session.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "DrawClick").lower() == "true":
            return
        names = {item["name"] for item in session.observe()["buttons"] if item["interactable"]}
        for name in ["RecruitCloseClick", "RecruitClick", "ContinueClick"]:
            if name in names and session.call("MiniwowChapterProbe", "ClickButton", name).lower() == "true":
                break
        time.sleep(.3)
    raise RuntimeError("Real recruitment entrance did not expose DrawClick.")


def ownership(saved):
    return {saved["heroId"]} | set(saved["recruit"]["heroes"])


def assert_draw(before, after):
    old = before["save"]
    new = after["save"]
    previous = old["recruit"]
    current = new["recruit"]
    assert current["regularCount"] == previous["regularCount"] + 1
    assert new["items"].get("81001", 0) == old["items"].get("81001", 0) - 1
    result = current["pendingCall"]
    assert result in ({139} if previous["regularCount"] == 0 else {127, 139, 143})
    token = current["pendingCallReceipt"]
    assert token and token not in previous["callReceipts"]
    assert set(current["callReceipts"]) == set(previous["callReceipts"]) | {token}
    source = next(row for row in read_json(ROOT / "research/config-study/tables/tbhero.json")
                  if row["ID"] == result)
    duplicate = result in ownership(old)
    assert current["pendingCallNewHero"] == (not duplicate)
    assert ownership(new) == ownership(old) | {result}
    chips = source["TranslateChip"] if duplicate else 0
    assert current["pendingCallFragments"] == chips
    chip_key = str(source["ChipID"])
    assert new["items"].get(chip_key, 0) == old["items"].get(chip_key, 0) + chips
    return {"token": token, "resultHero": result, "newHero": not duplicate, "fragments": chips}


def reveal_and_acknowledge(session, label):
    # Wait for the authored reveal naturally; a UI skip may be tested separately.
    wait_button(session, "ResultCloseClick", 35)
    session.capture("recruit-result-" + label)
    session.click("ResultCloseClick")
    session.wait(lambda: session.observe()["save"]["recruit"]["pendingCall"] == 0,
                 "result presentation acknowledged", 10)
    wait_button(session, "DrawClick")


def run_recruit(session, arguments):
    open_recruit(session, arguments.entry_buttons)
    before = session.record("recruit-before")
    assert before["save"]["items"].get("81001", 0) >= 2, "Use a documented legal input with at least two whistles."
    assert before["save"]["recruit"]["pendingCall"] == 0
    session.capture("recruit-before")
    session.click("DrawClick")
    first = session.record("recruit-first-committed")
    first_result = assert_draw(before, first)
    if arguments.mode == "pending-restart":
        session.full_restart()
        restored = session.record("recruit-pending-after-full-restart")
        assert restored["save"]["recruit"] == first["save"]["recruit"]
        assert restored["save"]["items"] == first["save"]["items"]
        assert ownership(restored["save"]) == ownership(first["save"])
        reveal_and_acknowledge(session, "restored")
        return {"case": "R04", "scope": "pending result full restart, not all R04 cancel branches",
                "first": first_result}
    reveal_and_acknowledge(session, "first")
    acknowledged = session.record("recruit-first-acknowledged")
    session.click("DrawClick")
    second = session.record("recruit-second-committed")
    second_result = assert_draw(acknowledged, second)
    assert first_result["token"] != second_result["token"]
    reveal_and_acknowledge(session, "second")
    final = session.record("recruit-two-calls-acknowledged")
    assert final["save"]["recruit"]["regularCount"] == before["save"]["recruit"]["regularCount"] + 2
    assert final["save"]["items"].get("81001", 0) == before["save"]["items"].get("81001", 0) - 2
    return {"case": "R01", "scope": "two legal UI requests; R02/R03/R05/R06 require their own branches",
            "first": first_result, "second": second_result}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path, required=True)
    parser.add_argument("--protection", type=Path, required=True)
    parser.add_argument("--fixture", type=Path, required=True)
    parser.add_argument("--fixture-origin", required=True)
    parser.add_argument("--mode", choices=["two-calls", "pending-restart"], required=True)
    parser.add_argument("--entry-buttons", nargs="*", default=["TaskClick"])
    parser.add_argument("--place-at-resident", type=int,
                        help="Explicit position-only fixture for a scoped UI check, never natural I01 evidence.")
    parser.add_argument("--run", action="store_true", help="Use only after M transfers exclusive shared Unity access.")
    arguments = parser.parse_args()
    candidate = check_manifest(arguments.manifest.resolve(strict=True))
    fixture = arguments.fixture.resolve(strict=True)
    assert arguments.fixture_origin.strip(), "Fixture provenance is mandatory."
    if not arguments.run:
        print(json.dumps({"candidate": candidate, "fixture": str(fixture),
                          "scope": "preflight only; no Unity operation, no case passed"}, ensure_ascii=False))
        return
    session = AcceptanceSession("s2-" + arguments.mode, arguments.protection)
    print(str(session.output), flush=True)
    try:
        session.save("candidate-before", candidate)
        session.save("fixture-source", {"path": str(fixture), "sha256": hashlib.sha256(fixture.read_bytes()).hexdigest(),
                                        "origin": arguments.fixture_origin, "scope": "S2 isolated input, not final I01"})
        session.start()
        session.call("MiniwowPrebattleProbe", "RestoreUser", str(fixture))
        session.call("MiniwowSessionProbe", "ClickStart")
        session.wait_read(lambda: session.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
                          "actual Home readiness", 45)
        if arguments.place_at_resident:
            session.save("position-only-fixture", json.loads(session.call(
                "MiniwowFacilityProbe", "PlaceAtResident", arguments.place_at_resident)))
            time.sleep(2)
        if "HornClick" in arguments.entry_buttons:
            session.save("entry-raycast", json.loads(session.call(
                "MiniwowFacilityProbe", "InspectButton", "HornClick")))
        result = run_recruit(session, arguments)
        console = session.cli("console", "--type", "error", "--count", "80")
        session.save("console-before-restore", console)
        assert console["totalCount"] == 0
        session.save("case-observations", {"status": "observed", "candidate": candidate, **result})
    except Exception:
        session.save("failure", {"status": "failed", "traceback": traceback.format_exc()})
        try:
            session.record("failure-state")
            session.capture("failure")
        except Exception as error:
            session.save("failure-observer", {"error": str(error)})
        raise
    finally:
        session.finish()
        session.save("s0-user-restored", protect.verify(session.original_protection))
        session.save("candidate-after", check_manifest(arguments.manifest))
    session.save("case-result", {"status": "passed", "candidate": candidate, **result})


if __name__ == "__main__":
    main()
