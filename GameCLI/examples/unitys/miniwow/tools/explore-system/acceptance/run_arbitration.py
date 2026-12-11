"""Thin P5 negative deployment preparation over the existing protected runner.

Default is offline. R must review/freeze this new file before --execute. Input
must be a complete hash-pinned checkpoint: HP/level/capacity prerequisites may
be explicitly declared, but service visits, payments, deadlines, receipts,
wallets, equipment and tax records must come from their actual producers.

The live TryRejectDeploymentOwner boundary is NOT a detached fixture or player
click. Its same-frame original eligibility/visit-identity guard must still
match before the actual ExecuteDeployment call; expired guards do not submit
an intent. An attempted request must return Ineligible with full live/typed
state equal. UI pointers are independently captured, never implied by this API.
prepare-undeployed uses one real selected-card pointer on a healthy lawful
checkpoint, then exports the actual three typed preferences plus lineage. It never
edits saved deployment or HP. R may separately declare only the child's HP0.
gather-dead retains the source's original seven deployed members and exercises
the real fixed-stage row/Gather pointers against a separately declared HP0.
Purchase takeover/tax are not covered. Buying does not universally exclude deployment: real
successful deployment/gathering can cancel pending purchase orders.
"""
import argparse
import copy
import hashlib
import json
from pathlib import Path
import re

import run_explore as existing


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def observer_contract(path, observer, case=None):
    """Check the actual compiled-source archive, without loading an assembly."""
    value = json.loads(path.read_text(encoding="utf-8-sig"))
    assert value["exit"] == 0 and sha(observer) == value["dllSha256"]
    outputs = [item[5:] for item in value["command"] if item.startswith("/out:")]
    assert len(outputs) == 1 and Path(outputs[0]).resolve() == observer.resolve()
    required = {
        "PartyReviewObserver.cs": ("Snapshot", "Deployment", "ClickDeploymentHero"),
        "ExploreReviewObserver.cs": ("Snapshot", "ClickPage", "ClickDeploymentHeroWhole", "TryRejectDeploymentOwner"),
        "GrowthReviewObserver.cs": ("Page", "Click"),
    }
    if case == "gather-dead":
        required["ExploreReviewObserver.cs"] += ("ClickPageWhole",)
        required["PartyReviewObserver.cs"] += ("Gathering",)
        required["StageListReviewObserver.cs"] = ("Cards", "ClickStage", "BeginStageScroll", "StageScrollResult")
        required["DungeonTaxReviewObserver.cs"] = ("FightLifecycle",)
    found = {}
    for row in value["compiledSources"]:
        source = Path(row["path"])
        assert sha(source) == row["sha256"], ("compiled source drift", source)
        if source.name in required:
            text = source.read_text(encoding="utf-8-sig")
            for name in required[source.name]:
                assert re.search(r"public static (?:string|bool)\s+" + name + r"\s*\(", text), (source, name)
            found[source.name] = row
    assert set(found) == set(required), "Required APIs must exist in this exact observer build."
    return {"compile": str(path.resolve()), "compileSha256": sha(path),
            "dllSha256": value["dllSha256"], "checkedCompiledSources": found,
            "unityCalledByPreflight": False}


def gather_input_contract(args):
    """Independently check R's HP-only child; never create or rewrite input."""
    origin_path = args.input.parent / "origin.json"
    origin = json.loads(origin_path.read_text(encoding="utf-8-sig"))
    assert sha(args.input) == args.input_sha == origin["inputSha256"]
    source = Path(origin["source"])
    assert sha(source) == origin["sourceSha256"]
    before = json.loads(source.read_text(encoding="utf-8-sig"))
    after = json.loads(args.input.read_text(encoding="utf-8-sig"))
    key = "home.homeentity.village"
    assert set(before) == set(after)
    assert all(before[k] == after[k] for k in before if k != key)
    original = json.loads(before[key])
    declared = json.loads(after[key])
    expected = copy.deepcopy(original)
    assert args.hero == 143 and expected["healthPoints"]["143"] == 819
    expected["healthPoints"]["143"] = 0  # Offline expected value only; no input/Unity write.
    assert declared == expected, "This case permits only the declared HP143 819-to-0 delta."
    deployment = declared["deployment"]
    owned = set(declared["recruit"]["heroes"]) | {declared["heroId"]}
    assert len(owned) == len(deployment["slots"]) == 7
    assert {row["ownedHeroId"] for row in deployment["slots"]} == owned
    assert declared["explore"]["currentAreaId"] == 1
    assert declared["explore"].get("hunting") is None
    assert (declared["explore"].get("dispatches", {}).get("143") or {}).get("hunting") is None
    return {"source": str(source.resolve()), "sourceSha256": sha(source),
            "input": str(args.input.resolve()), "inputSha256": sha(args.input),
            "origin": str(origin_path.resolve()), "originSha256": sha(origin_path),
            "exactVillageDifference": {"path": "healthPoints.143", "before": 819, "after": 0},
            "originalDeployment": deployment, "otherTypedValuesExactlyEqual": True,
            "naturalDeathClaimed": False, "newInputWrittenByRunner": False}


class PreparationGap(RuntimeError):
    """The supplied source cannot prepare this subcase; not a product defect."""


class ArbitrationReview(existing.ExploreReview):
    def party(self, member, *args):
        return json.loads(self.call("PartyReviewObserver", member, *args))

    def preparation_gap(self, reason):
        self.save(self.stamp("arbitration-preparation-gap"), {"reason": reason,
            "classification": "input-or-observation-preparation-gap", "productDefectClaimed": False,
            "wholeSystemAccepted": False})
        raise PreparationGap(reason)

    def gather_state(self, label):
        state = self.party("Snapshot")
        view = self.party("Deployment")
        self.save(label, {"party": state, "deployment": view})
        saved = state["save"]
        expected = self.arguments.gather_input_contract["originalDeployment"]
        roster = {row["heroId"]: row for row in view["owned"]}
        if saved["deployment"] != expected or view["savedDeployment"] != expected \
                or saved["healthPoints"].get("143") != 0 or saved["explore"]["currentAreaId"] != 1:
            self.preparation_gap("Gather needs the original seven deployed members, current area1 and actual HP143=0; do not repair those fields in the runner.")
        if set(roster) != {row["ownedHeroId"] for row in expected["slots"]} \
                or view["capacity"] < 7 or roster[143]["eligible"] \
                or not all(row["eligible"] for hero, row in roster.items() if hero != 143):
            self.preparation_gap("The original formation must have capacity7 and exactly the dead143 ineligible; another live service/source window needs separate review.")
        if not any(task["id"] == 60101 and task["status"] == "Claimed" for task in state["tasks"]):
            self.preparation_gap("Actual fixed-stage101001 prerequisite task60101 is not Claimed; no task receipt will be installed.")
        if state["runtime"] is not None or state["rooms"]:
            self.preparation_gap("The real village must be outside a battle before the Gather negative.")
        return state

    def gather_dead(self):
        """One real fixed-stage Gather rejection; no report/event injection."""
        self.save("gather-dead-input-contract", self.arguments.gather_input_contract)
        self.gather_state("gather-dead-actual-opening")
        initial_lifecycle = json.loads(self.call("DungeonTaxReviewObserver", "FightLifecycle"))
        if initial_lifecycle["registered"] or initial_lifecycle["instances"] or self.party("Gathering") is not None:
            self.preparation_gap("An existing fight/gather owner prevents an isolated Gather negative.")
        definition = existing.purchase_module.module.configuration("BattleEntry")["101001"]
        assert definition["AreaID"] == 1 and definition["Mode"] == 0 and definition["RequiredTaskID"] == 60101
        self.begin_recording(self.stamp("actual-seven-member-dead143-fixed-gather-rejection"))
        self.pointer_page("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")
        # The actual native name is StageClick; its task-guide key contains
        # BossLayer/101001/Button. The old OldRoadClick is not this row API.
        self.pointer_page("UIBattleEntry", "StageClick")
        self.wait(lambda: json.loads(self.call("StageListReviewObserver", "Cards")),
                  "actual stage-list native row instances are present", 15)
        for attempt in range(5):
            cards = json.loads(self.call("StageListReviewObserver", "Cards"))
            self.save(self.stamp("gather-dead-real-stage-cards"), cards)
            rows = [row for row in cards if row["stageId"] == 101001]
            if len(rows) == 1 and all(rows[0]["button"][k]
                                      for k in ["active", "interactable", "hitOwnsCenter"]):
                break
            if attempt == 4:
                self.preparation_gap("Stage101001 did not become a real visible top-raycast row after four finite earlier-row gestures.")
            assert self.call("StageListReviewObserver", "BeginStageScroll", -1).lower() == "true"
            drag = self.wait(lambda: json.loads(self.call("StageListReviewObserver", "StageScrollResult")),
                             "actual ten-frame earlier-row drag finishes", 15)
            self.save(self.stamp("gather-dead-real-earlier-row-drag"), drag)
        selection = json.loads(self.call("StageListReviewObserver", "ClickStage", 101001))
        self.save("gather-dead-real-stage101001-pointer", selection)
        assert selection["stageId"] == 101001 and selection["accepted"] and selection["hitOwnsCenter"]
        self.wait(lambda: any(button["name"] == "GatherClick" and button["active"]
                  and button["interactable"] and button["ownsTopRaycast"]
                  for page in self.page("UIBattleEntry")["pages"] if page["active"]
                  for button in page["buttons"]), "actual stage Gather owns its top raycast", 15)
        before = self.gather_state("gather-dead-before-real-gather")
        whole = json.loads(self.call("ExploreReviewObserver", "ClickPageWhole", "UIBattleEntry", "GatherClick"))
        self.save("gather-dead-real-gather-whole-pointer", whole)
        inner = whole["pointer"]  # Complete existing ExploreReviewObserver.ClickPage payload.
        pointer = inner["pointer"]
        assert pointer["accepted"] and pointer["typeName"] == "UIBattleEntry" and pointer["buttonName"] == "GatherClick"
        assert whole["frameBefore"] == whole["frameAfter"] == inner["before"]["frame"] == inner["after"]["frame"]
        a, b = whole["fullSavedBefore"], whole["fullSavedAfter"]
        expected = self.arguments.gather_input_contract["originalDeployment"]
        if a["healthPoints"].get("143") != 0 or a["deployment"] != expected:
            self.preparation_gap("The declared death/deployment condition expired before the actual pointer; preserve its real outcome, not a health-rejection claim.")
        assert a == b, "A rejected real Gather must not mutate any full village field."
        assert whole["typedBefore"] == whole["typedAfter"], "A rejected Gather must preserve all captured typed values."
        assert b["healthPoints"]["143"] == 0 and b["deployment"] == expected
        after = self.party("Snapshot")
        gathering = self.party("Gathering")
        lifecycle = json.loads(self.call("DungeonTaxReviewObserver", "FightLifecycle"))
        self.save("gather-dead-actual-runtime-and-task-owners-after", {
            "party": after, "gathering": gathering, "fightLifecycle": lifecycle})
        assert after["runtime"] is None and not after["rooms"] and gathering is None
        assert lifecycle["registered"] == 0 and not lifecycle["instances"]
        cross = {"beforeCallToAtomicBefore": {k: {"before": before["save"].get(k), "after": a.get(k)}
                    for k in set(before["save"]) | set(a) if before["save"].get(k) != a.get(k)},
                 "atomicAfterToAfterCall": {k: {"before": b.get(k), "after": after["save"].get(k)}
                    for k in set(b) | set(after["save"]) if b.get(k) != after["save"].get(k)},
                 "tasksBefore": before["tasks"], "tasksAfter": after["tasks"]}
        self.save("gather-dead-cross-frame-natural-differences", cross)
        gaps = []
        if cross["beforeCallToAtomicBefore"] or cross["atomicAfterToAfterCall"] or before["tasks"] != after["tasks"]:
            gaps.append("Adjacent CLI frames changed naturally; only the exact same-call fullSaved/typed nonmutation is certified, not a cross-frame nonmutation or sole-owner extension.")
        self.page("UIBattleEntry", "gather-dead-rejection-page-feedback")
        self.capture("gather-dead-actual-rejected-page")
        self.pointer_page("UIBattleEntry", "CloseClick")
        self.checkpoint("gather-dead-rejected-end")
        self.end_recording()
        self.console("gather-dead-rejection-console")
        self.save("gather-dead-scoped-result", {"stageId": 101001, "declaredDeadHero": 143,
            "originalSevenDeploymentPreserved": True, "sameFrameFullAggregateAndTypedEqual": True,
            "realGatherPointerDelivered": True, "noFightRuntimeRoomsOrGatheringCreated": True,
            "domainStatusDirectlyIntercepted": False,
            "rulePath": "Actual stage101001 passes its existing prerequisites; Gather validates the retained deployment with eligible=true and returns null before CancelPurchases/FightResolver.",
            "naturalDeathClaimed": False, "requestedNegativeSubcaseComplete": not gaps,
            "preparationGaps": gaps, "wholeSystemAccepted": False})

    def open_target_card(self):
        self.save("actual-home402-pointer", json.loads(self.call("MiniwowHomeProbe", "ClickEntry", 402)))
        self.wait(lambda: value if len((value := self.party("Deployment"))["pages"]) == 1 else None,
                  "actual Home402 deployment page", 30)
        definition = existing.purchase_module.module.configuration("BlacksmithHero")[str(self.arguments.hero)]
        self.pointer_page("UIBattleDeployment", ["TankClick", "CaptainClick", "RangerClick", "MageClick", "HealerClick"][definition["Trade"]])
        def ready():
            view = self.party("Deployment")
            cards = [row for row in view["visibleCards"] if row["heroId"] == self.arguments.hero]
            return (view, cards[0]) if len(cards) == 1 and cards[0]["indexOwnsIdentity"] else None
        return self.wait(ready, "actual profession card owns the requested hero/index", 15)

    def prepare_undeployed(self):
        """Create the missing source through UI, never by editing deployment."""
        hero = self.arguments.hero
        opening = self.observe("prepare-undeployed-actual-opening")
        person = next((row for row in opening["explorationReview"]["heroes"] if row["heroId"] == hero), None)
        if not person or person["actualHealth"] <= 0 or self.party("Snapshot")["runtime"] is not None:
            self.preparation_gap("prepare-undeployed requires a living owned target in the actual village, outside a fight.")
        trace = self.output / "actual-undeployment-world-and-ledgers.jsonl"
        assert self.call("HospitalReviewObserver", "BeginTrace", str(trace.resolve())).lower() == "true"
        self.begin_recording(self.stamp("actual-selected-card-removal-for-lawful-source"))
        view, card = self.open_target_card()
        owned = next(row for row in view["owned"] if row["heroId"] == hero)
        if not owned["eligible"] or not card["Selected"] or view["savedDeployment"] is None:
            self.preparation_gap("Healthy eligible target must already be selected in the real persisted deployment; no deployment fixture will be installed.")
        if not all(card["button"][key] for key in ["active", "interactable", "hitOwnsCenter"]):
            self.preparation_gap("The actual selected card is not ready for one real pointer.")
        purchases = self.purchase_state("prepare-undeployed-existing-purchase-owners")
        if any(row["heroId"] == hero for row in purchases["purchases"]):
            self.preparation_gap("The target has a real pending purchase owner: this source belongs to the separate purchase-takeover case, not pure undeployment preparation.")
        self.observe("prepare-undeployed-before-single-pointer")
        whole = json.loads(self.call("ExploreReviewObserver", "ClickDeploymentHeroWhole", hero))
        self.save("prepare-undeployed-real-selected-card-whole-pointer", whole)
        assert whole["frameBefore"] == whole["frameAfter"]
        assert "typedBefore" in whole and "typedAfter" in whole
        assert whole["pointer"]["heroId"] == hero and whole["pointer"]["pointer"]["accepted"]
        a, b = whole["fullSavedBefore"], whole["fullSavedAfter"]
        expected = copy.deepcopy(a["deployment"])
        removed = next(row for row in expected["slots"] if row["ownedHeroId"] == hero)
        expected["slots"].remove(removed)
        for slot, member in enumerate(sorted((row for row in expected["slots"] if row["lane"] == removed["lane"]),
                                             key=lambda row: row["slot"])):
            member["slot"] = slot  # Independent expected-value calculation only; never restored to Unity.
        after = self.observe("prepare-undeployed-after-single-pointer")
        actual = self.party("Deployment")
        self.save("prepare-undeployed-actual-page-after", actual)
        assert b["deployment"] == after["saved"]["deployment"] == actual["savedDeployment"] == expected
        assert not any(row["ownedHeroId"] == hero for row in actual["projectedDeployment"]["slots"])
        selected = next(row for row in actual["pages"][0]["projectedCards"] if row["heroId"] == hero)
        assert selected["Selected"] is False
        delta = {key: {"before": a.get(key), "after": b.get(key)}
                 for key in set(a) | set(b) if a.get(key) != b.get(key)}
        self.save("prepare-undeployed-complete-observed-aggregate-delta", delta)
        # The new external observer wraps the existing real pointer in one
        # method/frame. No passive field needs a cross-frame equality waiver.
        if set(delta) != {"deployment"}:
            self.preparation_gap("Same-frame changes include more than deployment: preserve the complete pointer/trace and review source ownership; no pure undeployment checkpoint certified and no product defect inferred.")
        self.save("prepare-undeployed-applied-path-evidence", {
            "heroId": hero, "actualPointerDelivered": True, "durableRemovalMatchesOriginalEntityRule": True,
            "otherMembersPreservedWithOriginalSameLaneCompaction": True,
            "walletInventoryHealthEquipmentAndOtherSavedFieldsEqual": True,
            "sameFrame": whole["frameBefore"],
            "statusDirectlyIntercepted": False,
            "appliedEvidence": "Original OnDeploymentToggle calls ExecuteDeployment; only Applied commits this observed exact removal. The existing pointer API does not return its enum.",
            "crossFrameObservation": False, "rawTrace": str(trace.resolve()), "wholeSystemAccepted": False})
        self.capture("prepare-undeployed-actual-member-removed")
        self.pointer_page("UIBattleDeployment", "CloseClick")
        self.checkpoint("prepare-undeployed-real-ui-source")
        # Store exactly the returned three typed values, not a rewritten village
        # or a synthetic deployment/health boundary input.
        raw = self.call("MiniwowChapterProbe", "CapturePreferences")
        preferences = json.loads(raw)
        village = json.loads(preferences["home.homeentity.village"])
        assert village["deployment"] == expected
        folder = self.output / "prepared-undeployed"
        folder.mkdir()
        source = folder / "preferences.json"
        source.write_bytes(raw.encode("utf-8"))
        origin = {"kind": "byte-preserved-complete-preferences-after-real-selected-card-removal",
            "inputSha256": sha(source), "sourceInput": str(self.arguments.input.resolve()),
            "sourceInputSha256": self.arguments.input_sha, "sourceRun": str(self.output.resolve()),
            "sourceInputOrigin": self.arguments.input_origin, "ancestorLineage": self.arguments.input_lineage,
            "syntheticGameplayFields": self.arguments.declared_fields,
            "newSyntheticGameplayFields": [], "directGameplayFieldWritesByRunner": False,
            "actualProducer": "Home402 -> profession tab -> identity/index-bound selected card -> OnDeploymentToggle -> ExecuteDeployment Applied",
            "removedHeroId": hero, "rawTrace": str(trace.resolve()),
            "nextPreparation": "R may separately declare this exact child's actual healthPoints[heroId]=0; retain all other field values/namespace entries and this lineage.",
            "purchaseTakeoverAndGatherAndTaxCovered": False, "wholeSystemAccepted": False}
        (folder / "origin.json").write_text(json.dumps(origin, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        self.save("prepare-undeployed-source-result", {"preferences": str(source.resolve()),
            "sha256": sha(source), "origin": str((folder / "origin.json").resolve()),
            "healthySourcePrepared": True, "deathRejectionRun": False,
            "preparationGaps": ["Actual invalid-party gather rejection still needs the original already-deployed HP0 checkpoint.",
                "Purchase takeover needs a real uncommitted order and exact cancellation trace; no input/order/arrival is manufactured here.",
                "Tax arbitration still needs an actual lawful tax source.",
                "Short Hospital/Inn ownership is not exercised by preparation; use actual-owner with the frozen atomic negative observer."],
            "wholeSystemAccepted": False})
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.console("prepare-undeployed-console")

    def target(self, observation):
        hero = self.arguments.hero
        saved = observation["saved"]
        people = [row for row in observation["explorationReview"]["heroes"] if row["heroId"] == hero]
        assert len(people) == 1, "Use an actually owned hero; never fabricate ownership."
        phase = self.arguments.phase
        if phase == "dead":
            return people[0]["actualHealth"] == 0
        visit = (saved.get(phase) or {}).get("visits", {}).get(str(hero))
        accepted = {"graveyard": {0, 1, 2, 3}, "hospital": {2, 3, 4}, "inn": {2, 3, 4}}
        return bool(visit and visit["heroId"] == hero and visit["phase"] in accepted[phase])

    def owner_matches_saved(self, saved):
        """Check the requested condition in an observer's exact call baseline."""
        hero = self.arguments.hero
        phase = self.arguments.phase
        if phase == "dead":
            return saved.get("healthPoints", {}).get(str(hero)) == 0
        visit = (saved.get(phase) or {}).get("visits", {}).get(str(hero))
        accepted = {"graveyard": {0, 1, 2, 3}, "hospital": {2, 3, 4}, "inn": {2, 3, 4}}
        return bool(visit and visit["heroId"] == hero and visit["phase"] in accepted[phase])

    def safe_negative_window(self, observation):
        """Do not submit negative intents against already-expiring ownership."""
        if not self.target(observation):
            return False
        saved = observation["saved"]
        hero = str(self.arguments.hero)
        person = next(row for row in observation["explorationReview"]["heroes"]
                      if row["heroId"] == self.arguments.hero)
        if person["actualHealth"] == 0 and "60005" not in saved["buildings"]:
            return True  # No live sanctuary can restore this dead target between observations.
        # Going/waiting/leaving can change on the next world tick. Only a real
        # running paid/revival deadline provides a bounded observation window.
        owners = [("graveyard", 2), ("hospital", 3), ("inn", 3)]
        if self.arguments.phase != "dead":
            owners = [row for row in owners if row[0] == self.arguments.phase]
        for owner, running in owners:
            visit = (saved.get(owner) or {}).get("visits", {}).get(hero)
            if visit and visit["phase"] == running:
                return visit["endTicks"] - observation["utcTicks"] > self.arguments.minimum_owner_seconds * 10000000
        return False

    def eligible_target(self, label):
        observation = self.observe(label + "-full-aggregate")
        view = self.party("Deployment")
        self.save(label + "-actual-deployment", view)
        target = next(row for row in view["owned"] if row["heroId"] == self.arguments.hero)
        slots = view["projectedDeployment"]["slots"]
        if any(row["ownedHeroId"] == self.arguments.hero for row in slots):
            self.preparation_gap("Target is already deployed: use prepare-undeployed on the healthy lawful source first; this is an input gap, not a product defect.")
        # Service ownership can legitimately expire while the UI opens. The
        # atomic observer rechecks it, so this read is evidence, not a guard.
        return observation, view

    def chain(self):
        # Matching adjacent origin.json declarations have now been inherited by
        # existing.execute. Reject service/economic fixture declarations here.
        forbidden = re.compile(r"visit|paidgold|deadline|endticks|startticks|receipt|tax|herogold|wallet|items|equipment|seed", re.I)
        assert not any(forbidden.search(field) for field in self.arguments.declared_fields), \
            "This case requires genuine service/economic records, not declared paid/tax fixtures."
        self.install_exact_input()
        self.business_guards_started = True
        self.check_live_guards()
        self.save("arbitration-observer-contract", self.arguments.observer_contract)
        self.save("arbitration-input-scope", {"phase": self.arguments.phase, "heroId": self.arguments.hero,
            "source": str(self.arguments.input.resolve()), "sourceSha256": self.arguments.input_sha,
            "origin": self.arguments.input_origin, "inputLineage": self.arguments.input_lineage,
            "syntheticGameplayFields": self.arguments.declared_fields,
            "newGameplayFieldsWrittenByRunner": False, "wholeSystemAccepted": False})
        if self.arguments.case == "prepare-undeployed":
            self.prepare_undeployed()
            return
        if self.arguments.case == "gather-dead":
            self.gather_dead()
            return
        self.wait(lambda: value if self.target(value := self.observe()) else None,
                  "actual declared death or service owner", self.arguments.seconds)
        self.begin_recording(self.stamp("actual-deployment-owner-rejection"))
        self.open_target_card()
        observation, view = self.eligible_target("before-negative-card")
        cards = [row for row in view["visibleCards"] if row["heroId"] == self.arguments.hero]
        assert len(cards) == 1 and cards[0]["indexOwnsIdentity"]
        gaps = ["No genuine invalid already-deployed formation supplied: gather rejection not covered.",
                "No lawful active purchase-owner checkpoint supplied: real gather/deploy takeover and cancellation not covered.",
                "No lawful tax collection checkpoint supplied: tax/ownership arbitration not covered."]
        ui_delivered = False
        entity_rejected = False
        card = cards[0]
        self.save("actual-identity-bound-target-card", card)
        if self.safe_negative_window(observation) and card["button"]["active"] \
                and card["button"]["interactable"] and card["button"]["hitOwnsCenter"]:
            whole = json.loads(self.call("ExploreReviewObserver", "ClickDeploymentHeroWhole", self.arguments.hero))
            self.save("actual-one-target-card-whole-pointer", whole)
            assert whole["frameBefore"] == whole["frameAfter"]
            assert whole["pointer"]["heroId"] == self.arguments.hero and whole["pointer"]["pointer"]["accepted"]
            if self.owner_matches_saved(whole["fullSavedBefore"]):
                assert whole["fullSavedBefore"] == whole["fullSavedAfter"]
                assert whole["typedBefore"] == whole["typedAfter"]
                ui_delivered = True
            else:
                gaps.append("Service expired before the genuine UI pointer; this is an observation gap, not a proven rejection or product defect.")
        else:
            gaps.append("Target card disabled/occluded or owner deadline too close: no real card pointer delivered.")
        observation = self.observe("before-atomic-negative-entity-request")
        visit = (observation["saved"].get(self.arguments.phase) or {}).get("visits", {}).get(str(self.arguments.hero))
        expected_visit = "" if self.arguments.phase == "dead" else visit["visitId"] if visit else ""
        outcome = json.loads(self.call("ExploreReviewObserver", "TryRejectDeploymentOwner",
                                     self.arguments.hero, self.arguments.phase, expected_visit))
        self.save("explicit-live-atomic-negative-entity-result", outcome)
        assert outcome["frameBefore"] == outcome["frameAfter"]
        assert outcome["expectedOwner"] == self.arguments.phase and outcome["expectedVisitId"] == expected_visit
        assert outcome["before"] == outcome["after"], "Every saved field must match in this one actual Entity call."
        assert outcome["typedBefore"] == outcome["typedAfter"]
        if outcome["attempted"]:
            assert outcome["guardMatched"] and self.owner_matches_saved(outcome["before"])
            assert outcome["result"] == "Ineligible", "Do not attribute another failure category to health/service eligibility."
            self.save("negative-entity-ledger-proof", {"result": outcome["result"],
                "entireAggregateEqual": True,
                "scope": "Full aggregate includes personal/player wallets, medicine/food stock, services, dispatches, equipment, tax and receipts.",
                "typedNamespaceEqual": True, "sameFrame": outcome["frameBefore"],
                "observerKind": "atomic original IsEligible/owner/visit guard then live ExecuteDeployment; not detached and not a player click",
                "wholeSystemAccepted": False})
            entity_rejected = True
        else:
            assert outcome["guardMatched"] is False and outcome["result"] is None
            gaps.append("Original eligibility/expected service identity no longer matched in the atomic method: no Entity request submitted.")
        self.capture("actual-negative-deployment-page")
        self.pointer_page("UIBattleDeployment", "CloseClick")
        self.checkpoint("actual-negative-owner-end")
        self.end_recording()
        self.console("actual-negative-owner-console")
        self.save("arbitration-scoped-result", {"phase": self.arguments.phase, "heroId": self.arguments.hero,
            "actualCardPointerDelivered": ui_delivered, "sameCallFullAggregateIneligible": entity_rejected,
            "requestedNegativeSubcaseComplete": ui_delivered and entity_rejected,
            "preparationGaps": gaps, "wholeSystemAccepted": False})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "observer-compile", "input"]:
        parser.add_argument("--" + name, required=True, type=Path)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--case", choices=["prepare-undeployed", "eligibility", "actual-owner", "gather-dead"], required=True)
    parser.add_argument("--phase", choices=["dead", "graveyard", "hospital", "inn"],
                        help="Required for negative cases; omit for prepare-undeployed.")
    parser.add_argument("--hero", type=int, required=True)
    parser.add_argument("--seconds", type=int, default=30, help="Bounded read-only wait for actual ownership.")
    parser.add_argument("--minimum-ui-owner-seconds", dest="minimum_owner_seconds", type=int, default=5,
                        help="Conservative UI pointer window only; the atomic Entity guard has no duration requirement.")
    parser.add_argument("--purpose", choices=["independent-acceptance"], default="independent-acceptance")
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--recording-backend", choices=["window", "jpg"], default="window")
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if args.case == "prepare-undeployed":
        assert args.phase is None
        args.phase = "healthy"
    elif args.case == "gather-dead":
        assert args.phase in [None, "dead"] and args.hero == 143
        args.phase = "dead"
        args.gather_input_contract = gather_input_contract(args)
    else:
        assert args.phase is not None and (args.case == "eligibility") == (args.phase == "dead")
    assert args.hero > 0 and 0 < args.seconds <= 180 and args.minimum_owner_seconds >= 5
    args.observer_contract = observer_contract(args.observer_compile, args.observer, args.case)
    args.medicine_batches = args.food_batches = 0
    args.require_main_and_secondary = args.require_hospital_loop = False
    args.select_area = None
    args.rules = []
    existing.ExploreReview = ArbitrationReview
    existing.execute(args)


if __name__ == "__main__":
    main()
