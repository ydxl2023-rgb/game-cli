"""Current frozen independent battle matrix with actual playback and protected restoration."""
from pathlib import Path
import argparse
import contextlib
import json
import time
from run_battle import Review, ROOT

HISTORICAL = ROOT / "tools/first-battle/fidelity/acceptance/independent-final19-native-presentation/fixtures"


class ExtendedReview(Review):
    def external(self, owner, method, *arguments):
        return json.loads(self.call(owner, method, *arguments))

    def load(self):
        self.call("System.Reflection.Assembly", "LoadFrom", str(self.args.observer.resolve()))

    def home(self, healthy=True):
        self.probe("Prepare", healthy)
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "fixture Home")
        self.wait_visible_home()
        return self.observe()

    def select_stage(self):
        self.call("MiniwowRecruitProbe", "RepeatOpen")
        self.click("StageClick")
        self.click("SelectClick")

    def retire(self, baseline):
        self.call("MiniwowBattleSessionProbe", "Close")
        state = self.wait(lambda: (row if not (row := self.observe())["active"] and row["rooms"] == 0 else None),
                          "production close cleanup")
        assert state["cameras"] == baseline["cameras"] and json.loads(state["town"])["homeReady"], state
        return state

    @contextlib.contextmanager
    def observing(self, label):
        folder = self.output / label
        folder.mkdir(exist_ok=False)
        self.load()
        begun = []
        try:
            self.begin_recording(label)
            for owner, arguments in (("AcceptanceRoomFlow", (label,)), ("AcceptanceHitAudit", ()),
                                     ("AcceptanceSpeedAudit", ()), ("AcceptanceBossHud", ())):
                self.call(owner, "Begin", *arguments)
                begun.append(owner)
            yield folder
        finally:
            try:
                for owner in reversed(begun):
                    target = folder / "independent-hit-frames.json" if owner == "AcceptanceHitAudit" else folder
                    ended = self.external(owner, "End", str(target))
                    self.save(label + "-" + owner + "-end", ended)
                    assert ended.get("errors", 0) == 0, ended
            finally:
                self.end_recording()

    def resource_and_data(self):
        with self.protected_case("contracts"):
            baseline = self.home()
            checks = json.loads(self.reliability("DataChecks"))
            self.save("data-ownership-atomicity", checks)
            assert checks["passed"]
            rosters = json.loads(self.call("MiniwowBattleSessionProbe", "Rosters"))
            self.save("roster-rejections", rosters)
            assert all(rosters[key] for key in ("missing", "duplicate", "unowned", "healing", "identical"))
            unchanged = json.loads(rosters["observed"])
            assert all(unchanged[key] == baseline[key] for key in ("active", "attempt", "gold", "passed", "receipts", "rooms"))
            freeze = json.loads(self.call("MiniwowBattleSessionProbe", "DeploymentFreeze"))
            self.save("deployment-source-mutation", freeze)
            assert freeze["unchanged"] and freeze["originalUnchanged"]
            self.reliability("BeginResourceChecks")
            resources = self.wait(lambda: (row if (row := self.reliability("ResourceStatus")) != "running" else None),
                                  "real resource contract checks")
            self.save("resource-contracts", json.loads(resources))
            assert json.loads(resources)["passed"]
            self.save("expected-resource-contract-console", self.cli("console", "--type", "error", "--count", "100"))
            self.call("MiniwowUiAdaptationProbe", "ClearConsole")
            self.select_stage()
            self.reliability("ArmFightLoadFailure")
            try:
                self.click("GatherClick")
                failed = self.wait(lambda: (row if not (row := self.observe())["active"] and row["rooms"] == 0 else None),
                                   "actual omitted callback retirement")
                self.save("actual-no-callback-failure", failed)
                assert all(failed[key] == baseline[key] for key in ("gold", "passed", "attempt", "receipts", "cameras"))
                self.save("expected-no-callback-console", self.cli("console", "--type", "error", "--count", "100"))
                self.call("MiniwowUiAdaptationProbe", "ClearConsole")
            finally:
                self.reliability("DisarmFightLoadFailure")
            self.select()
            self.click("DepartClick")
            recovered = self.settle()
            self.save("actual-no-callback-retry-settled", recovered)
            assert recovered["wins"] == 3 and recovered["whistles"] == 3
            self.town(baseline)
            self.save("normal-retry-console", self.cli("console", "--type", "error", "--count", "100"))

    def replay(self, mode, speed, weak=False, absent=False):
        label = mode + ("-weak" if weak else "") + ("-absent" if absent else "") + "-" + str(speed) + "x"
        with self.protected_case(label):
            if mode == "historical":
                self.load()
                self.save(label + "-old-claimed-save", self.external("AcceptanceLegacySave", "Install", str(HISTORICAL / "legacy-actions.json")))
                self.call("MiniwowSessionProbe", "ClickStart")
                self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "actual old claimed-save Home")
                baseline = self.observe()
            else:
                baseline = self.home()
            with self.observing(label):
                self.select_stage()
                fixture = HISTORICAL / ("pre19-" + ("weak" if weak else "strong")
                    + ("-all-optional-absent" if absent else "") + ".json")
                self.save(label + "-archived-source", json.loads(fixture.read_text(encoding="utf-8")))
                start_method = {"swapped": "StartSwapped", "multi": "StartMultiTarget", "historical": "Start"}[mode]
                started = self.external("AcceptanceBattleInput", start_method,
                                        str(fixture), absent)
                self.save(label + "-input", started)
                try:
                    self.reliability("RemoveLiveConfiguration")
                    self.click("DepartClick")
                    entered = self.wait(lambda: (row if (row := self.observe())["current"] and row["rooms"] == 3 else None),
                                        "real three rooms")
                    self.save(label + "-model-identities", entered)
                    initial = self.external("AcceptanceBattleInput", "Snapshot")
                    self.save(label + "-native-initial", initial)
                    assert initial["reportUnchanged"]
                    if weak:
                        heroes = {lane["hero"]["instanceId"]: lane["hero"]["health"]
                                  for lane in started["normalizedInput"]["formation"]}
                        assert list(heroes.values()) == [15, 40, 100]
                        bars = [bar for room in initial["roomState"]["rooms"] for bar in room["healthComponents"]
                                if bar["participant"] in heroes and bar["instance"] is not None]
                        self.save(label + "-actual-legacy-initial-health", bars)
                        assert len(bars) == 3
                        assert all(bar["maximum"] == 100 and abs(bar["fill"] - heroes[bar["participant"]] / 100) < .00001
                                   for bar in bars)
                    if mode == "swapped":
                        formation = started["input"]["formation"]
                        assert [lane["hero"]["modelId"] for lane in formation] == [129, 125, 133]
                        assert [lane["hero"]["health"] for lane in formation] == [89, 71, 100]
                        models = {125: "hero_20025", 129: "hero_20029", 133: "hero_20033"}
                        expected = {lane["hero"]["instanceId"]: lane["hero"] for lane in formation}
                        for row in entered["liveRoster"]:
                            participant = expected[row["participant"]["instanceId"]]
                            assert row["participant"] == participant and models[participant["modelId"]] in row["skeleton"]
                    if speed == 2:
                        self.click("ContinueClick")
                        assert self.external("AcceptanceBattleInput", "Snapshot")["runtimeSpeed"] == 2
                    result = self.settle(baseline["attempt"])
                    self.save(label + "-settlement", result)
                    final = self.external("AcceptanceBattleInput", "Snapshot")
                    self.save(label + "-native-final", final)
                    report = json.loads(self.probe("Report"))["battle"]
                    self.save(label + "-report", report)
                    # SettleFight/PresentSettlement intentionally publish the awarded
                    # rewardCount. Every other frozen report field must remain exact.
                    expected = dict(started["normalizedInput"])
                    expected["rewardCount"] = result["whistles"] - baseline["whistles"]
                    self.save(label + "-postcommit-comparison", {
                        "reference": "HomeVillageEntity.SettleFight and FightRuntime.PresentSettlement",
                        "expectedRewardCount": expected["rewardCount"],
                        "allOtherFieldsEqual": report == expected,
                        "runtimeUnchangedIncludingSettlementRewardCount": final["reportUnchanged"]})
                    assert report == expected
                    assert result["wins"] == started["input"]["wins"] and result["gold"] == baseline["gold"]
                    if mode == "historical":
                        assert report["rewardCount"] == 0 and result["whistles"] == baseline["whistles"]
                finally:
                    self.reliability("RestoreLiveConfiguration")
                    self.external("AcceptanceBattleInput", "Restore")
                self.town(baseline)

    def current_presentation(self, speed):
        label = "current-" + str(speed) + "x"
        with self.protected_case(label):
            baseline = self.home()
            with self.observing(label):
                self.select()
                self.click("DepartClick")
                self.wait(lambda: self.observe()["current"] and self.observe()["rooms"] == 3, "current presentation rooms")
                if speed == 2:
                    self.click("ContinueClick")
                result = self.settle()
                self.save(label + "-settlement", result)
                assert result["wins"] == 3 and result["gold"] == 19000 and result["whistles"] == 3
                report = json.loads(self.probe("Report"))["battle"]
                self.save(label + "-report", report)
                assert report["formatVersion"] == 4 and report["ruleVersion"] == 2
                self.town(baseline)

    def boundaries(self):
        with self.protected_case("native-close-boundaries"):
            baseline = self.home()
            for phase in ("clear", "jump", "exit", "hidden", "birth"):
                with self.observing("close-" + phase):
                    self.select()
                    self.call("AcceptanceRoomFlow", "ArmClose", phase)
                    self.click("DepartClick")
                    closed = self.wait(lambda: (row if (row := self.external("AcceptanceRoomFlow", "Closed"))["status"] == "closed" else None),
                                       "actual native close " + phase, timeout=200)
                    self.save(phase + "-same-frame-close", closed)
                    native = closed["nativeClose"]
                    assert any(row["active"] for row in native["before"]["oldTweens"])
                    assert all(not row["active"] for row in native["after"]["oldTweens"])
                    assert all(row["closed"] for row in native["after"]["oldRooms"])
                    retired = {row["id"] for row in closed["before"]["rooms"]}
                    self.wait(lambda: not self.observe()["active"] and self.observe()["rooms"] == 0, "closed town")
                    self.select()
                    self.click("DepartClick")
                    fresh = self.wait(lambda: (row if (row := self.observe())["current"] and row["rooms"] == 3 else None), "fresh actual entry")
                    late = json.loads(self.call("MiniwowBattleRoomFlowProbe", "LateNotifications"))
                    self.save(phase + "-late-notifications", late)
                    time.sleep(.7)
                    actual = self.observe()
                    rooms = self.external("AcceptanceRoomFlow", "Snapshot")
                    owners = self.external("AcceptanceEffectOwner", "Snapshot")
                    self.save(phase + "-new-room-owners", {"state": actual, "native": rooms, "effects": owners})
                    current = {room["id"] for room in rooms["rooms"]}
                    assert len(current) == 3 and not current.intersection(retired)
                    assert actual["active"] == fresh["active"] and actual["current"]
                    assert not actual["attempt"] and not actual["receipts"] and actual["gold"] == 19000
                    assert all(effect["ownerLaneId"] in current for effect in owners)
                    self.retire(baseline)

    def health_boundaries(self):
        for phase in ("small-death", "boss-progress"):
            with self.protected_case(phase):
                baseline = self.home(phase == "boss-progress")
                with self.observing(phase):
                    self.select()
                    self.call("AcceptanceBossHud", "ArmClose", phase)
                    self.click("DepartClick")
                    closed = self.wait(lambda: (row if (row := self.external("AcceptanceBossHud", "Closed"))["status"] == "closed" else None),
                                       "actual health transition " + phase, timeout=180)
                    self.save(phase + "-actual-transition-close", closed)
                    assert closed["nativeTweensBefore"] and all(row["active"] for row in closed["nativeTweensBefore"])
                    assert all(not row["active"] for row in closed["nativeTweensAfter"])
                    self.wait(lambda: not self.observe()["active"] and self.observe()["rooms"] == 0, "health-close cleanup")
                    self.select()
                    self.click("DepartClick")
                    fresh = self.wait(lambda: (row if (row := self.observe())["current"] and row["rooms"] == 3 else None), "new health owner")
                    late = json.loads(self.call("MiniwowBattleRoomFlowProbe", "LateNotifications"))
                    self.save(phase + "-late-owner-events", late)
                    assert late["active"] == fresh["active"] and not late["attempt"]
                    self.retire(baseline)

    def immediate_reentry(self):
        with self.protected_case("actual-loading-exit-reentry"):
            baseline = self.home()
            self.load()
            self.select_stage()
            retired = self.external("AcceptanceLoadingLifecycle", "EnterAndRetire")
            self.save("actual-loading-retired", retired)
            assert retired["loading"]["wasLoading"]
            self.wait(lambda: not self.observe()["active"] and self.observe()["rooms"] == 0, "loading retirement cleanup")
            self.select()
            fresh = self.wait(lambda: (row if (row := self.observe())["active"] else None), "new UI gathering owner")
            late = json.loads(self.call("MiniwowBattleSessionProbe", "LateEntrance"))
            self.save("retired-callbacks-after-actual-reentry", late)
            assert late["retained"] and late["contextBound"] and late["nextAttempt"] == fresh["active"]
            self.click("DepartClick")
            result = self.settle()
            self.save("actual-reentry-final-report", result)
            assert result["attempt"] == fresh["active"] and result["wins"] == 3 and result["gold"] == 19000
            self.town(baseline)

    def model_failure(self):
        with self.protected_case("actual-model-binding-failure"):
            baseline = self.home()
            self.select_stage()
            sent = self.call("MiniwowBattleSessionProbe", "InvalidEntranceModel")
            self.save("actual-invalid-model-attempt", {"attempt": sent, "injected": "One pending participant model identity is deliberately invalid after a real gathering pointer."})
            retired = self.wait(lambda: (row if not (row := self.observe())["active"] and row["rooms"] == 0 else None), "actual model-failure cleanup")
            self.save("actual-model-failure-retired", retired)
            assert all(retired[key] == baseline[key] for key in ("gold", "attempt", "passed", "receipts", "cameras"))
            errors = self.cli("console", "--type", "error", "--count", "100")
            self.save("expected-model-failure-console", errors)
            assert errors["totalCount"] > 0
            self.call("MiniwowUiAdaptationProbe", "ClearConsole")
            self.select()
            self.click("DepartClick")
            result = self.settle()
            self.save("actual-retry-after-model-failure", result)
            assert result["wins"] == 3 and result["gold"] == 19000 and result["whistles"] == 3
            self.town(baseline)
            console = self.cli("console", "--type", "error", "--count", "100")
            self.save("normal-retry-console", console)
            assert console["totalCount"] == 0

    def legacy(self):
        with self.protected_case("legacy-flat-save"):
            self.load()
            source = HISTORICAL / "legacy-actions.json"
            original = source.read_bytes()
            installed = self.external("AcceptanceLegacySave", "Install", str(source))
            self.save("legacy-installed", installed)
            readonly = self.external("AcceptanceLegacySave", "ConstructorReadOnly")
            self.save("legacy-constructor", readonly)
            assert readonly["exactTaskBytesUnchanged"] and readonly["optionalDispatchFieldAbsent"]
            first_load = self.external("AcceptanceLegacySave", "Persisted")
            self.save("legacy-after-first-constructor", first_load)
            if not readonly["exactVillageBytesUnchanged"]:
                # A pre-settlement-level save crosses the product's explicit one-time
                # initialization contract. Preserve every existing old field exactly.
                before = installed["village"]
                assert before["settlementLevel"] == 0
                table = json.loads((ROOT / "client/Assets/Data/Jsons/Excels/HomeSettlementConfig.bytes").read_text(encoding="utf-8-sig"))
                initial_level = min(map(int, table["data"]))
                expected = json.loads(json.dumps(before))
                expected["settlementLevel"] = initial_level
                assert "fightReceipts" not in expected
                expected["fightReceipts"] = []
                defaults = {"formatVersion": 0, "formation": [], "firstClearReward": None, "rewardCount": 0}
                for key, value in defaults.items():
                    assert key not in expected["lastFight"]
                    expected["lastFight"][key] = value
                for action in expected["lastFight"]["actions"]:
                    for key, value in {"playId": 0, "casterId": 0, "playback": None, "effects": []}.items():
                        assert key not in action
                        action[key] = value
                self.save("legacy-initialization-comparison", {
                    "reference": "HomeVillageEntity constructor settlementLevel==0 initialization and existing DTO defaults",
                    "initialLevel": initial_level,
                    "allOriginalFieldsPreservedExceptInitialLevel": first_load["village"] == expected,
                    "firstLoadRawBytesUnchanged": False})
                assert first_load["village"] == expected
                assert first_load["tasksRaw"] == installed["tasksRaw"]
            second_read = self.external("AcceptanceLegacySave", "ConstructorReadOnly")
            self.save("legacy-second-constructor", second_read)
            assert all(second_read.values())
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "old flat-save Home")
            self.wait_visible_home()
            loaded = self.external("AcceptanceLegacySave", "Current")
            self.save("legacy-loaded", loaded)
            assert loaded["saved"]["items"]["70001"] == 19400
            assert loaded["task"]["status"] == "Claimed" and loaded["task"]["progress"] == 1
            assert 101001 in loaded["saved"]["passedStages"]
            before_actions = installed["village"]["lastFight"]["actions"]
            after_actions = loaded["saved"]["lastFight"]["actions"]
            assert len(before_actions) == len(after_actions)
            assert all(all(after[key] == value for key, value in before.items()) for before, after in zip(before_actions, after_actions))
            self.probe("RepeatClaim")
            assert self.observe()["gold"] == 19400
            self.cli("run", "stop")
            self.wait(self.stopped, "legacy full Stop")
            self.restore_visible_editor("legacy-full-restart")
            self.cli("run", "play")
            self.prepare_game_view()
            self.wait_read(lambda: self.reliability("LoginReady").lower() == "true", "legacy restart Login")
            self.load()
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "legacy restarted Home")
            self.wait_visible_home()
            reloaded = self.external("AcceptanceLegacySave", "Current")
            self.save("legacy-full-restart", reloaded)
            assert reloaded["saved"]["items"] == loaded["saved"]["items"]
            assert reloaded["saved"]["lastFight"] == loaded["saved"]["lastFight"]
            assert source.read_bytes() == original

    def aba_restart(self):
        with self.protected_case("actual-aba-restart"):
            baseline = self.home()
            self.load()
            reports = []
            previous = None
            for name in ("A", "B"):
                self.select()
                self.click("DepartClick")
                if name == "B":
                    self.wait(lambda: self.observe()["current"], "B rooms")
                    self.click("ContinueClick")
                result = self.settle(previous)
                report = json.loads(self.probe("Report"))["battle"]
                self.save(name + "-actual-settlement", result)
                self.save(name + "-actual-report", report)
                reports.append(report)
                previous = result["attempt"]
                assert result["gold"] == 19000 and result["whistles"] == 3
                assert len(result["receipts"]) == len(reports)
                self.town(baseline)
            source_a = self.output / "A-actual-report.json"
            late = self.external("AcceptanceLegacySave", "LateFromFile", str(source_a))
            self.save("A-late-after-B", late)
            assert not late["accepted"] and self.observe()["attempt"] == reports[1]["attemptId"]
            archived = self.external("AcceptanceLegacySave", "Persisted")
            self.save("B-durable-before-stop", archived)
            self.cli("run", "stop")
            self.wait(self.stopped, "A/B full Play Stop")
            self.restore_visible_editor("A-B-restart")
            self.cli("run", "play")
            self.prepare_game_view()
            self.wait_read(lambda: self.reliability("LoginReady").lower() == "true", "A/B restarted Login")
            self.load()
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "A/B restarted Home")
            self.wait_visible_home()
            loaded = self.observe()
            self.save("B-after-full-Play-restart", loaded)
            assert loaded["attempt"] == reports[1]["attemptId"] and len(loaded["receipts"]) == 2
            assert loaded["gold"] == 19000 and loaded["whistles"] == 3
            late = self.external("AcceptanceLegacySave", "LateFromFile", str(source_a))
            self.save("A-late-after-restart", late)
            assert not late["accepted"] and self.observe()["attempt"] == reports[1]["attemptId"]
            self.click("TaskClick")
            self.wait(lambda: self.observe()["gold"] == 19400, "one manual400 after restart")
            self.probe("RepeatClaim")
            assert self.observe()["gold"] == 19400
            chapter = json.loads(self.call("MiniwowChapterProbe", "Observe"))
            self.save("A-B-final-chapter-boundary", chapter)
            assert chapter["chapter"] == 2 and chapter["tracked"] == 60212


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--protection", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--observer", type=Path, required=True)
    parser.add_argument("--case", choices=("contracts", "swapped1", "multi1", "multi2", "historical", "historicalabsent1", "historical2", "historicalweak1", "historicalweak2", "boundaries", "health", "loading", "model", "legacy", "aba", "current1", "current2"), required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Execute only after frozen independent handoff.")
    review = ExtendedReview(args)
    actions = {"contracts": review.resource_and_data, "swapped1": lambda: review.replay("swapped", 1),
               "multi1": lambda: review.replay("multi", 1), "multi2": lambda: review.replay("multi", 2),
               "historical": lambda: review.replay("historical", 1),
               "historicalabsent1": lambda: review.replay("historical", 1, absent=True),
               "historical2": lambda: review.replay("historical", 2, absent=True),
               "historicalweak1": lambda: review.replay("historical", 1, weak=True, absent=True),
               "historicalweak2": lambda: review.replay("historical", 2, weak=True, absent=True),
               "boundaries": review.boundaries, "health": review.health_boundaries, "loading": review.immediate_reentry,
               "model": review.model_failure,
               "legacy": review.legacy, "aba": review.aba_restart,
               "current1": lambda: review.current_presentation(1), "current2": lambda: review.current_presentation(2)}
    actions[args.case]()
    review.save("scoped-result", {"passed": True, "case": args.case, "wholeAcceptanceComplete": False,
                                 "frameAnalysisRequired": args.case in ("multi1", "multi2", "swapped1", "boundaries")})


if __name__ == "__main__":
    main()
