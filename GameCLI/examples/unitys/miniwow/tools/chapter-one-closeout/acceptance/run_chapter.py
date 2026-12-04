"""Independent natural first-chapter acceptance through actual controls, with full Play restarts."""
from pathlib import Path
import argparse
import json
import time
import traceback
from run_battle import Review, ROOT, CLIENT


ORDER = [60001, 60002, 60003, 60004, 60101, 60102, 60103, 60104, 60105,
         60106, 60112, 60113, 60114, 60107, 60108, 60109, 60110, 60111]


class ChapterReview(Review):
    def begin_recording(self, label):
        super().begin_recording(label)
        observer = getattr(self.args, "opening_observer", None)
        if observer:
            self.call("System.Reflection.Assembly", "LoadFrom", str(observer.resolve()))
            self.call("OpeningLifecycleObserver", "Begin")

    def end_recording(self):
        active = getattr(self, "recording", None)
        if active and getattr(self.args, "opening_observer", None):
            self.save(active[0] + "-native-video-lifecycle", json.loads(self.call("OpeningLifecycleObserver", "End")))
        super().end_recording()

    def state(self, label=None):
        value = self.wait_read(lambda: json.loads(self.call("MiniwowChapterProbe", "Observe")), "readonly chapter observation", timeout=20)
        with (self.output / "chapter-observations.jsonl").open("a", encoding="utf-8") as stream:
            stream.write(json.dumps(value, ensure_ascii=False) + "\n")
        if label:
            self.save(label, value)
        return value

    def press(self, name):
        clicked = self.call("MiniwowChapterProbe", "ClickButton", name).lower() == "true"
        if clicked:
            errors = self.cli("console", "--type", "error", "--count", "5")
            if errors["totalCount"]:
                self.save("unexpected-error-after-" + name + "-" + str(time.monotonic_ns()), errors)
                raise RuntimeError("Actual player control logged a production error: " + name)
        return clicked

    def click(self, name):
        self.wait(lambda: self.press(name), "visible hit-tested " + name, timeout=45)
        time.sleep(.25)

    def phase(self, expected, timeout=90):
        try:
            value = self.wait(lambda: (state if (state := self.state())["phase"] == expected else None), expected, timeout)
        except BaseException:
            self.save("failed-phase-" + expected + "-movies", json.loads(self.call("MiniwowChapterProbe", "ObserveMovies")))
            self.capture("failed-phase-" + expected)
            raise
        self.save("phase-" + expected, value)
        print(json.dumps({"phase": expected, "tracked": value["tracked"]}), flush=True)
        return value

    def dialogue(self, expected):
        # A dispatched pointer is not proof that the configured input delay accepted it.
        def advance():
            if self.state()["phase"] == expected:
                return True
            self.press("DialogueSkipClick")
            return False
        self.wait(advance, "real dialogue transition " + expected, timeout=30)
        return self.phase(expected)

    def task(self, expected, timeout=150):
        value = self.wait(lambda: (state if (state := self.state())["tracked"] == expected else None),
                          "task " + str(expected), timeout)
        self.save("task-" + str(expected), value)
        print(json.dumps({"task": expected, "status": value["status"]}), flush=True)
        return value

    def completed(self, expected, timeout=180):
        return self.wait(lambda: (state if (state := self.state())["tracked"] == expected
                                  and state["status"] == "Completed" else None), "completed " + str(expected), timeout)

    def capture(self, label):
        key = self.output.name + "-" + label + "-" + str(time.monotonic_ns())
        self.call("MiniwowBattleSessionProbe", "Capture", key)
        path = CLIENT / "Library/MW024" / (key + ".png")
        self.wait(path.exists, "actual rendered frame " + label)
        (self.output / (label + ".png")).write_bytes(path.read_bytes())

    def restart(self, label):
        before = self.state(label + "-before-stop")
        recording = bool(getattr(self, "recording", None))
        self.end_recording()
        self.cli("run", "stop")
        self.wait(self.stopped, "complete Play Stop")
        self.restore_visible_editor(label)
        self.cli("run", "play")
        self.prepare_game_view()
        self.wait_read(lambda: self.reliability("LoginReady").lower() == "true", "fresh Play Login")
        if recording:
            self.begin_recording(label + "-restarted")
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "recreated Home")
        after = self.state(label + "-after-restart")
        assert after["chapter"] == before["chapter"], (before["chapter"], after["chapter"])
        old_claims = {row["id"] for row in before["tasks"] if row["status"] == "Claimed"}
        new_claims = {row["id"] for row in after["tasks"] if row["status"] == "Claimed"}
        assert old_claims <= new_claims, "Claimed task receipt disappeared across full restart."
        assert set(before["save"]["receipts"]) <= set(after["save"]["receipts"]), "Economy receipt disappeared."
        return after

    def close_page(self):
        # Only the top visible button can pass its own raycast test.
        if self.press("CloseClick"):
            time.sleep(.4)

    def claim(self, task_id, restart=True):
        before = self.completed(task_id)
        self.save("before-claim-" + str(task_id), before)
        if restart:
            self.restart("completed-" + str(task_id))
            before = self.completed(task_id)
        if not self.press("ClaimClick"):
            self.close_page()
            self.click("TaskClick")
        self.wait(lambda: any(row["id"] == task_id and row["status"] == "Claimed"
                              for row in self.state()["tasks"]), "actual receipt " + str(task_id))
        self.state("after-claim-" + str(task_id))

    def buy(self, task_id, offer_id):
        self.task(task_id)
        self.click("TaskClick")
        def offer():
            try:
                return self.call("MiniwowShopProbe", "ClickOffer", offer_id).lower() == "true"
            except RuntimeError as error:
                if any(token in str(error) for token in ("Sequence contains no matching element", "is obscured")):
                    return False
                raise
        self.wait(offer, "actual configured offer " + str(offer_id), timeout=90)
        self.click("ConfirmClick")
        self.claim(task_id)
        self.close_page()

    def conversation(self, task_id, next_task):
        self.task(task_id)
        steps = json.loads((CLIENT / "Assets/Data/Jsons/Excels/RecruitStepConfig.bytes").read_text(encoding="utf-8-sig"))
        definition = steps["data"][str(task_id)]
        automatic = definition["AutoClaim"] != 0
        self.save("recruit-claim-mode-" + str(task_id), {"taskId": task_id, "autoClaim": automatic,
                                                      "source": "RecruitStepConfig", "definition": definition})
        self.click("TaskClick")
        deadline = time.monotonic() + 180
        last_guide_observation = 0
        horn_interrupted = False
        while time.monotonic() < deadline:
            state = self.state()
            if task_id == 60112 and not horn_interrupted and state["save"]["recruit"]["pendingHorn"] == task_id:
                movies = json.loads(self.call("MiniwowChapterProbe", "ObserveMovies"))
                if any(row["name"].startswith("UIRecruit") and row["isPlaying"] and row["frame"] > 0 for row in movies["movies"]):
                    self.save("paid-horn-actual-frames-before-interruption", movies)
                    paid_items = state["save"]["items"]
                    after = self.restart("paid-horn-pending")
                    assert after["save"]["items"] == paid_items, "Paid horn restarted with another inventory transaction."
                    horn_interrupted = True
                    continue
            receipt = next(row for row in state["tasks"] if row["id"] == task_id)
            if state["tracked"] == next_task:
                assert receipt["status"] == "Claimed", receipt
                assert automatic, "A configured manual recruitment task advanced without its explicit claim."
                assert task_id != 60112 or horn_interrupted, "Paid movie ended before its requested real interruption was covered."
                self.save("auto-claimed-" + str(task_id), state)
                return self.task(next_task)
            if state["tracked"] == task_id and state["status"] == "Completed":
                if not automatic:
                    self.claim(task_id)
                    return self.task(next_task)
                # Preserve source AutoClaim timing. Never issue a manual claim or await a transient Completed state.
                time.sleep(.25)
                continue
            # The movie has no Continue control; this loop cannot finish it synthetically.
            for name in ("ContinueClick", {60106: "BrotherClick", 60112: "HornClick", 60113: "FirstClick", 60114: "SecondClick"}[task_id]):
                if self.press(name):
                    time.sleep(.6)
                    break
            else:
                if state["save"]["recruit"]["pendingHorn"] == 0 and time.monotonic() - last_guide_observation > 3:
                    guide = json.loads(self.call("MiniwowTaskGuideProbe", "InspectLive"))
                    self.save("guide-" + str(task_id) + "-" + str(time.monotonic_ns()), guide)
                    if guide["nodeId"] == 0:
                        self.press("TaskClick")
                    last_guide_observation = time.monotonic()
            time.sleep(.25)
        raise RuntimeError("Natural conversation/movie did not finish: " + str(task_id))

    def route(self):
        chapter = json.loads((CLIENT / "Assets/Data/Jsons/Excels/TaskChapterConfig.bytes").read_text(encoding="utf-8-sig"))
        assert chapter["data"]["1"]["TaskIDs"] == ORDER
        assert chapter["data"]["1"]["NextChapterID"] == 2
        fresh_checkpoint = str(self.output / "fresh-progress-original.json")
        self.call("MiniwowPrebattleProbe", "PrepareReplay", fresh_checkpoint)
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "natural new-player Home")
        initial = self.phase("Movie")
        self.save("initial-natural-player", initial)
        assert not initial["hospitalAvailable"] and not initial["innAvailable"]
        # Test interrupted movie through full domain recreation, then allow the replay to finish naturally.
        self.restart("interrupted-movie")
        self.phase("Movie")
        self.phase("Introduction")
        self.dialogue("FetchWater")
        self.call("MiniwowOpeningProbe", "WalkToWater")
        assert self.phase("CarryWater")["water"] == 10
        assert self.restart("carrying-first-water")["water"] == 10
        self.click("TaskClick")
        self.phase("Thanks")
        self.dialogue("Claim")
        self.claim(60001)
        self.phase("FetchSecondWater")
        self.click("TaskClick")
        self.phase("CarryHotelWater")
        self.click("TaskClick")
        assert self.phase("HotelThanks")["water"] == 5
        assert self.restart("carrying-second-water")["water"] == 5
        self.dialogue("CarryHospitalWater")
        self.click("TaskClick")
        self.phase("SecondClaim")
        self.claim(60002)
        self.phase("ClearDebris")
        self.click("TaskClick")
        self.phase("RescuePerson")
        self.restart("debris-cleared")
        self.click("TaskClick")
        self.phase("AwaitRecruit")
        self.task(60004)
        for name in ("ContinueClick", "ContinueClick", "RecruitClick", "RecruitCloseClick", "ContinueClick", "ContinueClick"):
            self.click(name)
        hospital_ready = self.task(60101)
        assert hospital_ready["hospitalAvailable"] and not hospital_ready["innAvailable"]
        self.restart("initial-hero-accepted")
        self.capture("initial-hero-accepted")
        self.click("TaskClick")
        self.click("RepairClick")
        self.claim(60101)
        facilities_ready = self.task(60102)
        assert facilities_ready["hospitalAvailable"] and facilities_ready["innAvailable"]
        self.buy(60102, 6001)
        self.task(60103)
        self.click("TaskClick")
        self.click("CraftClick")
        self.claim(60103)
        self.task(60104)
        healing = self.wait(lambda: (row if (row := self.state())["save"]["recovery"] == 2 else None),
                            "actual live treatment before interruption", timeout=90)
        self.save("actual-treatment-before-interruption", healing)
        treated = self.restart("treatment-active")
        assert treated["save"]["items"] == healing["save"]["items"]
        assert treated["save"]["heroGold"] == healing["save"]["heroGold"]
        self.claim(60104)
        self.task(60105)
        active_exploration = self.wait(lambda: (row if 1 <= (row := self.state())["save"]["explore"]["phase"] <= 4 else None),
                                       "actual excursion before interruption", timeout=90)
        self.save("actual-exploration-before-interruption", active_exploration)
        self.restart("exploration-active")
        self.claim(60105)
        self.recruit_and_finish(initial)

    def recruit_and_finish(self, initial):
        for current, following in ((60106, 60112), (60112, 60113), (60113, 60114), (60114, 60107)):
            if not any(row["id"] == current and row["status"] == "Claimed" for row in self.state()["tasks"]):
                self.conversation(current, following)
        self.click("TaskClick")
        self.click("RepairClick")
        self.claim(60107)
        self.close_page()
        self.buy(60108, 6006)
        self.task(60109)
        self.click("TaskClick")
        self.click("CraftClick")
        self.claim(60109)
        self.task(60110)
        # A full restart can close the page; use the task's normal navigation before requesting a meal.
        self.click("TaskClick")
        self.click("RestClick")
        self.restart("meal-active")
        self.claim(60110)
        self.close_page()
        self.task(60111)
        self.click("TaskClick")
        self.wait(lambda: self.call("MiniwowTaskGuideProbe", "ClickGuide", "Main/MainPage/ExploreBtn").lower() == "true",
                  "actual exploration button")
        for button in ("StageClick", "SelectClick", "GatherClick"):
            self.click(button)
        self.capture("natural-gathering")
        self.state("natural-gathering")
        self.click("DepartClick")
        self.completed(60111, timeout=240)
        self.capture("natural-result")
        self.click("ContinueClick")
        before = self.completed(60111)
        gold = before["save"]["items"]["70001"]
        self.claim(60111)
        final = self.wait(lambda: (state if (state := self.state())["chapter"] == 2 else None), "natural chapter2 boundary")
        assert final["tracked"] == 60212 and final["save"]["items"]["70001"] == gold + 400
        assert all(any(row["id"] == task and row["status"] == "Claimed" for row in final["tasks"]) for task in ORDER)
        self.probe("RepeatClaim")
        assert self.state()["save"]["items"]["70001"] == gold + 400
        loaded = self.restart("chapter2-before-any-gameplay")
        assert loaded["chapter"] == 2 and loaded["tracked"] == 60212
        assert loaded["save"]["items"] == final["save"]["items"]
        self.save("natural-final", loaded)
        self.capture("chapter2-boundary")
        from audit_economy import audit
        ledger = audit(initial, loaded)
        self.save("natural-economy-audit", ledger)
        assert ledger["passed"], ledger["errors"]

    def scenario(self):
        self.check_frozen("frozen-before")
        self.native_guard("native-before")
        assert self.stopped()
        backup = None
        cache_verified = False
        try:
            self.restore_visible_editor("natural-start")
            self.cli("run", "play")
            self.prepare_game_view()
            self.wait_read(lambda: self.reliability("LoginReady").lower() == "true", "normal Login")
            self.native_guard("native-before-fixture")
            backup = json.loads(self.probe("Backup"))
            self.save("backup-reference", backup)
            self.verify_typed_backup("natural", backup)
            cache_verified = True
            self.begin_recording("natural-start")
            self.route()
            console = self.cli("console", "--type", "error", "--count", "80")
            self.save("console", console)
            assert console["totalCount"] == 0, console
        except BaseException:
            (self.output / "FAILURE.txt").write_text(traceback.format_exc(), encoding="utf-8")
            try:
                self.save("failure-console", self.cli("console", "--type", "error", "--count", "100"))
                self.save("failure-movies", json.loads(self.call("MiniwowChapterProbe", "ObserveMovies")))
            except BaseException:
                (self.output / "diagnostic-failure.txt").write_text(traceback.format_exc(), encoding="utf-8")
            raise
        finally:
            if not cache_verified:
                self.cli("run", "pause")
                raise RuntimeError("Pre-fixture guard incomplete; keep paused Editor and archives.")
            try:
                self.end_recording()
            finally:
                self.save("fixture-preferences-before-restore", json.loads(self.call("MiniwowChapterProbe", "CapturePreferences")))
                self.probe("Restore")
            fingerprint = json.loads(self.call("MiniwowBattleSessionProbe", "Fingerprint"))
            self.save("restored-logical", fingerprint)
            assert fingerprint == json.loads(backup["fingerprint"]), "Keep paused Editor: restoration mismatch."
            self.cli("run", "stop")
            self.wait(self.stopped, "both Play flags false", timeout=20)
            self.native_guard("native-after")
            self.check_frozen("frozen-after")
        self.save("scoped-result", {"passed": True, "scope": "natural first chapter/full Play interruptions/chapter2 boundary",
                                    "wholeAcceptanceComplete": False})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--protection", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--opening-observer", type=Path)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Preparation only; execute after explicit frozen reviewer handoff.")
    ChapterReview(args).scenario()


if __name__ == "__main__":
    main()
