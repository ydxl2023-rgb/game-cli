"""Independent live recruitment boundary checks against one frozen candidate; no product edits."""
import copy
import hashlib
import json
from pathlib import Path
import sys
import time
import traceback
from s2_runner import AcceptanceSession, check_manifest, read_json, open_recruit, wait_button, assert_draw

ROOT = Path(__file__).resolve().parents[3]
MANIFEST = ROOT / "client/Library/GameCLI/MultiPartyBattle/s2-recruit-candidate-01/manifest.json"
PROTECTION = ROOT / "client/Library/GameCLI/MultiPartyBattle/s0-baseline/protection.json"
BASE = ROOT / "tools/chapter-two/acceptance/candidate04/fresh-final-01"
OBSERVER = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/observer-059-01/ChapterTwoObserver.dll"


def ledger(state):
    saved = state["save"]
    return {key: saved[key] for key in ["items", "recruit", "heroGold", "heroGoldById", "receipts",
                                      "passedStages", "assemblies", "blacksmith"]}


def load_observer(session):
    session.call("System.Reflection.Assembly", "LoadFrom", str(OBSERVER))


def launch(session, name, source, change=None):
    if session.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true":
        session.call("MiniwowSessionProbe", "Return")
        session.wait_read(lambda: session.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true", "Login")
    source_preferences = read_json(source)
    preferences = copy.deepcopy(source_preferences)
    village = json.loads(preferences["home.homeentity.village"])
    if change:
        change(village)
        preferences["home.homeentity.village"] = json.dumps(village, ensure_ascii=False)
    target = session.output / (name + "-input.json")
    target.write_text(json.dumps(preferences, ensure_ascii=False, indent=2), encoding="utf8")
    session.save(name + "-input-provenance", {"source": str(source), "sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
        "boundaryMutation": bool(change), "changedKeys": [key for key in preferences if preferences[key] != source_preferences[key]],
        "scope": "isolated capability input; no natural parent-chapter or I01 claim"})
    session.call("MiniwowPrebattleProbe", "RestoreUser", str(target))
    # Return keeps the plugin's existing Home entity alive. Reload the plugin after
    # installing a different isolated archive rather than observing its old cache.
    session.full_restart()
    load_observer(session)
    observed = session.record(name + "-start")
    if change:
        assert observed["save"]["items"] == village["items"], "Isolated inventory was not actually installed."
        for key in ["randomState", "randomInitialized"]:
            if key in village["recruit"]:
                assert observed["save"]["recruit"][key] == village["recruit"][key]
    return observed


def open_horn(session):
    session.save("position-" + str(time.monotonic_ns()), json.loads(session.call("MiniwowFacilityProbe", "PlaceAtResident", 60004)))
    time.sleep(1.5)
    session.save("horn-raycast-" + str(time.monotonic_ns()), json.loads(session.call("MiniwowFacilityProbe", "InspectButton", "HornClick")))
    open_recruit(session, ["HornClick"])


def ack(session):
    wait_button(session, "ResultCloseClick", 35)
    session.click("ResultCloseClick")
    wait_button(session, "DrawClick")


def run(session):
    results = {}
    base = BASE / "third-chapter-boundary-preferences.json"
    initial = launch(session, "legacy", base)
    assert initial["save"]["recruit"]["regularCount"] == 1
    old = read_json(base)
    old_village = json.loads(old["home.homeentity.village"])
    for key in ["items", "passedStages", "receipts", "assemblies", "heroGold"]:
        assert initial["save"][key] == old_village[key], key
    assert {129, 133, 139} == set(initial["save"]["recruit"]["heroes"])
    old_wallets = initial["save"]["heroGoldById"]
    session.full_restart()
    load_observer(session)
    restored = session.record("legacy-full-restart")
    assert restored["save"]["heroGoldById"] == old_wallets
    assert restored["save"]["recruit"]["regularCount"] == 1
    results["legacy"] = "old count, ownership, balances, receipts preserved; migration wallets persist"
    open_horn(session)
    before_cancel = session.record("before-cancel")
    session.click("CloseClick")
    after_cancel = session.record("after-cancel")
    assert ledger(before_cancel) == ledger(after_cancel)
    assert after_cancel["input"]
    results["cancel"] = "unpaid page close commits no recruitment state and restores input"

    def exact_duplicate(saved):
        saved["items"]["81001"] = 1
        saved["recruit"]["randomInitialized"] = True
        saved["recruit"]["randomState"] = 8
    launch(session, "exact-duplicate", base, exact_duplicate)
    open_horn(session)
    before = session.record("duplicate-before")
    session.click("DrawClick")
    first = session.record("duplicate-committed")
    outcome = assert_draw(before, first)
    assert outcome["resultHero"] == 139 and outcome["fragments"] == 10 and not outcome["newHero"]
    for token in [outcome["token"], "r-independent-new-while-pending"]:
        session.save("pending-retry-" + token, json.loads(session.call("MiniwowRecruitTransactionProbe", "RetryOperation", token)))
        assert ledger(session.observe()) == ledger(first)
    wait_button(session, "ResultCloseClick", 35)
    visible = json.loads(session.call("ChapterTwoObserver", "Snapshot"))
    session.save("duplicate-visible-ui", visible)
    assert any(row["name"] == "ResultFragmentText" and "10" in row["text"] for row in visible["texts"])
    session.capture("duplicate139-result")
    session.full_restart()
    load_observer(session)
    after_restart = session.record("duplicate-pending-full-restart")
    assert ledger(after_restart) == ledger(first)
    wait_button(session, "ResultCloseClick", 20)
    session.capture("duplicate-result-after-restart")
    ack(session)
    after_ack = session.record("duplicate-acknowledged")
    assert after_ack["save"]["recruit"]["pendingCall"] == 0
    for token in [outcome["token"], "r-independent-new-insufficient"]:
        session.save("after-ack-retry-" + token, json.loads(session.call("MiniwowRecruitTransactionProbe", "RetryOperation", token)))
        assert ledger(session.observe()) == ledger(after_ack)
    session.click("DrawClick")
    insufficient = session.record("zero-whistle-actual-draw-rejected")
    assert ledger(insufficient) == ledger(after_ack)
    session.capture("zero-whistle-actual-feedback")
    results["exactInsufficientDuplicatePendingRestart"] = outcome

    def new_and_retry(saved):
        saved["items"]["81001"] = 2
        saved["recruit"]["randomInitialized"] = True
        saved["recruit"]["randomState"] = 4
    launch(session, "new-and-retry", base, new_and_retry)
    open_horn(session)
    before = session.record("new-before")
    session.click("DrawClick")
    first = session.record("new127-committed")
    outcome = assert_draw(before, first)
    assert outcome["resultHero"] == 127 and outcome["newHero"]
    ack(session)
    before_retry = session.record("new127-acknowledged")
    session.call("MiniwowRecruitTransactionProbe", "RetryOperation", outcome["token"])
    assert ledger(session.observe()) == ledger(before_retry)
    session.click("DrawClick")
    second = session.record("new-legitimate-second-committed")
    second_outcome = assert_draw(before_retry, second)
    session.call("MiniwowRecruitTransactionProbe", "RetryAcknowledgement", outcome["token"])
    assert ledger(session.observe()) == ledger(second), "Late old acknowledgement cleared a new pending result."
    wait_button(session, "ResultCloseClick", 35)
    session.capture("new-legitimate-second-result")
    ack(session)
    results["retryAndNew"] = {"first": outcome, "second": second_outcome}
    return results


if __name__ == "__main__":
    assert "--run" in sys.argv, "Run only following explicit M Unity handoff."
    candidate = check_manifest(MANIFEST)
    session = AcceptanceSession("059-boundaries", PROTECTION)
    print(str(session.output), flush=True)
    try:
        session.save("candidate-before", candidate)
        session.start()
        result = run(session)
        errors = session.cli("console", "--type", "error", "--count", "80")
        session.save("console", errors)
        assert errors["totalCount"] == 0
        session.save("observations-result", result)
    except Exception:
        session.save("failure", {"traceback": traceback.format_exc()})
        try:
            session.record("failure-state")
            session.capture("failure")
        except Exception:
            pass
        raise
    finally:
        session.finish()
        session.save("candidate-after", check_manifest(MANIFEST))
        session.save("s0-user-restored", __import__("protect").verify(session.original_protection))
    session.save("scoped-result", {"passed": True, "observations": result,
                                  "scope": "R02/R03/R04/R05 and legacy R06 subcases; not final 33-case acceptance"})
