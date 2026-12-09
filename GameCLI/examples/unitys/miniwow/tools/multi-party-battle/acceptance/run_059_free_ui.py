"""Review free-hero compatibility and recruitment UI at supported viewport endpoints."""
import copy
import hashlib
import json
from pathlib import Path
import sys
import time
import traceback
from s2_runner import AcceptanceSession, check_manifest, wait_button, assert_draw
from run_059_boundaries import ROOT, BASE, OBSERVER, MANIFEST, PROTECTION, launch, open_horn, load_observer


def free_heroes(session):
    # Reconstruct only serialization from an actual retained observation. No task,
    # ownership or inventory value is invented. This remains an isolated checkpoint.
    source = BASE / "auto-claimed-60112.json"
    observed = json.loads(source.read_text(encoding="utf8"))
    template = json.loads((BASE / "third-chapter-boundary-preferences.json").read_text(encoding="utf8"))
    template["home.homeentity.village"] = json.dumps(observed["save"], ensure_ascii=False)
    status = {"Active": 0, "Completed": 1, "Claimed": 2, "Claiming": 3}
    tasks = {"chapterId": observed["chapter"], "tasks": [{**row, "status": status[row["status"]]}
             for row in observed["tasks"]]}
    template["task.taskcollectionentity.chapterid"] = json.dumps(tasks)
    target = session.output / "free-reconstructed-observation-input.json"
    target.write_text(json.dumps(template, ensure_ascii=False, indent=2), encoding="utf8")
    session.save("free-input-origin", {"source": str(source), "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(),
        "kind": "serialized retained actual60113 pre-free state; not new natural chapter execution",
        "conversion": "save retained; task enum names mapped to declared persisted values0/1/2/3; opening phase AwaitRecruit retained"})
    initial = launch(session, "free-heroes", target)
    assert initial["tracked"] == 60113 and initial["save"]["recruit"]["heroes"] == []
    for task_id, hero_id in [(60113, 129), (60114, 133)]:
        session.wait(lambda: session.observe()["tracked"] == task_id, "free task" + str(task_id), 30)
        session.click("TaskClick")
        until = time.monotonic() + 50
        while time.monotonic() < until:
            current = session.observe()
            if hero_id in current["save"]["recruit"]["heroes"]:
                session.save("free-hero-" + str(hero_id) + "-actual", current)
                break
            names = {row["name"] for row in current["buttons"] if row["interactable"]}
            for name in ["ContinueClick", "RecruitClick", "RecruitCloseClick"]:
                if name in names and session.call("MiniwowChapterProbe", "ClickButton", name).lower() == "true":
                    break
            time.sleep(.3)
        else:
            raise RuntimeError("Real free-hero interaction did not complete " + str(hero_id))
    final = session.record("free-heroes-final")
    assert set(final["save"]["recruit"]["heroes"]) == {129, 133}
    assert final["save"]["recruit"]["regularCount"] == initial["save"]["recruit"]["regularCount"] == 0
    assert not final["save"]["recruit"]["callReceipts"]
    assert final["save"]["items"].get("81001", 0) == initial["save"]["items"].get("81001", 0)
    assert final["save"]["items"].get("83010", 0) == initial["save"]["items"].get("83010", 0)
    session.full_restart()
    load_observer(session)
    restored = session.record("free-heroes-restart")
    assert restored["save"]["recruit"] == final["save"]["recruit"]
    return {"source": str(source), "received": [129, 133], "regularCount": 0, "restartPreserved": True}


def geometry(session, height, safe, required, label):
    session.call("MiniwowHomeProbe", "SetResolution", 1080, height)
    def settled():
        session.call("ChapterTwoObserver", "ApplySafeArea", safe)
        value = json.loads(session.call("ChapterTwoObserver", "Snapshot"))
        if value["width"] != 1080 or value["height"] != height:
            return None
        if all(any(row["name"] == name and row["interactable"] and row["hitOwnsCenter"]
                   for row in value["buttons"]) for name in required):
            return value
        return None
    value = session.wait(settled, "viewport " + label, 25)
    session.save(label + "-geometry", value)
    for name in required:
        row = next(row for row in value["buttons"] if row["name"] == name and row["hitOwnsCenter"])
        if name == "ResultCloseClick":
            continue  # Source full-screen dismiss area deliberately spans the root.
        assert row["minimum"][0] >= -1 and row["maximum"][0] <= 1081, row
        assert row["minimum"][1] >= (64 if safe else 0) - 1, row
        assert row["maximum"][1] <= height - (96 if safe else 0) + 1, row
    return value


def ui_review(session):
    launch(session, "ui-base", BASE / "third-chapter-boundary-preferences.json")
    open_horn(session)
    baseline = session.observe()["save"]["recruit"]
    checks = []
    for height, safe in [(1920, False), (1920, True), (2160, False), (2340, False), (2400, False), (2400, True)]:
        label = str(height) + ("-safe" if safe else "-full")
        geometry(session, height, safe, ["DrawClick", "CloseClick"], label)
        if height in [1920, 2400]:
            session.capture(label + "-main")
            session.click("CloseClick")
            assert session.observe()["input"]
            open_horn(session)
        assert session.observe()["save"]["recruit"] == baseline
        checks.append({"label": label, "geometry": True, "clickedCloseReopen": height in [1920, 2400]})
    before = session.record("ui-before-draw")
    session.click("DrawClick")
    committed = session.record("ui-draw-committed")
    outcome = assert_draw(before, committed)
    wait_button(session, "ResultCloseClick", 35)
    for height, safe in [(1920, False), (2400, True)]:
        label = "result-" + str(height) + ("-safe" if safe else "-full")
        geometry(session, height, safe, ["ResultCloseClick"], label)
        session.capture(label)
    session.click("ResultCloseClick")
    wait_button(session, "DrawClick")
    session.click("CloseClick")
    assert session.observe()["input"]
    session.call("ChapterTwoObserver", "ApplySafeArea", False)
    session.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
    return {"checks": checks, "actualDraw": outcome, "actualResultDismiss": True}


if __name__ == "__main__":
    assert "--run" in sys.argv, "Requires M's explicit shared Unity handoff."
    session = AcceptanceSession("059-free-ui", PROTECTION)
    print(session.output, flush=True)
    try:
        session.save("candidate-before", check_manifest(MANIFEST))
        session.start()
        result = {"free": free_heroes(session), "ui": ui_review(session)}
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
    session.save("scoped-result", {"passed": True, "results": result,
        "scope": "R06 free compatibility and recruitment viewport/real pointer evidence; visual review separate"})
