"""Thin protected lifecycle cases; R must review this file before executing it.

Uses existing execute/finally/protection/recording and observer APIs only. No HP,
phase, inventory, seed, route endpoint or positive arrival is manufactured.
Restart coverage is deliberately not prepared here. Optional stale replay is an
explicit negative injection of an actually captured old payload, never a natural
asynchronous producer. No case outcome is a whole-system signoff.
"""
import argparse
import json
import math
from pathlib import Path
import time

import run_explore as existing
from run_recovery import RecoveryReview


PHASES = {"Departing": 1, "Moving": 2, "Executing": 3, "LeavingMap": 4, "Returning": 5}
OWN_PAGES = ("UIExploreBigMap", "UIExploreCloud", "UIExploreLevel", "UIExploreLevelTips",
             "UIExploreHorn", "UIExploreHornReward", "UIExploreRewardPreview")


class LifecycleReview(RecoveryReview):
    def lifecycle(self, label=None):
        value = json.loads(self.call("ExploreReviewObserver", "Lifecycle"))
        if label:
            self.save(self.stamp(label), value)
        return value

    def dispatch(self, snapshot):
        return snapshot["saved"]["explore"].get("dispatches", {}).get(str(self.arguments.hero))

    def resources(self, label):
        result = {
            "map": json.loads(self.call("ExploreReviewObserver", "MapResources")),
            "detail": json.loads(self.call("ExploreReviewObserver", "DetailGeometry")),
            "backdrops": json.loads(self.call("GrowthReviewObserver", "Backdrops")),
            "pages": {name: self.page(name) for name in ("UIBattleEntry",) + OWN_PAGES},
        }
        self.save(self.stamp(label), result)
        return result

    def phase_ready(self, world_only=False):
        snapshot = self.observe()
        dispatch = self.dispatch(snapshot)
        life = self.lifecycle()
        wanted = self.arguments.phase
        if not dispatch or dispatch["phase"] != PHASES[wanted]:
            return None
        route = next((row for row in life["worldRoutes"]
                      if row["dispatchId"] == dispatch["dispatchId"] and row["phase"] == wanted), None)
        if world_only and route is None:
            return None
        world_evidence = None
        if route is not None and world_only:
            actor = next((row for row in snapshot["actors"] if row["actorId"] == route["actorId"]), None)
            if not actor or actor["phase"] != "Moving" or actor["moveSpeed"] <= 0:
                return None
            points = [route["actualPosition"]] + route["actualCorners"][max(0, route["waypoint"]):]
            distance = sum(math.dist(a, b) for a, b in zip(points, points[1:]))
            world_evidence = {"remainingRouteLength": distance, "actualMoveSpeed": actor["moveSpeed"],
                "routeSpeedMultiplier": actor["routeSpeedMultiplier"],
                "remainingSecondsAtObservedSpeed": distance / actor["moveSpeed"],
                "observationWindowOnly": True, "routeOrSeedChanged": False}
            if world_evidence["remainingSecondsAtObservedSpeed"] < self.arguments.min_world_route_seconds:
                return None
        if not life["exploreActive"] or not life["explorationAttached"] or not life["exploreClockIdentity"]:
            return None
        return {"snapshot": snapshot, "lifecycle": life, "dispatch": dispatch, "worldRoute": route,
            "worldWindowEvidence": world_evidence}

    def switch(self, system_id, active):
        # One ordinary request, followed only by read-only readiness polling.
        self.call("ExploreReviewObserver", "RequestLifecycle", system_id, active)

        def ready():
            life = self.lifecycle()
            key = "exploreActive" if system_id == 10009 else "graveyardActive"
            gate = "explorationAttached" if system_id == 10009 else "graveyardAttached"
            return life if life[key] == active and life[gate] == active else None

        result = self.wait(ready, "ordinary lifecycle " + str(system_id) + " active=" + str(active), 30)
        self.save(self.stamp("lifecycle-request-" + str(system_id) + "-" + str(active)), result)
        return result

    def frame_samples(self, label, count=3):
        samples = []
        last = -1
        until = time.monotonic() + 15
        while len(samples) < count and time.monotonic() < until:
            self.check_live_guards()
            life = self.lifecycle()
            if life["frame"] > last:
                samples.append({"lifecycle": life, "snapshot": self.observe()})
                last = life["frame"]
            time.sleep(.1)
        self.save(self.stamp(label), samples)
        assert len(samples) == count and samples[-1]["lifecycle"]["frame"] - samples[0]["lifecycle"]["frame"] >= 2
        return samples

    def other_owner(self):
        before = self.wait(lambda: self.phase_ready(world_only=True),
            "real selected world route before unrelated-owner lifecycle", self.arguments.seconds)
        self.save("other-owner-actual-route-before", before)
        assert before["lifecycle"]["graveyardActive"] and before["lifecycle"]["graveyardAttached"], \
            "The unrelated sanctuary must actually be installed before testing its unload."
        off = self.switch(10013, False)
        on = self.switch(10013, True)
        after = self.observe("other-owner-actual-state-after")
        for life in (off, on):
            assert life["exploreActive"] and life["explorationAttached"]
            assert life["exploreClockIdentity"] == before["lifecycle"]["exploreClockIdentity"]
            assert life["dispatchOwnerIdentity"] == before["lifecycle"]["dispatchOwnerIdentity"]
        original = before["worldRoute"]
        route = next((row for row in on["worldRoutes"] if row["actorId"] == original["actorId"]), None)
        current = self.dispatch(after)
        if route is None or current is None or current["dispatchId"] != before["dispatch"]["dispatchId"] \
                or current["phase"] != before["dispatch"]["phase"]:
            # Actual route completion during these CLI calls is a separate observation.
            # A Moving enum alone cannot prove a physical arrival or unchanged-route pass.
            self.save("other-owner-scope-result", {"status": "unverified-route-completed-or-changed-during-window",
                "before": before, "afterLifecycle": on, "afterSnapshot": after,
                "sameRouteIdentityAccepted": False, "naturalPhysicalArrivalAccepted": False,
                "wholeSystemAccepted": False})
            return
        assert route["dispatchId"] == original["dispatchId"] and route["phase"] == original["phase"]
        assert route["routeIdentity"] == original["routeIdentity"], "Unrelated owner replaced the actual route."
        assert route["actualCorners"] == original["actualCorners"] and route["destination"] == original["destination"]
        assert route["waypoint"] >= original["waypoint"], "Unrelated owner reset actual route progress."
        self.save("other-owner-scope-result", {"status": "passed", "before": before,
            "afterLifecycle": on, "afterSnapshot": after, "actualRouteIdentityPreserved": True,
            "waypointNotReset": True, "naturalPhysicalArrivalAccepted": False, "wholeSystemAccepted": False})

    def stale_replay(self, retained):
        result = json.loads(self.call("ExploreReviewObserver", "ReplayRetiredExploreArrival"))
        self.save("declared-stale-payload-negative-replay", {"capture": retained, "replay": result,
            "fullSameFrameSnapshotIncludesLastFightAndRandomAssemblies": True,
            "naturalAsynchronousProducerClaimed": False})
        assert result["declaredStalePayloadReplay"] and not result["naturalAsynchronousProducerClaimed"]
        assert result["frameBefore"] == result["frameAfter"]
        assert result["before"]["frame"] == result["after"]["frame"]
        assert result["fullSavedExactlyUnchanged"] and result["fullSavedBefore"] == result["fullSavedAfter"], \
            "Old payload changed the complete same-frame aggregate."
        assert result["typedExactlyUnchanged"] and result["typedBefore"] == result["typedAfter"], \
            "Old payload changed the complete same-frame typed archive."

    def reinstalled_phase(self, frozen, last_off, first):
        """Keep world arrival evidence separate from frozen map-event acceptance."""
        restored = self.dispatch(first)
        if restored is None or restored["dispatchId"] != frozen["dispatchId"]:
            return "unverified-physical-boundary-crossed-before-first-observation"
        if frozen["phase"] in (PHASES["Departing"], PHASES["Returning"]):
            if restored["phase"] != frozen["phase"]:
                return "unverified-world-phase-crossed-before-first-observation"
            assert restored == frozen, "A still-running world intention changed on reinstall."
            return "passed-world-intention-preserved-physical-arrival-not-signed"
        receipt = frozen["dispatchId"] + ":" + str(frozen["sequence"])
        if frozen["phase"] == PHASES["LeavingMap"]:
            assert receipt in last_off["saved"]["explore"]["eventReceipts"], \
                "A leaving map event must already have its result receipt."
            assert receipt in first["saved"]["explore"]["eventReceipts"]
            assert restored.get("hunting") == frozen.get("hunting")
            return "passed-already-committed-leaving-result-retained"
        if restored["sequence"] == frozen["sequence"]:
            assert restored.get("hunting") == frozen.get("hunting"), "Reinstall replaced the frozen hunting report."
            if restored["phase"] == frozen["phase"]:
                assert restored["startedTicks"] == frozen["startedTicks"] and restored["endTicks"] == frozen["endTicks"]
            return "passed-frozen-map-event-retained"
        assert frozen["endTicks"] <= first["utcTicks"], "An unexpired frozen event was replaced on reinstall."
        assert receipt in first["saved"]["explore"]["eventReceipts"], "The replaced map event has no completion receipt."
        if frozen.get("hunting") and receipt not in last_off["saved"]["explore"]["eventReceipts"]:
            assert first["saved"]["healthPoints"][str(self.arguments.hero)] == frozen["hunting"]["healthAfter"], \
                "The first observed accepted hunt does not use its frozen actual-health result."
        return "passed-due-map-event-uses-frozen-result"

    def explore_owner(self):
        baseline = self.resources("resources-before-map-open")
        assert not baseline["map"]["pages"] and not baseline["detail"]["views"], "Start from the actual Home."
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")
        world_phase = self.arguments.phase in ("Departing", "Returning")
        before = self.wait(lambda: self.phase_ready(world_only=world_phase),
            "actual selected exploration phase " + self.arguments.phase, self.arguments.seconds)
        self.save("explore-actual-phase-before-unload", before)
        retained = None
        if self.arguments.declared_stale:
            retained = json.loads(self.call("ExploreReviewObserver", "RetainExploreArrival",
                before["worldRoute"]["actorId"]))
            self.save("actual-route-retained-without-positive-arrival", retained)
            assert retained["actualRouteCaptured"] and not retained["positiveArrivalEmitted"]
        off = self.switch(10009, False)
        assert off["exploreClockIdentity"] == 0 and not off["worldRoutes"]
        stopped = self.observe("actual-dispatch-at-confirmed-unloaded-boundary")
        frozen = self.dispatch(stopped)
        assert frozen is not None
        samples = self.frame_samples("three-distinct-frames-after-explore-unload")
        for sample in samples:
            life = sample["lifecycle"]
            assert not life["exploreActive"] and not life["explorationAttached"]
            assert life["exploreClockIdentity"] == 0 and not life["worldRoutes"]
            assert self.dispatch(sample["snapshot"]) == frozen, "Unloaded explorer advanced durable intent."
        for name in OWN_PAGES:
            assert not any(row["active"] for row in self.page(name)["pages"]), "Explore-owned page remains active."
        # UIBattleEntry belongs to BattleSystem; close it by its normal actual pointer.
        self.close_page("UIBattleEntry")

        def released():
            value = self.resources("map-close-resource-poll")
            return value if not value["map"]["pages"] and not value["detail"]["views"] \
                and not value["pages"]["UIBattleEntry"]["pages"] else None

        cleanup = self.wait(released, "normal map close destroys actual detail camera and Widget", 20)
        assert not any("ExploreDetailCamera" in camera["path"] for camera in cleanup["detail"]["cameras"])
        assert cleanup["backdrops"]["surfaces"] == baseline["backdrops"]["surfaces"]
        last_off = self.observe("original-deadline-and-report-before-reinstall")
        assert self.dispatch(last_off) == frozen
        on = self.switch(10009, True)
        assert on["exploreClockIdentity"] and on["explorationAttached"]
        if retained:
            self.stale_replay(retained)
        first = self.observe("first-observed-reinstalled-dispatch")
        reinstall_scope = self.reinstalled_phase(frozen, last_off, first)
        deadline = time.monotonic() + self.arguments.settle_seconds
        after = first
        while time.monotonic() < deadline:
            self.check_live_guards()
            after = self.observe()
            time.sleep(.2)
        a, b = last_off["saved"]["explore"], after["saved"]["explore"]
        new_receipts = set(b["eventReceipts"]) - set(a["eventReceipts"])
        receipt = None if world_phase else frozen["dispatchId"] + ":" + str(frozen["sequence"])
        count_delta = sum(b["counts"].values()) - sum(a["counts"].values())
        assert count_delta == len(new_receipts), "Accepted event counts differ from unique committed receipts."
        self.save("explore-lifecycle-scope-result", {"status": "unverified" if reinstall_scope.startswith("unverified")
            else "passed", "reinstallScope": reinstall_scope, "phase": self.arguments.phase,
            "heroId": self.arguments.hero, "before": before, "confirmedUnloaded": stopped,
            "lastUnloaded": last_off, "firstReinstalled": first, "afterObservation": after,
            "watchedReceipt": receipt, "watchedReceiptCommitted": receipt in b["eventReceipts"] if receipt else None,
            "newReceipts": sorted(new_receipts), "acceptedEventCountDelta": count_delta,
            "cleanup": cleanup, "retainedOldVmSubscriptionProofProvided": False,
            "restartAccepted": False, "wholeSystemAccepted": False})

    def chain(self):
        self.install_exact_input()
        self.business_guards_started = True
        self.check_live_guards()
        self.observe("lifecycle-input-actually-loaded")
        trace = self.output / "actual-lifecycle-world-and-ledgers.jsonl"
        assert self.call("HospitalReviewObserver", "BeginTrace", str(trace.resolve())).lower() == "true"
        self.begin_recording(self.stamp("actual-lifecycle-" + self.arguments.case + "-" + self.arguments.phase))
        if self.arguments.case == "other-owner":
            self.other_owner()
        else:
            self.explore_owner()
        self.checkpoint("lifecycle-scope-end")
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.console("lifecycle-current-console")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "observer", "input"):
        parser.add_argument("--" + name, required=True, type=Path)
    for name in ("manifest-sha", "input-sha", "input-origin", "unity-lease"):
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--purpose", choices=["independent-acceptance"], default="independent-acceptance")
    parser.add_argument("--case", choices=["other-owner", "explore"], required=True)
    parser.add_argument("--phase", choices=list(PHASES), default="Departing")
    parser.add_argument("--hero", type=int, choices=[125, 143], default=143)
    parser.add_argument("--seconds", type=int, default=300)
    parser.add_argument("--settle-seconds", type=float, default=3)
    parser.add_argument("--min-world-route-seconds", type=float, default=3)
    parser.add_argument("--declared-stale", action="store_true")
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--recording-backend", choices=["window", "jpg"], default="window")
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if (args.case == "other-owner" or args.declared_stale) and args.phase not in ("Departing", "Returning"):
        parser.error("Actual world-route cases require Departing or Returning; a map phase is not an actual route.")
    if args.declared_stale and args.case != "explore":
        parser.error("--declared-stale is the explicit explorer unload/reinstall negative boundary only.")
    if args.seconds <= 0 or args.settle_seconds <= 0 or args.min_world_route_seconds <= 0:
        parser.error("Observation durations must be positive.")
    args.select_area = None
    args.rules = []
    args.food_batches = 0
    args.medicine_batches = 0
    args.require_main_and_secondary = False
    args.require_hospital_loop = False
    if args.declared_stale:
        args.declared_fields.append("captured retired ExploreDispatchArrived replay (negative-notification boundary)")
    existing.ExploreReview = LifecycleReview
    existing.execute(args)


if __name__ == "__main__":
    main()
