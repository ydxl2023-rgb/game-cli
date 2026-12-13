"""All 55 MW-070 cases, bound to current authored controls and production rule interfaces.

Only the protected whole-batch runner invokes these handlers. Import and --prepare
are offline. Fixtures are declared, never natural rewards; no seed is selected.
"""
from copy import deepcopy
from functools import partial
import json
from pathlib import Path
import time

from routes import Routes, ROOT, LIB, LEGAL, LEGAL_SHA, PENDING, VILLAGE, TASKS, sha, milliseconds, ticks, EvidenceIncomplete
from runtime_helpers import actual_link
import ledger
from remaining_routes import RemainingCases


class Cases(RemainingCases, Routes):
    def R01(self):
        protection = json.loads(self.r.arguments.protection.read_bytes())
        original = json.loads(Path(protection["typed"]).read_bytes())
        archived = json.loads(original[VILLAGE])
        self.r.call("MiniwowSessionProbe", "ClickStart")
        self.r.wait_read(lambda: self.r.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "latest user Home", 45)
        self.r.load_observer()
        with self.video("latest-and-old-migration"):
            current = self.state("latest-original-actually-restored")
            for key in ("heroId", "settlementLevel", "heroGold", "heroGoldById", "blacksmith", "receipts", "fightReceipts"):
                assert current[key] == archived[key], key
            assert current["lastFight"]["attemptId"] == archived["lastFight"]["attemptId"]
            old = self.original()
            assert set(old["recruit"]["heroes"]) | {old["heroId"]} == {125, 129, 133, 139, 143}
            assert old["recruit"]["regularCount"] == 3 and old["growth"]
            self.checkpoint("migrated", natural=True)

    def R02(self):
        typed = json.loads(LEGAL.read_bytes())
        historical = json.loads(PENDING.read_bytes())["save"]
        assert historical["recruit"]["pendingCallRuleVersion"] == 2
        typed[VILLAGE] = json.dumps(historical)
        target = self.r.output / "R02-exact-archived-v2-pending.json"
        target.write_text(json.dumps(typed, ensure_ascii=False), encoding="utf-8")
        self.note("historical-source", {"path": str(PENDING), "sha256": sha(PENDING), "declaredChange": "Exact retained archived village; original typed envelope from lawful source", "seedChosen": False})
        self.install(target, changes=["exact archived v2 village"])
        with self.video("v2-paid-result-restart"):
            before = self.state("v2-restored")
            self.r.full_restart()
            self.r.load_observer()
            after = self.state("v2-full-restart")
            assert after["recruit"] == before["recruit"]
            self.acknowledge(skip=True)
            done = self.state("v2-acknowledged")
            from reconcile_pending import reconcile
            self.note("separately-correlated-passive-service", reconcile(before, done))
            self.close("UIRecruitCall")

    def R03(self):
        self.original()
        with self.video("legal-sixth-then-dynamic-pool"):
            self.open_call()
            old, after, token = self.draw()
            assert after["recruit"]["pendingCall"] == 127 and after["recruit"]["pendingCallRuleVersion"] == 2
            current = self.state("six-owned-and-dynamic")
            assert {125, 127, 129, 133, 139, 143} <= set(current["recruit"]["heroes"]) | {125}
            assert len(set(current["recruit"]["callCandidates"])) == 3
            assert current["recruit"]["callLevel"] == 1 and current["recruit"]["callExp"] == 0
            self.checkpoint("six", natural=True)

    def R04(self):
        self.install(self.kept["six"], natural=True)
        self.open_call()
        before = self.state("before-read-only-reopen")
        with self.video("probability-level-info-and-reopen"):
            for name in ("InfoClick", "LevelClick"):
                self.click("UIRecruitCall", name)
                self.page("UIRecruitCall")
                self.click("UIRecruitCall", "PopupCloseClick")
            self.close("UIRecruitCall")
            self.open_call()
            self.page("UIRecruitCall")
        after = self.state("after-read-only-reopen")
        assert before["recruit"] == after["recruit"]
        path = self.checkpoint("readonly", natural=True)
        chain = self.detached(path, "probability")
        queried = self.op(chain, "Query")
        assert queried["before"] == queried["after"]
        probabilities = queried["query"]["probabilities"]
        assert abs(sum(row["probability"] for row in probabilities) - 1) < .00001
        heroes = {row["ID"]: row for row in ledger.source("hero")}
        quality = {0: 60, 1: 40, 2: 30, 3: 20, 4: 10}
        weights = [quality[heroes[row["id"]]["HeroQuality"]["value"]] for row in probabilities]
        assert all(abs(row["probability"] - weight / sum(weights)) < .00001 for row, weight in zip(probabilities, weights))

    def R05(self):
        with self.video("natural-first-dynamic-paid-reveal"):
            before, after, token = self.draw()
            assert after["recruit"]["pendingCallRuleVersion"] == 3
            assert after["recruit"]["callResults"][token]["multiplier"] == 1
            self.checkpoint("natural", natural=True)
            self.close("UIRecruitCall")

    def R06(self):
        for owned, candidates in ((True, (125, 129, 133)), (False, (128, 130, 131))):
            for multiple in (1, 3):
                with self.video("declared-value-" + str(owned) + "-" + str(multiple)):
                    path = self.dynamic_fixture("value-" + str(owned) + "-" + str(multiple), candidates, multiple, owned)
                    self.install(path, changes=["explicit owned/unowned candidates", "whistles/diamonds", "multiplier"])
                    before, after, token = self.draw(skip=True)
                    cfg = {row["ID"]: row for row in ledger.source("hero")}[after["recruit"]["pendingCall"]]
                    assert after["recruit"]["pendingCallFragments"] == cfg["TranslateChip"] * (multiple if owned else multiple - 1)

    def R07(self):
        path = self.dynamic_fixture("fixed-80-80", multiplier=3)
        self.install(path, changes=["three-unit candidate-value fixture"])
        with self.video("three-unit-fixed-two-continuations"):
            self.draw(skip=False)
            for _ in range(2):
                before, after, token = self.draw(diamond=True, skip=False)
                assert after["recruit"]["callResults"][token]["costCount"] == 240
            assert self.state()["recruit"]["callDrawn"] == []

    def R08(self):
        path = self.dynamic_fixture("multiply-guard")
        chain = self.detached(path, "multiply")
        self.op(chain, "Multiply", value=2, accepted=False)
        self.op(chain, "Multiply", value=3)
        drawn = self.op(chain, "Call", milliseconds(), "mw070:R08:paid", 3)
        self.note("value-ledger", ledger.recruit_call(drawn["before"], drawn["after"], "mw070:R08:paid"))
        self.op(chain, "Multiply", value=1, accepted=False)
        self.op(chain, "Acknowledge", receipt="mw070:R08:paid")
        self.op(chain, "Multiply", value=1, accepted=False)

    def R09(self):
        path = self.dynamic_fixture("abandon-isolation")
        chain = self.detached(path, "unpaid-abandon-refused")
        self.op(chain, "Refresh", milliseconds(), "mw070:R09:unpaid", 3, accepted=False)
        self.install(path, changes=["explicit three-candidate isolated value fixture"])
        with self.video("actual-ordinary-abandon-without-warning"):
            self.draw(skip=True)
            value = self.click("UIRecruitCall", "ChangeClick")
            receipt = next(iter(set(value["after"]["recruit"]["refreshReceipts"]) - set(value["before"]["recruit"]["refreshReceipts"])))
            self.note("ordinary-abandon-ledger", ledger.refresh(value["before"], value["after"], receipt, 3,
                value["after"]["recruit"]["refreshReceipts"][receipt]["time"]))
        rare = self.dynamic_fixture("remaining-original-Star-warning", candidates=(145, 146, 147),
            extra=lambda s, t: s["recruit"].update(callAbandonWarningDay=0))
        rare_chain = self.detached(rare, "original-Star-prior-actual-rule-call")
        value = self.op(rare_chain, "Call", milliseconds(), "mw070:R09:rare", 1)
        self.note("rare-prior-isolated-call-ledger", ledger.recruit_call(value["before"], value["after"], "mw070:R09:rare"))
        self.op(rare_chain, "Acknowledge", receipt="mw070:R09:rare")
        self.install(rare_chain.path, changes=["explicit already-owned original Star145/146/147 pool; actual detached Call/ACK leaves2 Star candidates; no seed selection or natural ownership claim"])
        self.open_call()
        with self.video("actual-Star-abandon-cancel-confirm-and-day-checkbox"):
            before = self.state()
            self.click("UIRecruitCall", "ChangeClick")
            self.page("UIRecruitCall")
            self.click("UIRecruitCall", "AbandonWarningClick")
            self.click("UIRecruitCall", "PopupCloseClick")
            assert self.state()["recruit"] == before["recruit"]
            self.click("UIRecruitCall", "ChangeClick")
            assert not self.page("UIRecruitCall")["pages"][0]["bindings"]["AbandonWarningSelected"]
            self.click("UIRecruitCall", "AbandonWarningClick")
            value = self.click("UIRecruitCall", "AbandonConfirmClick")
            receipt = next(iter(set(value["after"]["recruit"]["refreshReceipts"]) - set(value["before"]["recruit"]["refreshReceipts"])))
            item = value["after"]["recruit"]["refreshReceipts"][receipt]
            self.note("abandon-ledger", ledger.refresh(value["before"], value["after"], receipt, 3, item["time"]))
            warning_day = value["after"]["recruit"]["callAbandonWarningDay"]
            assert warning_day == (item["time"] + 28800000) // 86400000
        no_repeat = self.dynamic_fixture("same-day-Star-warning-suppression", candidates=(145, 146, 147),
            extra=lambda s, t: s["recruit"].update(callAbandonWarningDay=warning_day))
        suppressed = self.detached(no_repeat, "same-day-Star-prior-actual-rule-call")
        self.op(suppressed, "Call", milliseconds(), "mw070:R09:day", 1)
        self.op(suppressed, "Acknowledge", receipt="mw070:R09:day")
        self.install(suppressed.path, changes=["explicit remaining-Star state produced by real detached Call/ACK, actual just-committed suppression day"])
        self.open_call()
        with self.video("actual-Star-warning-suppressed-today"):
            value = self.click("UIRecruitCall", "ChangeClick")
            assert value["after"]["recruit"]["callPoolSequence"] == value["before"]["recruit"]["callPoolSequence"] + 1
            assert not self.page("UIRecruitCall")["pages"][0]["bindings"]["AbandonPopupVisible"]
        self.close("UIRecruitCall")

    def R10(self):
        levels = {row["ID"]: row for row in ledger.source("herocalllevel")}
        def edge(saved, tasks):
            saved["recruit"].update(callLevel=99, callExp=levels[99]["NeedExp"] - 1)
        path = self.dynamic_fixture("level-99-to-100", multiplier=3, extra=edge)
        chain = self.detached(path, "recruit-max")
        value = self.op(chain, "Call", milliseconds(), "mw070:R10:1", 3)
        self.note("max-ledger", ledger.recruit_call(value["before"], value["after"], "mw070:R10:1"))
        assert value["after"]["recruit"]["callLevel"] == 100
        self.op(chain, "Acknowledge", receipt="mw070:R10:1")
        value = self.op(chain, "Call", milliseconds(), "mw070:R10:2", 3, True)
        self.note("max-repeat-ledger", ledger.recruit_call(value["before"], value["after"], "mw070:R10:2"))
        assert value["after"]["recruit"]["callLevel"] == 100
        self.install(chain.path, changes=["max recruitment level boundary, no natural level claim"])
        with self.video("actual-recruit-max-result-and-level-page"):
            self.acknowledge(skip=True)
            self.click("UIRecruitCall", "LevelClick")
            self.page("UIRecruitCall")
            self.click("UIRecruitCall", "PopupCloseClick")
            self.close("UIRecruitCall")

    def R11(self):
        for condition in ("whistle", "diamond", "expired", "duplicate", "collision"):
            def edge(saved, tasks):
                rec = saved["recruit"]
                if condition == "whistle": saved["items"]["81001"] = 0
                elif condition == "diamond":
                    saved["items"]["70008"] = 0
                    rec["callDrawn"] = [125]
                elif condition == "expired": rec["callExpiresAt"] = 1
                elif condition == "duplicate": rec["callReceipts"].append("mw070:R11")
                else:
                    rec["refreshReceipts"]["mw070:R11"] = {"kind": 1}
            path = self.dynamic_fixture("reject-" + condition, extra=edge)
            chain = self.detached(path, "reject-" + condition)
            self.op(chain, "Call", milliseconds(), "mw070:R11", 1, condition == "diamond", accepted=False)

    def R12(self):
        self.install(self.kept.get("natural-final", self.kept["natural"]), natural=True)
        with self.video("natural-paid-pending-full-stop-play"):
            self.open_call()
            actual = self.state("natural-current-pool-mode")
            before, paid, token = self.draw(diamond=bool(actual["recruit"]["callDrawn"]), acknowledge=False)
            self.checkpoint("natural-paid", natural=True)
            self.r.full_restart()
            self.r.load_observer()
            restored = self.state("natural-paid-recovered")
            assert restored["recruit"] == paid["recruit"]
            self.acknowledge(skip=True)
            self.checkpoint("natural", natural=True)
            self.close("UIRecruitCall")

    def T01(self):
        chain = self.detached(self.dynamic_fixture("three-free"), "free-refresh")
        for i in range(3):
            now = milliseconds()
            value = self.op(chain, "Refresh", now, "mw070:T01:" + str(i), 1)
            self.note("free-ledger", ledger.refresh(value["before"], value["after"], "mw070:T01:" + str(i), 1, now))
        self.op(chain, "Refresh", milliseconds(), "mw070:T01:fourth", 1, accepted=False)
        self.op(chain, "Refresh", milliseconds(), "mw070:T01:0", 1, accepted=False)

    def T02(self):
        path = self.dynamic_fixture("paid-refresh")
        self.install(path, changes=["explicit dynamic costs and quota fixture"])
        with self.video("actual-refresh-alternatives-cancel-and-paid"):
            self.open_call()
            before = self.state()
            self.click("UIRecruitCall", "RefreshClick")
            self.page("UIRecruitCall")
            self.click("UIRecruitCall", "PopupCloseClick")
            assert self.state()["recruit"] == before["recruit"]
            self.click("UIRecruitCall", "RefreshClick")
            value = self.click("UIRecruitCall", "PaidRefreshClick")
            key = next(iter(set(value["after"]["recruit"]["refreshReceipts"]) - set(value["before"]["recruit"]["refreshReceipts"])))
            self.note("paid-ledger", ledger.refresh(value["before"], value["after"], key, 2, value["after"]["recruit"]["refreshReceipts"][key]["time"]))
            self.close("UIRecruitCall")
        no_money = self.dynamic_fixture("paid-insufficient", extra=lambda s, t: s["items"].update({"70008": 49}))
        self.op(self.detached(no_money, "paid-insufficient"), "Refresh", milliseconds(), "mw070:T02:no", 2, accepted=False)

    def T03(self):
        noon = (milliseconds() + 28800000) // 86400000 * 86400000 - 28800000 + 43200000
        path = self.dynamic_fixture("expiry-boundary", extra=lambda s, t: s["recruit"].update(callExpiresAt=noon + 1800000))
        chain = self.detached(path, "expiry")
        deadline = json.loads(json.loads(path.read_bytes())[VILLAGE])["recruit"]["callExpiresAt"]
        self.op(chain, "Prepare", deadline - 1, accepted=False)
        value = self.op(chain, "Prepare", deadline)
        key = next(iter(set(value["after"]["recruit"]["refreshReceipts"]) - set(value["before"]["recruit"]["refreshReceipts"])))
        self.note("expiry-ledger", ledger.refresh(value["before"], value["after"], key, 4, deadline))
        self.op(chain, "Prepare", deadline + 1, accepted=False)

    def T04(self):
        now = (milliseconds() + 28800000) // 86400000 * 86400000 - 28800000 + 43200000
        def edge(saved, tasks): saved["recruit"].update(callAutomaticRefreshes=9, callExpiresAt=now - 1)
        chain = self.detached(self.dynamic_fixture("automatic-cap", extra=edge), "auto-cap")
        value = self.op(chain, "Prepare", now)
        assert value["after"]["recruit"]["callAutomaticRefreshes"] == 10
        future = now + 1800001
        # Keep this exact fixture within its Beijing day; no system clock is changed.
        self.op(chain, "Prepare", future, accepted=False)
        value = self.op(chain, "Call", future, "mw070:T04:capped-call", 1)
        assert value["after"]["recruit"]["pendingCall"]
        self.op(chain, "Acknowledge", receipt="mw070:T04:capped-call")

    def T05(self):
        now = milliseconds()
        midnight = ((now + 28800000) // 86400000 + 1) * 86400000 - 28800000
        def edge(saved, tasks):
            saved["recruit"].update(callDay=(midnight - 1 + 28800000) // 86400000,
                callExpiresAt=midnight + 100000, callFreeRefreshes=1, callAutomaticRefreshes=8)
        chain = self.detached(self.dynamic_fixture("beijing-midnight", extra=edge), "day")
        self.op(chain, "Prepare", midnight - 1, accepted=False)
        value = self.op(chain, "Prepare", midnight)
        assert (value["after"]["recruit"]["callFreeRefreshes"], value["after"]["recruit"]["callAutomaticRefreshes"]) == (3, 0)
        old = value["after"]["recruit"]["callPoolSequence"]
        value = self.op(chain, "Prepare", midnight + 5 * 86400000)
        assert value["after"]["recruit"]["callPoolSequence"] == old + 1
        assert value["after"]["recruit"]["callAutomaticRefreshes"] == 1
        self.op(chain, "Prepare", midnight + 5 * 86400000, accepted=False)

    def T06(self):
        chain = self.detached(self.dynamic_fixture("pending-expiry"), "pending-priority")
        value = self.op(chain, "Call", milliseconds(), "mw070:T06", 1)
        future = value["after"]["recruit"]["callExpiresAt"] + 86400000
        self.op(chain, "Prepare", future, accepted=False)
        self.op(chain, "Refresh", future, "mw070:T06:refresh", 1, accepted=False)
        self.op(chain, "Call", future, "mw070:T06:twice", 1, True, accepted=False)
        self.install(chain.path, changes=["paid pending boundary produced by detached actual Call, no natural reward claim"])
        with self.video("pending-priority-restart"):
            before = self.state()
            self.r.full_restart()
            self.r.load_observer()
            assert self.state()["recruit"] == before["recruit"]
            self.acknowledge(skip=True)
            self.close("UIRecruitCall")

    def T07(self):
        deadline = milliseconds() + 90000
        path = self.dynamic_fixture("real-short-window", extra=lambda s, t: s["recruit"].update(callExpiresAt=deadline))
        with self.video("actual-visible-clock-90second-expiry"):
            self.install(path, changes=["only isolated near-future deadline for real Runtime tick; system clock untouched", "explicit dynamic pool fixture"])
            self.open_call()
            before = self.state()
            assert before["recruit"]["callExpiresAt"] == deadline, "Installation missed the short actual window"
            start = before["recruit"]["callPoolSequence"]
            after = self.r.wait(lambda: value if (value := self.r.observe()["save"])["recruit"]["callPoolSequence"] > start else None,
                                "real one-second scheduler crosses isolated deadline", 105)
            self.note("actual-expiry-runtime-node", after)
            assert after["recruit"]["callPoolSequence"] == start + 1
            assert after["recruit"]["callAutomaticRefreshes"] == before["recruit"]["callAutomaticRefreshes"] + 1

    def T08(self):
        self.install(self.dynamic_fixture("restart-pool"), changes=["explicit quota/pool persistence fixture"])
        before = self.state()
        self.r.full_restart()
        self.r.load_observer()
        after = self.state("quota-pool-full-restart")
        assert after["recruit"] == before["recruit"]

    def E01(self):
        import natural_resume
        resumed = self.r.arguments.round == 5
        accepted = {}
        trace_path = self.r.output / "natural-experience-native.jsonl"
        if resumed:
            self.require_kept("natural-resume", "natural-resume-provenance", "naturalHunts")
            path = Path(self.kept["natural-resume"])
            accepted = natural_resume.validate_resume(path, Path(self.kept["natural-resume-provenance"]),
                self.kept["naturalHunts"])
            self.note("exact13-real-wins-resume", {"checkpoint": str(path), "sha256": sha(path),
                "provenance": str(self.kept["natural-resume-provenance"]),
                "provenanceSha256": sha(self.kept["natural-resume-provenance"]),
                "sources": accepted, "syntheticExperience": 0, "seedSelected": False})
            # Start passive tracing at cold Login, BEFORE the real business clock resumes.
            if self.r.call("MiniwowPrebattleProbe", "IsLoginReady").lower() != "true":
                self.r.return_login("before exact earned thirteen-win continuation")
            self.r.call("MiniwowPrebattleProbe", "RestoreUser", str(path))
            self.r.cli("run", "stop")
            self.r.wait_read(lambda: not (status := self.r.cli("run", "status"))["isPlaying"]
                and not status["isPlayingOrWillChangePlaymode"], "cold stopped natural continuation", 35)
            self.r.cli("run", "play")
            self.r.wait_read(lambda: self.r.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
                "cold Login with exact earned checkpoint", 60)
            installed = json.loads(self.r.call("MiniwowChapterProbe", "CapturePreferences"))
            assert installed == json.loads(path.read_bytes()), "Exact typed earned state must survive before business resumes"
            self.note("exact13-typed-before-business-clock", installed)
            self.r.load_observer()
            self.r.call("CompletionReviewObserver", "BeginTrace", str(trace_path))
            self.r.call("MiniwowSessionProbe", "ClickStart")
            self.r.wait_read(lambda: self.r.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
                "actual Home continues the retained paid service and phase1 journey", 45)
        else:
            self.require_kept("natural")
            self.install(self.kept["natural"], natural=True)
            self.r.call("CompletionReviewObserver", "BeginTrace", str(trace_path))
        segment = None
        try:
            label = "natural-experience-resume13" if resumed else "natural-experience-supply"
            segment = self.r.video(label)
            segment.__enter__()
            if not resumed:
                self.actual_deployment(target=129)
                self.craft("Inn", 8)
                self.craft("Hospital", 8)
            self.show_map()
            segment.__exit__(None, None, None)
            self.files.append(label + "-manifest.json")
            segment = None
            initial = self.state("natural-experience-start")
            expected_hunts = {}
            trace_offset = 0
            started = time.monotonic()
            segment_start = 0
            number = 0
            while time.monotonic() - started < (600 if resumed else 3600):
                if segment is None:
                    number += 1
                    label = "natural-experience-part-" + str(number)
                    segment = self.r.video(label)
                    segment.__enter__()
                    segment_start = time.monotonic()
                current = self.state("natural-hunting-observation")
                if trace_path.is_file():
                    with trace_path.open(encoding="utf-8") as stream:
                        stream.seek(trace_offset)
                        while True:
                            position = stream.tell()
                            line = stream.readline()
                            if not line or not line.endswith("\n"):
                                stream.seek(position)
                                break
                            frame = json.loads(line)
                            saved = frame.get("save") or {}
                            for dispatch in (saved.get("explore", {}).get("dispatches") or {}).values():
                                hunt = dispatch.get("hunting")
                                if hunt and hunt["heroId"] == 129:
                                    expected_hunts[hunt["receiptId"]] = {**hunt,
                                        "report": {"won": hunt["won"]}, "nativeFrame": frame["frame"],
                                        "nativeUtcTicks": frame["utc"]}
                        trace_offset = stream.tell()
                for dispatch in (current["explore"].get("dispatches") or {}).values():
                    hunting = dispatch.get("hunting")
                    if hunting and hunting["heroId"] == 129:
                        expected_hunts[hunting["receiptId"]] = hunting
                for key, receipt in current["heroExperienceReceipts"].items():
                    if receipt["heroId"] != 129 or key in accepted:
                        continue
                    source = key.split(":", 1)[1]
                    assert source in expected_hunts, "A natural source was credited without observing its real frozen encounter"
                    hunt = expected_hunts[source]
                    assert hunt["report"]["won"] and hunt["experienceVersion"] > 0
                    assert hunt["experience"] == receipt["amount"] == receipt["credited"] == 60
                    assert source in current["explore"]["eventReceipts"]
                    accepted[key] = {"source": source, "receipt": receipt, "monster": hunt["monsterId"],
                        "event": hunt["eventId"], "healthAfter": hunt["healthAfter"],
                        "frozenHunt": hunt, "origin": "current-round-real-encounter",
                        "tracePath": str(trace_path), "priorCheckpointSha256": natural_resume.CHECKPOINT_SHA if resumed else None}
                    self.note("natural-new-experience-source", accepted[key])
                self.kept["naturalHunts"] = accepted
                if len(accepted) >= 14 and current["growth"]["129"]["level"] >= 2:
                    self.note("fourteen-real-wins-and-upgrade", {"hero": 129, "sources": accepted,
                        "before": initial["growth"]["129"], "after": current["growth"]["129"],
                        "natural": True, "fixtureExperience": 0, "seedChosen": False})
                    self.checkpoint("natural-grown", natural=True)
                    break
                dispatch = (current["explore"].get("dispatches") or {}).get("129")
                waiting = not dispatch or dispatch["phase"] == 0 and dispatch["stamina"] <= 0
                if waiting and current["items"].get("77111", 0) == 0:
                    self.craft("Inn", 1)
                    self.show_map()
                if waiting and current["healthPoints"].get("129", 0) == 0 and current["items"].get("77101", 0) == 0:
                    self.craft("Hospital", 1)
                    self.show_map()
                if time.monotonic() - segment_start >= 120:
                    segment.__exit__(None, None, None)
                    self.files.append(label + "-manifest.json")
                    segment = None
                time.sleep(.35)
            else:
                raise EvidenceIncomplete("Bounded real-play window did not reach cumulative14 genuine60EXP receipts and level2 for129; existing paid/material/seed/clock state preserved")
        finally:
            if segment is not None:
                segment.__exit__(None, None, None)
                self.files.append(label + "-manifest.json")
            self.r.call("CompletionReviewObserver", "EndTrace")
            self.files.append("natural-experience-native.jsonl")
            if trace_path.is_file():
                trace_hash = sha(trace_path)
                for source in accepted.values():
                    if source.get("origin") == "current-round-real-encounter":
                        source["traceSha256"] = trace_hash
                self.kept["naturalHunts"] = accepted
                self.note("cumulative-real-source-final-hashes", {"sources": accepted,
                    "trace": str(trace_path), "traceSha256": trace_hash,
                    "priorRealSources": 13 if resumed else 0, "natural": True, "seedChosen": False})

    def hunting_input(self, name, hero=125, health=None, legacy=False, event=None):
        path = self.growth_fixture(name, hero=hero, health=health)
        events = self.call("Configuration", "exploreDispatchEventConfig")
        event = event or min(int(key) for key, row in events.items() if row["MonsterID"] > 0)
        receipt = "mw070-" + self.r.current_case + ":1"
        hunting = self.note(name + "-production-frozen-hunting", self.call("Hunting", str(path), hero, event, receipt))
        def change(saved, tasks):
            dispatch = deepcopy((saved["explore"].get("dispatches") or {}).get(str(hero), {}))
            dispatch.update(heroId=hero, dispatchId=receipt.rsplit(":", 1)[0], sequence=1, areaId=events[str(event)]["AreaID"],
                phase=3, stamina=1, pendingStamina=0, staminaCapacity=5, eventId=event, startedTicks=ticks() - 1,
                endTicks=ticks(), hunting=deepcopy(hunting))
            dispatch.setdefault("seed", 0)
            if legacy: dispatch["hunting"]["experienceVersion"] = 0
            saved["explore"]["dispatches"] = {str(hero): dispatch}
            if health is not None: saved["healthPoints"][str(hero)] = health
        result = self.fixture(name + "-due", change, ["one explicit detached Executing event and frozen actual resolver result", "no live arrival", "legacy version0 when requested"], source="natural")
        return result, hunting

    def E02(self):
        events = self.call("Configuration", "exploreDispatchEventConfig")
        event = max(int(key) for key, row in events.items() if row["MonsterID"] > 0)
        path, hunting = self.hunting_input("losing-hunt", health=1, event=event)
        assert not hunting["report"]["won"], "Declared hardest-original-monster 1HP loss fixture unexpectedly won; no seed retries"
        value = self.note("due-loss", self.call("DispatchOperation", str(path), ticks() + 10000000))
        assert value["liveUnchanged"] and value["after"]["heroExperienceReceipts"] == value["before"]["heroExperienceReceipts"]
        replay = self.r.output / "E02-repeat-due.json"
        replay.write_text(json.dumps(value["after"]), encoding="utf-8")
        again = self.note("same-event-repeat", self.call("DispatchOperation", str(replay), ticks() + 10000000))
        assert again["after"]["heroExperienceReceipts"] == value["after"]["heroExperienceReceipts"]

    def E03(self):
        path, hunting = self.hunting_input("old-frozen", legacy=True)
        value = self.note("old-version-no-refill", self.call("DispatchOperation", str(path), ticks() + 10000000))
        assert value["liveUnchanged"]
        assert value["after"]["heroExperienceReceipts"] == value["before"]["heroExperienceReceipts"]
        assert value["after"]["growth"] == value["before"]["growth"]

    def E04(self):
        self.require_kept("naturalHunts", "natural-grown")
        if len(self.kept["naturalHunts"]) < 14:
            raise EvidenceIncomplete("E04 blocked: E01 has not produced cumulative14 actual129 winning sources")
        path = self.kept["natural-grown"]
        saved = json.loads(json.loads(path.read_bytes())[VILLAGE])
        assert saved["growth"]["129"]["level"] >= 2 and saved["growth"]["129"]["exp"] >= 840
        self.note("retained-natural-upgrade", {"path": str(path), "sha256": sha(path), "sources": self.kept["naturalHunts"], "notFixture": True})

    def E05(self):
        chain = self.detached(self.growth_fixture("cumulative-threshold", health=470), "cumulative")
        for amount, target in ((799, 1), (1, 2), (900, 3), (5000, None)):
            receipt = "mw070:E05:" + str(amount)
            value, evidence = chain.experience(125, receipt, amount)
            self.files.append(evidence)
            self.note("cumulative-oracle", ledger.experience(value["before"], value["after"], 125, receipt, amount))
            assert target is None or value["after"]["growth"]["125"]["level"] == target
            again, evidence = chain.experience(125, receipt, amount)
            self.files.append(evidence)
            ledger.exact_rejection(again["before"], again["after"], again["accepted"])
        for hero, receipt, amount in ((125, "negative", -1), (125, "zero", 0), (181, "unowned", 60), (125, "", 60)):
            value, evidence = chain.experience(hero, receipt, amount)
            self.files.append(evidence)
            ledger.exact_rejection(value["before"], value["after"], value["accepted"])

    def E06(self):
        path = self.growth_fixture("village-gate", settlement=1)
        chain = self.detached(path, "gate")
        value, evidence = chain.experience(125, "mw070:E06", 5000)
        self.files.append(evidence)
        self.note("gate-oracle", ledger.experience(value["before"], value["after"], 125, "mw070:E06", 5000))
        assert value["after"]["growth"]["125"] == {"star": value["after"]["growth"]["125"]["star"], "level": 5, "exp": 5000}
        advanced = deepcopy(value["after"])
        advanced["settlementLevel"] = 2
        target = self.r.output / "E06-legal-gate-change-detached.json"
        target.write_text(json.dumps(advanced), encoding="utf-8")
        after = self.growth_op(target, "Advance")
        assert after["after"]["growth"]["125"]["level"] > 5
        assert after["after"]["growth"]["125"]["exp"] == 5000
        assert after["after"]["heroExperienceReceipts"] == value["after"]["heroExperienceReceipts"]
        for building, expected in ((999999, False), (60018, True), (60023, True)):
            row = {"NeedBuildingType": building, "NeedBuildingLevel": 1}
            tested = self.growth_op(target, "Building", argument=json.dumps(row))
            assert tested["accepted"] == expected and tested["before"] == tested["after"]

    def E07(self):
        maximum_settlement = max(row["ID"] for row in ledger.source("guildlevel"))
        path = self.growth_fixture("final-max", level=59, exp=239599, health=470, settlement=maximum_settlement)
        chain = self.detached(path, "max")
        value, evidence = chain.experience(125, "mw070:E07", 9223372036854775807)
        self.files.append(evidence)
        self.note("max-oracle", ledger.experience(value["before"], value["after"], 125, "mw070:E07", 9223372036854775807))
        assert value["after"]["growth"]["125"]["level"] == 60
        assert value["after"]["growth"]["125"]["exp"] == 239600
        again, evidence = chain.experience(125, "mw070:E07:cap", 60)
        self.files.append(evidence)
        assert again["accepted"] and again["after"]["heroExperienceReceipts"]["125:mw070:E07:cap"]["credited"] == 0
        self.install(chain.path, changes=["explicit final-level boundary; 239600 cumulative and existing470HP"])
        with self.video("actual-max-hero-experience-display"):
            self.r.open()
            self.r.choose(125)
            self.r.attributes("AttributeClick")
            self.r.page("max-level-detail")
            self.r.click("BackClick")
            self.r.click("CloseClick")

    def E08(self):
        self.r.paid()
        self.note("old-paid-service-exact-method", {"source": "Existing HeroReviewObserver.PaidService and retained hospital SHA3ae518...", "deadlineRecomputed": False})
        for hero, health in ((125, 470), (129, 0)):
            chain = self.detached(self.growth_fixture("hp-" + str(hero), hero=hero, health=health), "hp-" + str(hero))
            value, evidence = chain.experience(hero, "mw070:E08:" + str(hero), 5000)
            self.files.append(evidence)
            self.note("hp-growth-oracle", ledger.experience(value["before"], value["after"], hero, "mw070:E08:" + str(hero), 5000))
            for key in ("hospital", "inn", "heroGold", "heroGoldById", "blacksmith", "items"):
                assert value["before"][key] == value["after"][key]

    def E09(self):
        self.require_kept("naturalHunts", "natural-grown")
        if len(self.kept["naturalHunts"]) < 14:
            raise EvidenceIncomplete("E09 blocked:129 actual first-upgrade checkpoint absent")
        self.install(self.kept["natural-grown"], natural=True)
        self.close("UIBattleEntry")
        def eligible():
            state = self.r.deployment()
            return state if any(row["heroId"] == 129 and row["eligible"] for row in state["owned"]) else None
        self.note("actual-grown-hero-service-release", self.r.wait(eligible,
            "natural grown129 completes any actual paid recovery before new gathering", 180))
        with self.video("natural-grown-attributes-and-deploy"):
            self.r.open()
            self.r.choose(129)
            self.r.attributes("AttributeClick")
            self.r.page("natural-grown-detail")
            self.r.click("BackClick")
            self.r.click("CloseClick")
            self.actual_deployment(fast=True)
        self.actual_battle(129, "natural-grown-new-battle")
        self.checkpoint("natural-battled", natural=True)

    def E10(self):
        self.require_kept("natural-battled")
        for hero, health in ((125, 0), (129, 1)):
            path = self.growth_fixture("eligible-" + str(hero), hero=hero, health=health)
            value = self.note("resources-and-business", self.call("Resources", str(path), hero))
            assert value["battle"] and value["world"]
            assert value["eligible"] == (health > 0)
        self.install(self.kept["natural-battled"], natural=True)
        self.normal_restart_check("grown-and-battle")
        self.kept["natural-final"] = self.checkpoint("natural-final", natural=True)

    def actual_battle(self, hero, label):
        with self.video(label):
            before = self.state("before-real-gather")
            self.note("real-map-entry", json.loads(self.r.call("MiniwowHomeProbe", "ClickEntry", 401)))
            self.r.click("StageClick")
            self.r.wait(lambda: self.r.ready("GatherClick"), "actual stage Gather", 25)
            self.r.click("GatherClick")
            ready = self.r.wait(lambda: value if (value := self.r.parsed("Gathering")) and value["ready"]
                and value["depart"]["hitOwnsCenter"] else None, "actual all-member gathering arrivals", 100)
            report = self.note("real-gathered-report", ready)["report"]
            from hero_audit import verify_member
            self.note("actual-member-growth-consumer", verify_member(before, report, hero))
            self.note("round-hp-ledger", audit_report(report))
            assert report["orderVersion"] == 5
            assert self.note("native-departure", self.r.parsed("ClickDeparture"))["accepted"]
            self.r.wait(lambda: self.r.ready("ContinueClick"), "actual battle playback", 60)
            self.r.click("ContinueClick")
            self.r.wait(lambda: value if (value := self.r.parsed("HeroBattleReturn", False)) and value["active"]
                and value["interactable"] and value["hitOwnsCenter"] else None, "actual final return", 200)
            played = self.note("actual-settled-report", self.r.parsed("Report"))
            assert played["attemptId"] == report["attemptId"]
            assert self.note("native-return", self.r.parsed("HeroBattleReturn", True))["accepted"]
            self.r.wait(lambda: self.r.observe()["input"], "actual town after result", 35)
            after = self.state("real-battle-returned")
            assert report["attemptId"] in after["fightReceipts"]
            assert before["growth"] == after["growth"]
            assert before["heroExperienceReceipts"] == after["heroExperienceReceipts"]

    def hero_ui_fixture(self, name="hero-links", star=1):
        definitions = {row["ID"]: row for row in ledger.source("hero")}
        def change(saved, tasks):
            saved["growth"]["125"].update(star=star, level=1, exp=0)
            saved["items"]["31125"] = 1000
            saved["recruit"].update(pendingCall=0, pendingCallReceipt="", pendingRewards=[])
            saved["explore"]["dispatches"] = {}
        path = self.fixture(name, change, ["125 star/material UI boundary", "clear presentation queues and detached passive dispatch for UI isolation"])
        self.install(path, changes=["isolated hero UI star/material fixture"])
        self.r.open()
        self.r.choose(125)
        return path

    def link(self, expected=None):
        target, files = actual_link(self.r, expected)
        self.files.extend(files)
        page = self.page("UIHero")["pages"][0]
        assert page["bindings"]["LinkVisible"] and page["bindings"]["LinkDescription"]
        links = self.call("Configuration", "heroDescriptionLinkConfig")
        row = next(value for value in links.values() if value["Href"] == target["href"])
        assert row["Description"]
        self.note("actual-href-language-identity", {"href": target["href"], "sourceConfig": row,
            "visibleDescription": page["bindings"]["LinkDescription"], "runtimeBuffInstance": False})
        return target

    def dismiss_link(self):
        assert self.r.pointer("LinkDismissClick", outside=True)
        page = self.page("UIHero")["pages"][0]
        assert not page["bindings"]["LinkVisible"] and page["bindings"]["BubbleVisible"]

    def L01(self):
        import source_audit
        self.note("independent-original-href-and-language-projection", source_audit.hrefs())

    def L02(self):
        self.hero_ui_fixture(star=3)
        with self.video("learned-and-later-version-word-pointers"):
            for name in ("Skill0Click", "Skill1Click", "Skill2Click"):
                self.r.click(name)
                self.page("UIHero")
                if self.call("Links")["rows"]:
                    self.link("Buff_9")
                    self.dismiss_link()
                assert self.r.pointer("BubbleDismissClick", outside=True)
            self.r.click("BackClick")
            self.r.choose(139)
            self.r.click("Skill0Click")
            for href in ("Buff_12", "Buff_4"):
                self.link(href)
                self.dismiss_link()
            assert self.r.pointer("BubbleDismissClick", outside=True)

    def L03(self):
        self.hero_ui_fixture(star=1)
        with self.video("confirmation-result-original-href"):
            self.r.click("ChangeClick")
            self.link("Buff_9")
            self.dismiss_link()
            assert self.r.pointer("BubbleDismissClick", outside=True)
            self.r.click("UpgradeClick")
            self.r.click("ModalSkillClick")
            self.link("Buff_9")
            self.dismiss_link()
            assert self.r.pointer("BubbleDismissClick", outside=True)
            self.r.click("ConfirmClick")
            self.r.wait(lambda: self.r.ready("ResultClick"), "real star result", 20)
            self.r.click("NextSkillClick")
            self.link("Buff_9")
            self.dismiss_link()
            assert self.r.pointer("BubbleDismissClick", outside=True)
            self.r.click("ResultClick")
            self.r.click("BackClick")
            self.r.click("CloseClick")
        growth = self.call("Configuration", "heroGrowthConfig")
        limited = min(int(key) for key, value in growth.items() if value["Limit"])
        # Task-style durable presentation fixtures exercise generic obtained pages without granting a reward.
        for hero in (145, limited):
            def change(saved, tasks):
                saved["recruit"]["heroes"] = sorted(set(saved["recruit"]["heroes"]) | {hero})
                saved["growth"][str(hero)] = {"star": growth[str(hero)]["InitStar"], "level": 1, "exp": 0}
                saved["recruit"].update(pendingCall=0, pendingCallReceipt="", pendingRewards=[
                    {"taskId": 0, "itemId": 30000 + hero, "heroId": hero, "newHero": True, "fragments": 0, "callReceipt": ""}])
            path = self.fixture("obtained-" + str(hero), change, ["explicit pending reward presentation and owned growth; no reward transaction/natural acquisition"])
            self.install(path, changes=["declared obtained-page presentation fixture"])
            with self.video("obtained-skill-and-limit-" + str(hero)):
                self.wait_page("UIHeroReward")
                page = self.page("UIHeroReward")["pages"][0]
                assert page["bindings"]["LimitedVisible"] == growth[str(hero)]["Limit"]
                for slot in range(3):
                    self.click("UIHeroReward", "SkillDetail" + str(slot) + "Click")
                    self.wait_page("UIHero")
                    if self.call("Links")["rows"]:
                        self.link()
                        self.dismiss_link()
                    assert self.r.pointer("BubbleDismissClick", outside=True)
                    self.r.wait(lambda: not self.call("Page", "UIHero")["pages"], "obtained explanation closes to same original page", 20)
                self.close("UIHeroReward")

    def L04(self):
        self.hero_ui_fixture(star=3)
        with self.video("scroll-clipping-and-overlay-ownership"):
            self.r.click("Skill0Click")
            before = self.note("linked-glyphs-before-scroll", self.call("Links"))
            text = next(row for row in before["rows"] if row["hit"] and row["ownsRaycast"])
            corners = text["textBounds"]
            candidate = None
            for x in (.1, .3, .5, .7, .9):
                for y in (.1, .3, .5, .7, .9):
                    px = corners[0][0] + x * (corners[2][0] - corners[0][0])
                    py = corners[0][1] + y * (corners[2][1] - corners[0][1])
                    hit = self.call("TextPoint", text["instance"], px, py)
                    if hit["ownsRaycast"] and not hit["linked"]:
                        candidate = (px, py)
                        break
                if candidate:
                    break
            assert candidate, "No visible non-link point in the same actual description"
            self.note("actual-nonlink-text-pointer", self.call("ClickText", text["instance"], *candidate))
            assert not self.page("UIHero")["pages"][0]["bindings"]["LinkVisible"]
            self.r.scroll("FollowingEffects")
            after = self.note("linked-glyphs-after-real-drag", self.call("Links"))
            assert before["frame"] < after["frame"]
            self.link("Buff_9")
            covered = self.note("glyphs-covered-by-description-layer", self.call("Links"))
            assert not any(row["ownsRaycast"] for row in covered["rows"]), "Underlying linked text clicks through its explanation overlay"
            self.dismiss_link()
            assert any(row["hit"] and row["ownsRaycast"] for row in self.call("Links")["rows"])
            assert self.r.pointer("BubbleDismissClick", outside=True)

    def L05(self):
        self.hero_ui_fixture(star=3)
        self.r.click("BackClick")
        self.r.click("CloseClick")
        with self.video("short-long-safe-area-word-pointers", resize=True):
            for height in (1920, 2400):
                self.r.call("MiniwowHomeProbe", "SetResolution", 1080, height)
                self.r.wait(lambda: self.r.parsed("HeroPage")["height"] == height, "actual viewport height", 15)
                self.note("safe-area", json.loads(self.r.call("EquipmentReviewObserver", "ApplySafeArea", height == 2400)))
                self.r.open()
                self.r.choose(125)
                self.r.click("Skill0Click")
                self.link("Buff_9")
                self.page("UIHero")
                self.dismiss_link()
                assert self.r.pointer("BubbleDismissClick", outside=True)
                self.r.click("BackClick")
                self.r.click("CloseClick")

    def L06(self):
        with self.video("geometry-roundtrip-release-reopen", resize=True):
            for height in (2160, 2340, 1920):
                self.r.call("MiniwowHomeProbe", "SetResolution", 1080, height)
                self.r.wait(lambda: self.r.parsed("HeroPage")["height"] == height, "intermediate actual geometry", 15)
                self.r.open()
                self.r.choose(125)
                self.r.click("Skill0Click")
                self.link("Buff_9")
                self.dismiss_link()
                assert self.r.pointer("BubbleDismissClick", outside=True)
                self.r.click("BackClick")
                self.r.click("CloseClick")
            self.r.call("EquipmentReviewObserver", "ApplySafeArea", False)
        before = self.state()
        self.r.return_login("link delegate and Widget cleanup")
        self.note("all-hero-pages-released", self.call("Page", "UIHero"))
        assert not self.call("Page", "UIHero")["pages"]
        self.r.full_restart()
        self.r.load_observer()
        after = self.state()
        assert before["growth"] == after["growth"] and before["heroReceipts"] == after["heroReceipts"]

    def representative_fixture(self, name, heroes=(145,)):
        definitions = {row["ID"]: row for row in ledger.source("hero")}
        def change(saved, tasks):
            saved["recruit"]["heroes"] = sorted(set(saved["recruit"]["heroes"]) | set(heroes))
            saved["recruit"].update(pendingCall=0, pendingCallReceipt="", pendingRewards=[])
            saved["explore"]["dispatches"] = {}
            saved["hospital"]["visits"] = {}
            saved["inn"]["visits"] = {}
            for hero in heroes:
                saved["growth"][str(hero)] = {"star": definitions[hero]["InitStar"], "level": 1, "exp": 0}
                saved["healthPoints"].pop(str(hero), None)
        return self.fixture(name, change, ["isolated representative ownership/growth", "clear active services/dispatch to isolate requested mechanism", "original model identity preserved"])

    def B01(self):
        path = self.representative_fixture("145-resource-and-domain")
        value = self.note("145-separate-qualification-and-resources", self.call("Resources", str(path), 145))
        assert value["owned"] and value["eligible"] and value["battle"] and value["world"]
        def unowned(saved, tasks):
            saved["recruit"]["heroes"] = [hero for hero in saved["recruit"]["heroes"] if hero != 145]
            saved["growth"].pop("145", None)
        absent = self.fixture("145-unowned", unowned, ["145 absent ownership only"])
        value = self.note("145-resource-is-not-ownership", self.call("Resources", str(absent), 145))
        assert not value["owned"] and not value["eligible"] and value["battle"]
        source = ROOT / "tools/hero-system/completion/representative-resources.json"
        self.note("reviewed-original-native-resources", {"path": str(source), "sha256": sha(source),
            "145BusinessRepresentative": True, "otherAddedModelsAreIsolatedPlaybackOnly": True})

    def B02(self):
        path = self.representative_fixture("145-real-business-flow")
        self.install(path, changes=["explicit145 ownership; source skeleton and real business entry"])
        with self.video("145-original-detail-and-real-deployment"):
            deployed = self.actual_deployment(fast=True)
            assert any(slot["ownedHeroId"] == 145 for slot in deployed["projectedDeployment"]["slots"])
        self.actual_battle(145, "145-real-gather-skill-settle-return")
        self.checkpoint("145-battled")

    def archived_total05_B03(self):
        path = self.representative_fixture("145-services")
        resource = self.note("145-max", self.call("Resources", str(path), 145))
        typed = json.loads(path.read_bytes())
        saved = json.loads(typed[VILLAGE])
        saved["healthPoints"]["145"] = resource["maxHealth"] // 2
        typed[VILLAGE] = json.dumps(saved)
        path.write_text(json.dumps(typed), encoding="utf-8")
        service = self.growth_op(path, "Hospital", hero=145)
        assert service["accepted"] and service["after"]["hospital"]["visits"]["145"]["paidGold"] == 0
        hunt = self.note("145-original-hunting", self.call("Hunting", str(path), 145, 1, "mw070:B03:1"))
        assert hunt["heroId"] == 145 and hunt["report"]["formation"][0]["members"][0]["modelId"] == 145
        ids = set(saved["recruit"]["heroes"]) | {saved["heroId"]}
        maxima = {str(identity): self.call("Resources", str(path), identity)["maxHealth"] for identity in ids}
        saved["healthPoints"] = maxima
        saved["healthPoints"]["145"] = resource["maxHealth"] // 2
        saved["heroGoldById"]["145"] = 1000
        saved["items"].update({"77101": 5, "77111": 0})
        saved["deployment"] = {"version": 1, "slots": []}
        saved["hospital"].update(visits={}, automatic=False)
        saved["inn"].update(visits={}, automatic=False)
        saved["explore"]["dispatches"] = {}
        typed[VILLAGE] = json.dumps(saved, ensure_ascii=False)
        world_path = self.r.output / "B03-145-isolated-world-service-input.json"
        world_path.write_text(json.dumps(typed, ensure_ascii=False), encoding="utf-8")
        declared = ["explicit owned145 original3star and half actual HP", "other owned HP at actual maxima",
            "145 personal wallet1000, medicine5, food0", "empty valid deployment and detached service/dispatch queues",
            "no seed edited, no natural rewards or production wallet grant claimed"]
        with self.video("145-real-world-hospital-intake"):
            self.install(world_path, changes=declared)
            paid = self.r.wait(lambda: value if (value := self.call("World", 145)).get("visit")
                and value["visit"]["phase"] == 3 and value["visit"]["paidGold"] > 0 else None,
                "145 actual Actor13 hospital route arrives and pays", 150)
            self.note("145-actual-native-paid-service", paid)
            assert paid["actorId"] == 13 and paid["present"]
            assert any("hero_20045" in shape["skeleton"] for shape in paid["shapes"])
            visit = paid["visit"]
            assert paid["gold"] == 1000 - visit["paidGold"] and paid["items"]["77101"] == 4
            assert paid["hospitalRevenue"] == saved["hospitalRevenue"] + visit["paidGold"]
            self.checkpoint("145-paid-service")
        self.normal_restart_check("145-real-paid-service")
        with self.video("145-restored-world-service-completion"):
            complete = self.r.wait(lambda: value if (value := self.call("World", 145)).get("visit")
                and value["visit"]["phase"] == 5 and value["health"] == value["maximum"] else None,
                "145 original service deadline recovers HP and exits", 90)
            self.note("145-real-service-persisted-and-completed", complete)
            for key in ("visitId", "heroId", "startTicks", "endTicks", "paidGold", "productId"):
                assert complete["visit"][key] == visit[key]
            assert complete["gold"] == paid["gold"] and complete["items"]["77101"] == 4
        with self.video("145-real-world-exploration-departure-and-return"):
            self.actual_deployment(target=145)
            observations = []
            departed = False
            deadline = time.monotonic() + 180
            while time.monotonic() < deadline:
                value = self.call("World", 145)
                observations.append(value)
                dispatch = value.get("dispatch")
                if dispatch and dispatch["phase"] in (1, 2, 3, 4, 5):
                    departed = True
                if departed and dispatch and dispatch["phase"] == 0 and dispatch["sequence"] > 0:
                    break
                time.sleep(.3)
            else:
                raise AssertionError("145 actual world departure and completed original return were not observed")
            self.note("145-real-world-dispatch-observations", observations)
            assert departed and any(item["actorId"] == 13 and item["present"] for item in observations)
            assert len({tuple(item["position"]) for item in observations if item["position"]}) > 1
        self.checkpoint("145-world-consumers")
        console = self.note("145-world-consumer-original-console", self.r.cli("console", "--type", "error", "--count", "100"))
        assert not any("HomeHospitalWorldView" in entry["message"] or "HomeInnWorldView" in entry["message"]
            for entry in console["entries"]), "Actual145 service world consumer raised a production exception"
        self.note("145-hunt-hp-ledger", audit_report(hunt["report"]))
        self.service_regression145()

    def service_regression145(self):
        # Separate declared resource input, never natural129 progress or an invented paid receipt.
        saved = self.state("145-before-inn-and-forge-regression")
        typed = json.loads(self.kept["145-world-consumers"].read_bytes())
        saved["deployment"] = {"version": 1, "slots": []}
        saved["healthPoints"]["145"] = self.call("Resources", str(self.kept["145-world-consumers"]), 145)["maxHealth"]
        saved["items"]["77111"] = 5
        saved["heroGoldById"]["145"] = 1000
        saved["explore"]["dispatches"]["145"].update(phase=0, stamina=0, staminaCapacity=5, hunting=None)
        definitions = self.call("Configuration", "blacksmithHeroConfig")
        trade = definitions["145"]["Trade"]
        recipes = self.call("Configuration", "blacksmithRecipeConfig")
        recipe = min((row for row in recipes.values() if row["Trade"] == trade), key=lambda row: row["ID"])
        costs = self.call("Configuration", "blacksmithCostConfig")
        declared_materials = {}
        for cost in costs.values():
            if cost["RecipeID"] == recipe["ID"]:
                key = str(cost["ItemID"])
                saved["items"][key] = max(saved["items"].get(key, 0), cost["Amount"])
                declared_materials[key] = saved["items"][key]
        typed[VILLAGE] = json.dumps(saved, ensure_ascii=False)
        path = self.r.output / "B03-145-inn-forge-isolated-input.json"
        path.write_text(json.dumps(typed, ensure_ascii=False), encoding="utf-8")
        self.note("145-inn-forge-isolation", {"path": str(path), "sha256": sha(path),
            "declared": {"full145HP": saved["healthPoints"]["145"], "food": 5, "personal145Gold": 1000,
                "deployment": [], "145stamina": 0, "minimumRecipeMaterials": declared_materials},
            "businessServiceStartsUnpaid": True, "notNaturalRewards": True, "seedEdited": False})
        self.install(path, changes=["explicit145 fullHP/zero stamina, food5/personalGold1000, empty deployment", "minimum actual forge recipe costs; no stock/equipment/paid order injected"])
        with self.video("145-real-inn-intake-and-original-feedback"):
            self.r.walk_to(60017)
            self.click("UIHomeBuildingEntries", "HotelClick")
            rows = self.note("145-inn-actual-filter-and-portraits", self.call("ServiceRows", "Inn"))
            assert any(row["heroId"] == 145 for row in rows["rows"])
            self.close("UIInn")
            paid = self.r.wait(lambda: value if (value := self.call("World", 145)).get("innVisit")
                and value["innVisit"]["phase"] == 3 and value["innVisit"]["paidGold"] > 0 else None,
                "145 actual original-model inn arrival and payment", 150)
            self.note("145-actual-inn-paid", paid)
        self.normal_restart_check("145-real-paid-inn")
        with self.video("145-real-inn-persisted-recovery-feedback"):
            done = self.r.wait(lambda: value if (value := self.call("World", 145)).get("innVisit")
                and value["innVisit"]["phase"] == 5 and value["power"] == value["powerCapacity"] else None,
                "145 actual original inn power recovery and return", 90)
            self.note("145-inn-completed", done)
            for key in ("visitId", "startTicks", "endTicks", "paidGold", "productId"):
                assert done["innVisit"][key] == paid["innVisit"][key]
            assert done["gold"] == paid["gold"]
        with self.video("145-real-forge-selection-purchase-and-result-feedback"):
            self.r.walk_to(60002)
            self.click("UIHomeBuildingEntries", "ForgeClick")
            self.wait_page("UIBlacksmith")
            catalog = self.note("145-forge-actual-unlocked-recipes", self.call("ServiceRows", "Blacksmith"))
            if recipe["ID"] not in {row["ID"] for row in catalog["recipes"]}:
                raise EvidenceIncomplete("145 matching original forge recipe is not actually unlocked; no gate override")
            self.click("UIBlacksmith", "RecipesClick")
            assert self.r.call("MiniwowBlacksmithProbe", "ClickEntry", recipe["ID"], False).lower() == "true"
            before = self.state("145-before-actual-forge")
            self.click("UIBlacksmithConfirm", "ConfirmClick")
            after = self.state("145-after-actual-forge")
            new = {item["id"] for item in after["blacksmith"]["shelf"]} - {item["id"] for item in before["blacksmith"]["shelf"]}
            assert len(new) == 1
            equipment = next(iter(new))
            self.click("UIBlacksmith", "HeroClick")
            rows = self.note("145-forge-actual-filter-portraits", self.call("ServiceRows", "Blacksmith"))
            assert any(row["heroId"] == 145 for row in rows["rows"])
            for _ in range(8):
                row = next(item for item in self.call("ServiceRows", "Blacksmith")["rows"] if item["heroId"] == 145)
                if any(button["active"] and button["interactable"] and button["ownsRaycast"] for button in row["buttons"]):
                    break
                assert self.r.call("EquipmentReviewObserver", "ScrollBuyers").lower() == "true"
                self.r.wait(lambda: json.loads(self.r.call("EquipmentReviewObserver", "BuyerDragResult")), "original buyer drag", 15)
            else:
                raise EvidenceIncomplete("145 actual buyer row unreachable after finite original drags")
            assert self.r.call("MiniwowEquipmentProbe", "ClickHeroEntry", 145).lower() == "true"
            assert self.call("ServiceRows", "Blacksmith")["selectedHero"] == 145
            assert self.r.call("MiniwowBlacksmithProbe", "ClickEntry", equipment, True).lower() == "true"
            trace = self.r.output / "B03-145-real-equipment-feedback-native.jsonl"
            self.r.call("CompletionReviewObserver", "BeginTrace", str(trace))
            try:
                self.click("UIBlacksmithConfirm", "ConfirmClick")
                self.close("UIBlacksmith")
                def settled():
                    value = self.call("World", 145)
                    has_result = any(any(item["heroId"] == 145 for item in view["results"]) for view in value["purchaseFeedback"])
                    equipped = value["equipped"].get("145")
                    return value if equipped and equipped["id"] == equipment and not has_result \
                        and not any(order["heroId"] == 145 for order in value["purchases"]) else None
                final = self.note("145-actual-counter-sale-and-complete-feedback", self.r.wait(settled, "real145 counter arrival/commit/2s attributes/4s equipment cleanup", 120))
                assert final["gold"] == done["gold"] - recipe["Price"]
            finally:
                self.r.call("CompletionReviewObserver", "EndTrace")
            stages = [item for raw in trace.read_text(encoding="utf-8").splitlines()
                for view in json.loads(raw)["purchaseFeedback"] for item in view["results"] if item["heroId"] == 145]
            assert any(item["attributesActive"] for item in stages) and any(item["equipmentActive"] for item in stages)
            self.note("145-original-feedback-stages", {"stages": stages, "trace": str(trace), "sha256": sha(trace), "identity": equipment, "recipe": recipe["ID"]})
            self.files.append(trace.name)

    def B04(self):
        import source_audit
        result = self.note("independent-full-original-closure", source_audit.closure())
        assert result["counts"]["skills"] == 582 and result["counts"]["buffs"] == 575

    def B05(self):
        import numeric
        result = numeric.run(self.r.output / "independent-current-semantic-and-speed")
        self.kept["numeric"] = result
        self.note("independent-current-semantic-result", result)
        assert not result["sourceChanged"]
        assert result["exit"] == 0 and result["cases"] and all(row["passed"] for row in result["cases"])
        self.files.append("independent-current-semantic-and-speed/compile-run.json")

    def B06(self):
        self.require_kept("numeric")
        result = self.kept["numeric"]
        rows = [row for row in result["cases"] if row["id"].startswith("SPEED")]
        assert len(rows) >= 8 and all(row["passed"] for row in rows)
        self.note("actual-v5-private-order-boundaries", rows)

    def B07(self):
        v3 = self.r.output / "retained-legal-v3-report.json"
        v3.write_text(json.dumps(json.loads(json.loads(LEGAL.read_bytes())[VILLAGE])["lastFight"]), encoding="utf-8")
        paths = [LIB / "MultiPartyBattle/acceptance/candidate02-boundary-inputs/actual-legacy3-report.json",
                 LIB / "MultiPartyBattle/acceptance/candidate02-boundary-inputs/actual-legacy4-report.json",
                 v3,
                 Path("D:/sv_client/miniwow-parallel-battle-20261211/GameCLI/examples/unitys/miniwow/tools/battle-system/rules/check/report-101005.json")]
        baseline = LIB / "HeroCompletion/legacy-capture-baseline"
        baseline_record = json.loads((baseline / "compile-run.json").read_bytes())
        failures = []
        for index, path in enumerate(paths):
            try:
                assert sha(path) == baseline_record["inputs"][index]["sha256"]
                original = json.loads(path.read_bytes())
                value = self.note("old-freeze-roundtrip", self.call("Archive", str(path)))
                raw_comparison = frozen_equal(original, value["captured"])
                self.note("legacy-raw-comparison-not-normalized", raw_comparison)
                prior_path = baseline / (str(index) + "-baseline-capture.json")
                comparison = frozen_equal(json.loads(prior_path.read_bytes()), value["captured"])
                self.note("legacy-prior-Capture-baseline-comparison", comparison)
                assert comparison["semanticExact"], comparison
                assert value["captured"].get("orderVersion") is None
                self.note("old-freeze-source", {"path": str(path), "sha256": sha(path),
                    "priorCapture": str(prior_path), "priorCaptureSha256": sha(prior_path),
                    "baselineCompiler": str(baseline / "compile-run.json"),
                    "baselineCompilerSha256": sha(baseline / "compile-run.json"), "notRecalculated": True})
            except Exception as error:
                failures.append({"path": str(path), "error": str(error)})
        path = self.representative_fixture("v5-hunt")
        hunt = self.note("v5-hunting-two-side-order", self.call("Hunting", str(path), 145, 1, "mw070:B07:1"))
        assert hunt["report"]["orderVersion"] == 5
        self.note("v5-hunting-ordered-ledger", audit_report(hunt["report"]))
        assert not failures, failures

    def playback_report(self, family="animations"):
        report_key = "mechanism-report-" + family
        contract_key = "mechanism-contract-" + family
        if report_key in self.kept:
            return self.kept[report_key]
        blocked = self.kept.get("blockedMechanismFamilies", {})
        if family in blocked:
            raise EvidenceIncomplete("Previously failed production mechanism family; no repeated dependency call: "
                                     + json.dumps(blocked[family], ensure_ascii=False))
        groups = {"animations": [[132, 155], [125], [129]], "hide": [[152, 158], [125], [129]],
            "lightning": [[153, 161], [125], [129]], "delegate": [[157], [145], [125]],
            "projectiles": [[125, 129], [133, 139], [143, 127]]}
        party = groups[family]
        path = self.representative_fixture("new-original-model-playback-" + family,
            heroes=tuple(identity for lane in party for identity in lane))
        try:
            value = self.note("original-model-declared-six-round-response", self.call("MechanismCombat", str(path),
                json.dumps(party)))
        except Exception as error:
            self.kept.setdefault("blockedMechanismFamilies", {})[family] = {
                "case": self.r.current_case, "failure": str(error), "originalFailurePreserved": True}
            raise
        self.note("declared-playback-hp-ledger", audit_report(value["report"]))
        target = self.r.output / ("mechanism-declared-produced-report-" + family + ".json")
        target.write_text(json.dumps(value["report"], ensure_ascii=False, indent=2), encoding="utf-8")
        self.kept[report_key] = target
        self.kept[contract_key] = value
        return target

    def B08(self):
        path = self.playback_report()
        plays = report_plays(self.kept["mechanism-contract-animations"]["report"])
        assert {2003201, 2005501} <= plays
        self.isolated_playback(path, "animation-particle-arrays", speeds=(1, 2))

    def B09(self):
        path = self.playback_report("hide")
        assert {2005201, 2005801} <= report_plays(self.kept["mechanism-contract-hide"]["report"])
        self.isolated_playback(path, "hide-model-original-intervals", speeds=(1,))
        self.isolated_playback(path, "hide-model-interrupt-cleanup", speeds=(2,), interrupt=True)

    def B10(self):
        path = self.playback_report("lightning")
        assert {2005301, 2006101} <= report_plays(self.kept["mechanism-contract-lightning"]["report"])
        self.isolated_playback(path, "lightning-original-directed-target-chain", speeds=(1, 2))

    def B11(self):
        source = ledger.source("skillplay")
        original_path = self.playback_report("projectiles")
        self.isolated_playback(original_path, "original-projectiles-mixed", speeds=(1,))
        audio_path = self.playback_report()
        plays = report_plays(self.kept["mechanism-contract-animations"]["report"]) \
            | report_plays(self.kept["mechanism-contract-projectiles"]["report"])
        expected = {row["ID"]: row for row in source if row["ID"] in plays}
        self.note("actual-playback-source-sound-and-projectile-contract", expected)
        self.isolated_playback(audio_path, "original-projectiles-sound", speeds=(1,))
        self.note("actual-current-playback-console", self.r.cli("console", "--type", "error", "--count", "100"))

    def B12(self):
        path = self.playback_report("delegate")
        report = self.kept["mechanism-contract-delegate"]["report"]
        delegated = []
        for lane in report["formation"]:
            actor = next((member for member in lane["members"] if member["ownedHeroId"] == 157), None)
            if actor:
                delegated.extend(action for encounter in lane["encounters"] for turn in encounter["rounds"]
                    for action in turn["actions"] if action["casterId"] == actor["instanceId"]
                    and action.get("skillId") in (1570104, 1570105, 1570106))
        assert delegated and all(action["playId"] in (2005702, 2005703, 2005704, 2005705) for action in delegated)
        self.note("157-original-delegate-frozen-selection", {"actions": delegated, "reportSha256": sha(path),
            "actualNativeTraceMustMatchFrozenCasterSkillPlaySelector": True, "naturalOwnershipClaimed": False})
        frozen = path.read_bytes()
        self.isolated_playback(path, "157-frozen-delegate-native-replay", speeds=(1, 2))
        assert path.read_bytes() == frozen
        self.isolated_playback(path, "same-frozen-report-interruption-and-reopen", speeds=(1, 2), interrupt=True)
        assert path.read_bytes() == frozen
        before = self.state()
        self.r.return_login("cleanup after mechanism cases")
        self.note("released-native-runtime", json.loads(self.r.call("MiniwowRuntimeProbe", "Snapshot")))
        self.r.full_restart()
        self.r.load_observer()
        after = self.state()
        for key in ("growth", "heroExperienceReceipts", "fightReceipts", "lastFight"):
            assert before[key] == after[key]

    def Q01(self):
        import source_audit
        self.note("formal-source-projection", source_audit.formal())
        index = self.r.arguments.delivery_index
        if index and index.is_file():
            self.note("actual-author-export-binding-records", json.loads(index.read_bytes()))
        else:
            raise_evidence("Actual formal dry-run/apply/export/binding log index is required; current bytes were independently checked.")

    def Q02(self):
        value = self.note("current-live-console", self.r.cli("console", "--type", "error", "--count", "100"))
        assert value["totalCount"] == 0
        index = self.r.arguments.delivery_index
        if not index or not index.is_file():
            raise_evidence("Current Unity compilation output must be linked in the frozen delivery index.")
        data = json.loads(index.read_bytes())
        assert data.get("compile"), "No current Unity compilation evidence"
        self.note("current-compile-evidence", data["compile"])

    def Q03(self):
        import source_audit
        record = source_audit.verify_sources(self.r.output / "independent-current-code-and-architecture")
        self.note("current-verifiers", record)
        for mode in ("code", "architecture"):
            assert record[mode]["exit"] == 0
            assert not any(row["severity"] == "error" for row in record[mode]["result"]["issues"])
        self.files.append("independent-current-code-and-architecture/verification.json")

    def Q04(self):
        required = ["tools/hero-system/completion/MECHANISM-TYPES.md", "tools/hero-system/completion/RECRUIT.md",
                    "tools/hero-system/completion/EXPERIENCE.md", "tools/hero-system/completion/HISTORICAL-RULE-EVIDENCE.md"]
        self.note("manual-current-source-review-input", {"sources": [{"path": path, "sha256": sha(ROOT / path)} for path in required],
            "manualReviewRequired": ["unique Commit and actual trigger/condition/finish consumers", "UIReq/VM and callback cleanup", "original workflow and actual source choreography", "all verifier review findings"],
            "signed": False})
        review = self.r.arguments.conventions_review
        if review and review.is_file():
            data = json.loads(review.read_bytes())
            self.note("independent-current-manual-conventions-review", data)
            assert data["passed"] and data["candidateSha256"] == sha(self.r.arguments.manifest)
        else:
            raise_evidence("Independent frozen-source manual review signoff follows runtime collection; static tools do not sign conventions.")

    def Q05(self):
        self.require_kept("naturalHunts", "natural-final")
        if len(self.kept["naturalHunts"]) < 14:
            raise EvidenceIncomplete("Q05 blocked: cumulative14 real129 sources and completed natural final chain absent")
        path = self.kept["natural-final"]
        self.install(path, natural=True)
        with self.video("natural-chain-final-attributes-href-and-restart"):
            self.note("natural-grown-hero-identity", {"grownHero": 129,
                "growth": self.state("natural-final-grown129")["growth"]["129"],
                "descriptionLinkExampleHero": 125,
                "scope": "Growth, attributes, deployment and real battle belong to129;125 only supplies the separate Buff9 explanation link."})
            self.r.open()
            self.r.choose(125)
            self.r.click("Skill0Click")
            self.link("Buff_9")
            self.dismiss_link()
            assert self.r.pointer("BubbleDismissClick", outside=True)
            self.r.click("BackClick")
            self.r.click("CloseClick")
        self.normal_restart_check("natural-final")
        self.note("one-complete-lawful-player-chain", {"checkpoint": str(path), "sha256": sha(path),
            "fourteenRealSources": self.kept["naturalHunts"], "seedChosen": False, "fixtureExperience": 0,
            "path": ["lawful six heroes", "real dynamic call", "actual hunting wins and level", "attributes and source href", "real deployment/gather/battle/result/town", "full Stop/Play"]})

    def Q06(self):
        manifests = []
        for path in self.r.output.glob("*-manifest.json"):
            data = json.loads(path.read_bytes())
            assert data["captureKind"] == "window-video" and data["validation"]["decodeExit"] == 0
            video = path.with_name(path.name.removesuffix("-manifest.json") + "-window-video") / "capture.mp4"
            assert video.is_file()
            manifests.append({"path": str(path), "sha256": sha(path), "source": data.get("capture")})
            manifests[-1].update(video=str(video), videoSha256=sha(video),
                case=path.name[:3] if path.name[:1] in "RTELBQ" else "E01",
                geometryAndLogicalResolution=data.get("selection", data))
        self.note("independent-media-worklist", {"originalManifests": manifests, "count": len(manifests),
            "compareOriginal": ["UIHeroCallMain/Refresh/Level/Calling/Result", "UIHeroReward", "UISkillDetailCom/UIUtils.OnClickTxtDescLink", "BattleCharacterEntity.Attack/FireBullets/ChainLightningBullet.Fire"],
            "functionAndConventionsHaveSeparateSignatures": True, "old069FilesEdited": False})
        resources = json.loads((ROOT / "tools/hero-system/completion/representative-resources.json").read_bytes())
        self.note("native-audio-side-evidence", {"imports": resources.get("audioImports", []),
            "actualAudioSources": self.call("NativeObjects"),
            "traceFields": ["clipPath", "timeSamples", "time", "isPlaying", "volume", "playing/playId/actionTime"],
            "silentVideoDoesNotSignAudibility": True})
        media = self.r.arguments.media_review
        if media and media.is_file():
            data = json.loads(media.read_bytes())
            self.r.media_summary = data
            self.note("independent-window-original-media-review", data)
            assert data["candidateSha256"] == sha(self.r.arguments.manifest)
            if not data.get('passed'):
                raise_evidence('Independent original media remains ' + data.get('status', 'pending') + '; no automatic pass')
        else:
            raise_evidence("Original window MP4 dynamic review remains an explicit independent media worklist; manifests alone do not sign UI.")

    def Q07(self):
        self.note("post-restore-check-scheduled", {"performedBy": "run_batch after protected run finally", "checks":
            ["fresh typed and complete native namespace mirrors exact", "Stopped/unpaused", "no active backup", "final Console preserved", "same candidate hash"], "passedBeforeRestore": False})

    def recruit_persistence(self, before, after):
        old, new = before["recruit"], after["recruit"]
        if old == new:
            self.note("recruit-exact-full-restart", {"exact": True})
            return
        added = ledger.additions(old["refreshReceipts"], new["refreshReceipts"])
        assert len(added) == 1
        receipt = next(iter(added.values()))
        assert receipt["kind"] in (4, "Automatic") and not receipt["costCount"]
        assert new["callPoolSequence"] == old["callPoolSequence"] + 1
        assert receipt["time"] >= old["callExpiresAt"] and new["callExpiresAt"] == receipt["time"] + 1800000
        for key in ("callResults", "callReceipts", "heroes", "regularCount", "callLevel", "callExp", "pendingCall", "pendingCallReceipt"):
            assert old[key] == new[key], key
        self.note("restart-lawful-real-expiry-transition", {"receipt": receipt, "source": "Actual scheduler crossed the original deadline during the full restart", "notSilentlyWaived": True})


def report_plays(report):
    return {action["playId"] for lane in report["formation"] for encounter in lane["encounters"]
            for turn in encounter["rounds"] for action in turn["actions"]}


def frozen_equal(before, after):
    import struct
    changes = []
    def compare(a, b, path=""):
        if isinstance(a, dict) and isinstance(b, dict):
            for key in set(a) | set(b): compare(a.get(key), b.get(key), path + "." + key)
        elif isinstance(a, list) and isinstance(b, list):
            if len(a) != len(b): changes.append({"path": path, "before": a, "after": b, "allowedFloat32": False})
            else:
                for index, (x, y) in enumerate(zip(a, b)): compare(x, y, path + "[" + str(index) + "]")
        elif a != b:
            allowed = path.rsplit(".", 1)[-1] in ("displayHeight", "DisplayHeight") and isinstance(a, (int, float)) \
                and isinstance(b, (int, float)) and struct.pack("f", a) == struct.pack("f", b)
            changes.append({"path": path, "before": a, "after": b, "allowedFloat32": allowed})
    compare(before, after)
    return {"rawExact": before == after, "semanticExact": all(row["allowedFloat32"] for row in changes), "differences": changes,
            "scope": "Only known Single height serialization can compare float32 bits; no gameplay field/order/default tolerated"}


def raise_evidence(message):
    raise EvidenceIncomplete(message)


def audit_report(report):
    count = 0
    for lane in report["formation"]:
        hp = {member["instanceId"]: member["health"] for member in lane["members"]}
        maximum = {member["instanceId"]: member["maxHealth"] for member in lane["members"]}
        for encounter in lane["encounters"]:
            for enemy in encounter["enemies"]:
                hp[enemy["instanceId"]] = enemy["health"]
                maximum[enemy["instanceId"]] = enemy["maxHealth"]
            for turn in encounter["rounds"]:
                for action in turn["actions"]:
                    assert action["casterId"] in hp
                    if action.get("projectile"):
                        assert action.get("selectorIds")
                    for effect in action["effects"]:
                        for target in effect["targets"]:
                            key = target["instanceId"]
                            assert hp[key] + target["delta"] == target["health"], (key, hp[key], target)
                            assert 0 <= target["health"] <= maximum[key]
                            hp[key] = target["health"]
                            count += 1
    return {"orderedTargets": count, "hpIdentityAndFrozenSelectorAssertions": True}


def invoke(identity, review):
    routes = getattr(review, "completion_routes", None)
    if routes is None:
        routes = Cases(review)
        review.completion_routes = routes
        retained = review.arguments.resume_checkpoints or review.arguments.reuse_checkpoints
        if retained:
            previous = json.loads(retained.read_bytes())
            for key, value in previous["kept"].items():
                routes.kept[key] = Path(value) if isinstance(value, str) and Path(value).is_file() else value
            routes.note("exact-retained-inputs", {"path": str(retained),
                "sha256": sha(retained), "sourceCandidate": previous["candidateSha256"],
                "noNaturalRerollOrExperienceFixture": True})
    start = len(routes.files)
    getattr(routes, identity)()
    return routes.result(start)


CASES = {identity: partial(invoke, identity) for prefix, count in (("R", 12), ("T", 8), ("E", 10), ("L", 6), ("B", 12), ("Q", 7))
         for identity in (prefix + str(index).zfill(2) for index in range(1, count + 1))}


def validate():
    assert len(CASES) == 55 and all(callable(getattr(Cases, identity)) for identity in CASES)


def save_checkpoints(review):
    routes = getattr(review, "completion_routes", None)
    if routes is not None:
        kept = {key: str(value) if isinstance(value, Path) else value for key, value in routes.kept.items()}
        review.save("suite-checkpoints", {"candidateSha256": sha(review.arguments.manifest), "kept": kept,
            "sourceNaturalInput": str(LEGAL), "sourceNaturalSha256": LEGAL_SHA, "seedSelection": False})


def after_case(review, identity, result):
    # Idempotent cleanup is limited to independent test objects/callbacks, never a gameplay repair.
    review.call("CompletionPlaybackDriver", "End")
    review.call("CompletionReviewObserver", "EndTrace")
    if result["status"] != "failed":
        return
    review.save(identity + "-original-live-error-console", review.cli("console", "--type", "error", "--count", "100"))
    if review.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true":
        review.save(identity + "-failure-at-Login", {"isLoginReady": True})
    else:
        review.save(identity + "-failure-before-normal-session-recovery", review.observe())
    recover_after_case(review, identity)


def recover_after_case(review, identity):
    """One bounded reload of a verified LEGAL TEMPORARY input, never the failed staged data."""
    attempted = getattr(review, 'safe_recovery_attempted', None)
    if attempted == identity:
        if getattr(review, 'safe_recovery_completed', False):
            return
        raise RuntimeError('Verified temporary-input recovery already failed once; stop safely, do not repeat')
    review.safe_recovery_attempted = identity
    review.safe_recovery_completed = False
    routes = getattr(review, 'completion_routes', None)
    source = Path(routes.kept.get('natural-final', LEGAL)) if routes is not None else LEGAL
    assert source.is_file()
    if source == LEGAL:
        assert sha(source) == LEGAL_SHA
    else:
        retained = json.loads(review.arguments.reuse_checkpoints.read_bytes())
        assert sha(source) == retained['naturalFinalSha256']
    saved = json.loads(json.loads(source.read_bytes())[VILLAGE])
    definitions = json.loads((ROOT/'client/Assets/Data/Jsons/Excels/ExploreDispatchHeroConfig.bytes').read_bytes())['data']
    resources = json.loads((ROOT/'client/Assets/Data/Jsons/Excels/HeroResourceConfig.bytes').read_bytes())['data']
    for key, dispatch in (saved['explore'].get('dispatches') or {}).items():
        hero = str(dispatch['heroId'])
        assert key == hero and hero in definitions and resources[hero]['WorldReady'] and resources[hero]['BattleReady']
    review.save(identity+'-safe-temporary-recovery-source', {'path': str(source), 'sha256': sha(source),
        'userArchive': False, 'originalUserBackupUntouched': True, 'failedStagedInputReentered': False,
        'boundedRecoveryAttempt': 1, 'sourceDispatchDefinitionsVerified': True})
    if review.call('MiniwowPrebattleProbe', 'IsLoginReady').lower() != 'true':
        review.return_login('before bounded legal temporary-input recovery')
    review.call('MiniwowPrebattleProbe', 'RestoreUser', str(source))
    # Mature full restart clears the HomeEntity cache; merely changing PlayerPrefs then
    # ClickStart would reopen the old invalid in-memory village.
    review.full_restart()
    review.load_observer()
    review.safe_recovery_completed = True
    review.save(identity+'-safe-temporary-recovery-completed', {'homeReady': True, 'attempts': 1,
        'source': str(source), 'sourceSha256': sha(source), 'noNaturalRerollClaim': True})


# Only the reviewed remaining consumers are overridden in this external collection.
from closing_cases import ClosingCases
for _identity in ("B03", "B09", "B10", "B11", "B12"):
    setattr(Cases, _identity, getattr(ClosingCases, _identity))
