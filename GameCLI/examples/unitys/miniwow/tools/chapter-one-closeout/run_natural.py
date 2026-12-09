"""Drive the first chapter from an isolated new player using real controls and normal timers."""
import argparse
import hashlib
import json
from pathlib import Path
import time
import traceback
from session import Session


def run(s, resume=None):
    if resume is None:
        checkpoint = str(s.output / "new-player-checkpoint.json")
        s.call("MiniwowPrebattleProbe", "PrepareReplay", checkpoint)
    else:
        # Only restore exact retained bytes from this actual new-player route, never synthesize progress.
        assert resume.name == "fixture-preferences.json"
        initial_path = resume.parent / "phase-Movie.json"
        initial = json.loads(initial_path.read_text(encoding="utf-8"))
        assert initial["phase"] == "Movie" and initial["save"]["heroId"] == 0
        assert not initial["save"]["buildings"] and not initial["save"]["receipts"]
        raw = resume.read_bytes()
        preferences = json.loads(raw)
        tasks = json.loads(preferences["task.taskcollectionentity.chapterid"])
        receipts = {row["id"]: row["status"] for row in tasks["tasks"]}
        assert tasks["chapterId"] == 1 and receipts[60113] == 0
        assert all(receipts[item] == 2 for item in (60001, 60002, 60003, 60004, 60101, 60102,
                                                   60103, 60104, 60105, 60106, 60112))
        s.save("exact-natural-continuation", {"source": str(resume.resolve()),
            "sha256": hashlib.sha256(raw).hexdigest(), "initialSnapshot": str(initial_path.resolve())})
        s.call("MiniwowPrebattleProbe", "RestoreUser", str(resume.resolve()))
        assert json.loads(s.call("MiniwowChapterProbe", "CapturePreferences")) == preferences
    s.call("MiniwowSessionProbe", "ClickStart")
    s.wait_read(lambda: s.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "Home opening readiness")

    def phase(expected, timeout=70):
        state = s.wait(lambda: (value if (value := s.observe())["phase"] == expected else None), expected, timeout)
        s.save("phase-" + expected, state)
        print("Phase " + expected, flush=True)
        if expected in ("Introduction", "Thanks", "HotelThanks", "AwaitRecruit"):
            time.sleep(.5)
        return state

    def task(expected, timeout=90):
        state = s.wait(lambda: (value if (value := s.observe())["tracked"] == expected else None), "task " + str(expected), timeout)
        s.save("task-" + str(expected), state)
        print("Task " + str(expected), flush=True)
        return state

    def done():
        return s.wait(lambda: (value if (value := s.observe())["status"] == "Completed" else None), "task completion", 180)

    def buttons():
        return {button["name"] for button in s.observe()["buttons"] if button["interactable"]}

    def close():
        if "CloseClick" in buttons():
            s.click("CloseClick")

    def claim():
        state = done()
        s.save("before-claim-" + str(state["tracked"]), state)
        if "ClaimClick" in buttons():
            s.click("ClaimClick")
        else:
            close()
            s.click("TaskClick")

    def buy(offer):
        s.click("TaskClick")
        s.wait(lambda: "SelectClick" in buttons(), "actual shop cards", 90)
        s.wait(lambda: s.call("MiniwowShopProbe", "ClickOffer", offer).lower() == "true", "offer " + str(offer), 90)
        s.click("ConfirmClick")
        claim()
        close()


    if resume is None:
        # The first movie is allowed to finish naturally; no movie-finished event is injected.
        phase("Movie")
        def actual_video():
            value = json.loads(s.call("MiniwowChapterProbe", "ObserveMovies"))
            s.save("opening-native-decoder", value)
            return value if value["movies"] and value["movies"][0]["isPlaying"] and value["movies"][0]["frame"] > 0 else None
        s.wait(actual_video, "actual opening video frames", 15)
        s.capture("opening-video-actual")
        phase("Introduction")
        s.click("DialogueSkipClick")
        phase("FetchWater")
        s.call("MiniwowOpeningProbe", "WalkToWater")
        assert phase("CarryWater")["water"] == 10
        s.click("TaskClick")
        phase("Thanks")
        s.click("DialogueSkipClick")
        claim()
        phase("FetchSecondWater")
        s.click("TaskClick")
        phase("CarryHotelWater")
        s.click("TaskClick")
        assert phase("HotelThanks")["water"] == 5
        s.click("DialogueSkipClick")
        phase("CarryHospitalWater")
        s.click("TaskClick")
        phase("SecondClaim")
        claim()
        phase("ClearDebris")
        s.click("TaskClick")
        phase("RescuePerson")
        s.click("TaskClick")
        phase("AwaitRecruit")
        s.click("ContinueClick")
        s.click("ContinueClick")
        s.click("RecruitClick")
        s.click("RecruitCloseClick")
        s.click("ContinueClick")
        s.click("ContinueClick")
        task(60101)
        s.capture("opening-recruited")

        s.click("RepairClick")
        done()
        time.sleep(4)
        claim()
        task(60102)


        buy(6001)
        task(60103)
        s.click("TaskClick")
        s.click("CraftClick")
        done()
        time.sleep(4)
        claim()
        task(60104)
        # The existing treatment coordinator travels, charges and waits its actual deadline.
        done()
        claim()
        task(60105)
        done()
        claim()
        task(60106)

    for current, following in ((60106, 60112), (60112, 60113), (60113, 60114), (60114, 60107)):
        current_state = s.observe()
        current_receipt = next(row for row in current_state["tasks"] if row["id"] == current)
        if current_receipt["status"] == "Claimed":
            continue
        s.click("TaskClick")
        deadline = time.monotonic() + 150
        while time.monotonic() < deadline:
            state = s.observe()
            receipt = next(row for row in state["tasks"] if row["id"] == current)
            if receipt["status"] in ("Completed", "Claimed"):
                break
            names = {button["name"] for button in state["buttons"] if button["interactable"]}
            for name in ("RecruitCloseClick", "RecruitClick", "ContinueClick"):
                if name in names and s.call("MiniwowChapterProbe", "ClickButton", name).lower() == "true":
                    time.sleep(.5)
                    break
            time.sleep(.3)
        state = s.observe()
        receipt = next(row for row in state["tasks"] if row["id"] == current)
        if receipt["status"] == "Completed":
            claim()
        else:
            assert receipt["status"] == "Claimed", "Conversation did not complete: " + str(current)
        task(following)

    s.click("TaskClick")
    s.click("RepairClick")
    claim()
    close()
    task(60108)
    buy(6006)
    task(60109)
    s.click("TaskClick")
    s.click("CraftClick")
    time.sleep(4)
    claim()
    task(60110)
    s.click("RestClick")
    done()
    claim()
    close()
    task(60111)
    s.call("MiniwowRecruitProbe", "RepeatOpen")
    s.click("StageClick")
    s.click("SelectClick")
    s.click("GatherClick")
    s.capture("natural-gathering")
    s.click("DepartClick")
    done()
    s.capture("natural-battle-result")
    s.click("ContinueClick")
    before = done()
    gold = before["save"]["items"]["70001"]
    claim()
    state = s.wait(lambda: (value if (value := s.observe())["chapter"] == 2 else None), "natural second-chapter boundary")
    assert state["save"]["items"]["70001"] == gold + 400
    assert len([row for row in state["tasks"] if row["status"] == "Claimed"]) == 18
    s.save("natural-chapter-complete", state)
    s.capture("natural-second-chapter")
    s.call("MiniwowTaskProbe", "Return")
    s.wait_read(lambda: s.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true", "actual relogin")
    s.call("MiniwowSessionProbe", "ClickStart")
    s.wait_read(lambda: s.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "Home recreated")
    loaded = s.observe()
    assert loaded["chapter"] == 2 and loaded["save"]["items"] == state["save"]["items"]
    s.save("natural-reloaded", loaded)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--resume", type=Path)
    args = parser.parse_args()
    s = Session("natural-continuation" if args.resume else "natural-development")
    print("Evidence: " + str(s.output), flush=True)
    try:
        s.start()
        run(s, args.resume)
        s.save("result", {"passed": True})
    except Exception:
        s.save("failure", {"traceback": traceback.format_exc()})
        try:
            s.save("failure-state", s.observe())
            s.capture("failure")
        except Exception:
            pass
        raise
    finally:
        s.finish()
