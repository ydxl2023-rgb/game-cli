"""Protected real exploration Stop/Play using the existing restart and earliest-Home trace hook.

Only explore Moving/Executing is prepared. Hospital, inn and graveyard paid
restart cases are not prepared. No state, deadline, health, seed or receipt is injected.
"""
import argparse
import base64
import json
from pathlib import Path
import time

from run_cases import CaseReview
import run_explore as existing


PHASES = {0: "Home", 1: "Departing", 2: "Moving", 3: "Executing", 4: "LeavingMap",
    5: "Returning", 6: "Suspended", 7: "Recalling"}
FROZEN_FIELDS = ("heroId", "dispatchId", "areaId", "seed", "sequence", "eventId", "eventState",
    "pendingStamina", "staminaCapacity", "stamina", "hunting", "startX", "startY", "controlX",
    "controlY", "targetX", "targetY")


def phase(dispatch):
    return PHASES.get(dispatch["phase"], dispatch["phase"])


def dispatch(saved, hero):
    return (saved["explore"].get("dispatches") or {}).get(str(hero))


def receipts(saved):
    return set(saved["explore"].get("eventReceipts") or [])


def pending_match(before, after):
    """An uncommitted accepted event retains its inputs even if its move has naturally completed."""
    assert after is not None and before["dispatchId"] == after["dispatchId"]
    assert before["sequence"] == after["sequence"]
    for name in FROZEN_FIELDS:
        assert before.get(name) == after.get(name), ("pending-frozen-input-changed", name)
    if phase(before) == phase(after):
        assert before["startedTicks"] == after["startedTicks"]
        assert before["endTicks"] == after["endTicks"], "An uncommitted deadline was recreated."
        return "same-accepted-event-and-deadline"
    assert phase(before) == "Moving" and phase(after) == "Executing", "Unexpected pending transition."
    assert after["startedTicks"] == before["endTicks"] and after["endTicks"] > after["startedTicks"]
    return "natural-movement-deadline-became-execution-start"


class RestartReview(CaseReview):
    def cli(self, *values):
        # The inherited full_restart already confirmed Stop before this Play.
        # Observe the stopped three-key value here; do not introduce a second restart worker.
        if values == ("run", "play") and getattr(self, "capture_stopped_restart", False):
            self.capture_stopped_restart = False
            status = super().cli("run", "status")
            assert not status["isPlaying"] and not status["isPlayingOrWillChangePlaymode"]
            # CLI reflection is Play-only. Read the actual persisted native namespace while stopped.
            from audit_preparation import namespace
            native = namespace()
            keys = {"home.homeentity.village", "home.homeentity.opening", "task.taskcollectionentity.chapterid"}
            typed = {}
            for name, row in native.items():
                key = name.rsplit("_h", 1)[0]
                if key in keys:
                    typed[key] = base64.b64decode(row["value"]).rstrip(b"\0").decode("utf-8") \
                        if row["type"] == 3 else row["value"]
            assert set(typed) == keys
            self.save("restart-actual-Stopped-before-Play-native", native)
            self.stopped_restart_preferences = typed
            self.save("restart-actual-Stopped-before-Play-typed", typed)
            self.save("restart-actual-Stopped-before-Play-status", status)
        return super().cli(*values)

    def result(self, status, reason, **values):
        self.save("explore-restart-scope-result", {"status": status, "reason": reason,
            "case": self.arguments.case, "phase": self.arguments.phase, "heroId": self.arguments.hero,
            "hospitalInnGraveyardRestartPrepared": False, "wholeSystemAccepted": False, **values})

    def chain(self):
        self.install_exact_input()
        self.business_guards_started = True
        self.check_live_guards()
        pretrace = self.output / "actual-pre-restart-world-trace.jsonl"
        assert self.call("HospitalReviewObserver", "BeginTrace", str(pretrace.resolve())).lower() == "true"
        self.begin_recording(self.stamp("actual-explore-before-Stop-Play"))
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")

        def accepted_window():
            row = self.observe()
            if not row.get("present"):
                return None
            hero = dispatch(row["saved"], self.arguments.hero)
            if hero is None or phase(hero) != self.arguments.phase:
                return None
            remaining = (hero["endTicks"] - row["utcTicks"]) / 10_000_000
            key = hero["dispatchId"] + ":" + str(hero["sequence"])
            if remaining < self.arguments.min_remaining_seconds or key in receipts(row["saved"]):
                return None
            return row

        selected = self.wait(accepted_window, "real accepted event with its original pending deadline",
            self.arguments.seconds)
        frozen = dispatch(selected["saved"], self.arguments.hero)
        assert frozen["sequence"] > 0
        watched = frozen["dispatchId"] + ":" + str(frozen["sequence"])
        self.save("actual-selected-event-before-normal-close", selected)
        self.pointer_page("UIBattleEntry", "CloseClick")
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        trace = self.output / "actual-restart-earliest-Home-trace.jsonl"
        self.startup_trace_pending = trace
        self.capture_stopped_restart = True
        restarted = False
        try:
            self.full_restart()
            restarted = True
        finally:
            self.capture_stopped_restart = False
            if not restarted:
                self.startup_trace_pending = None
        self.load_observer()
        assert self.startup_trace_pending is None, "The existing BeginTrace-before-ClickStart hook did not run."
        assert hasattr(self, "stopped_restart_preferences"), "Actual stopped preferences were not captured."
        stopped_typed = self.stopped_restart_preferences
        stopped = json.loads(stopped_typed["home.homeentity.village"])
        self.save("restart-actual-stopped-whole-village", stopped)
        rows = [json.loads(line) for line in trace.read_text(encoding="utf-8-sig").splitlines() if line.strip()]
        birth = next((row for row in rows if row.get("present") and isinstance(row.get("saved"), dict)), None)
        if birth is None:
            self.result("unverified", "No earliest real Home snapshot was captured.", trace=str(trace))
            self.call("HospitalReviewObserver", "EndTrace")
            return
        self.save("actual-earliest-Home-after-Stop-Play", birth)
        durable = dispatch(stopped, self.arguments.hero)
        if watched in receipts(stopped):
            self.result("unverified", "Selected event naturally committed before actual Stop completed.",
                watchedReceipt=watched, selected=selected, earliestHome=birth)
            self.call("HospitalReviewObserver", "EndTrace")
            return
        if durable is None or durable["dispatchId"] != frozen["dispatchId"]:
            self.result("unverified", "The original physical Stop boundary no longer owns this event.",
                watchedReceipt=watched, selected=selected, earliestHome=birth)
            self.call("HospitalReviewObserver", "EndTrace")
            return
        stopped_scope = pending_match(frozen, durable)
        birth_saved = birth["saved"]
        assert receipts(stopped).issubset(receipts(birth_saved)), "Persisted event receipts disappeared."
        first = dispatch(birth_saved, self.arguments.hero)
        birth_scope = "due-receipt-present-at-earliest-Home"
        if watched not in receipts(birth_saved):
            if first is None or first["dispatchId"] != durable["dispatchId"]:
                self.result("unverified", "Earliest Home cannot prove the original pending event boundary.",
                    watchedReceipt=watched, earliestHome=birth, naturalNewDispatch=first)
                self.call("HospitalReviewObserver", "EndTrace")
                return
            birth_scope = pending_match(durable, first)
            if first["endTicks"] <= birth["utcTicks"]:
                birth_scope += "; overdue-pending-before-first-real-dispatch-tick"
        self.save("earliest-Home-frozen-event-decision", {"stoppedScope": stopped_scope,
            "earliestHomeScope": birth_scope, "watchedReceipt": watched, "durableOriginalEvent": durable,
            "naturalCrossPhaseIsNotReportRecreation": True})
        self.begin_recording(self.stamp("actual-explore-after-Stop-Play"))

        def settled():
            row = self.observe()
            return row if row.get("present") and watched in receipts(row["saved"]) else None

        terminal = birth if watched in receipts(birth_saved) else self.wait(settled,
            "original frozen event receipt after actual restart", self.arguments.observe_seconds)
        assert terminal["utcTicks"] >= durable["endTicks"], "The observed settlement preceded its frozen boundary."
        self.save("actual-original-event-receipt-after-restart", terminal)
        settle_until = time.monotonic() + self.arguments.settle_seconds
        final = terminal
        while time.monotonic() < settle_until:
            self.check_live_guards()
            final = self.observe()
            assert watched in receipts(final["saved"]), "Accepted event receipt disappeared."
            time.sleep(.2)
        saved = final["saved"]
        added = receipts(saved) - receipts(stopped)
        count_delta = sum(saved["explore"]["counts"].values()) - sum(stopped["explore"]["counts"].values())
        count_correlated = count_delta == len(added)
        target = dispatch(terminal["saved"], self.arguments.hero)
        own_new = receipts(terminal["saved"]) - receipts(stopped)
        own_new = [key for key in own_new if key.startswith(durable["dispatchId"] + ":")]
        effect_isolated = target is not None and target["dispatchId"] == durable["dispatchId"] \
            and target["sequence"] <= durable["sequence"] + 1 and own_new == [watched]
        if effect_isolated:
            assert target["stamina"] == durable["pendingStamina"], "Frozen event power was not applied exactly."
            if durable.get("hunting") is not None:
                actual = terminal["saved"]["healthPoints"][str(self.arguments.hero)]
                assert actual == durable["hunting"]["healthAfter"], "Frozen hunting HP result did not match."
        final_target = dispatch(saved, self.arguments.hero)
        new_dispatch = final_target is not None and final_target["dispatchId"] != durable["dispatchId"]
        self.result("passed" if count_correlated and effect_isolated else "unverified",
            "Frozen persistence/receipt/effect scope only; later natural activity is separately preserved.",
            watchedReceipt=watched, stoppedScope=stopped_scope, earliestHomeScope=birth_scope,
            eventReceiptPresent=True, eventCountDelta=count_delta, newUniqueReceipts=sorted(added),
            countsCorrelateWithUniqueReceipts=count_correlated, frozenEffectIsolated=effect_isolated,
            naturalLaterDispatchObserved=new_dispatch, finalTarget=final_target,
            stoppedFullFrozenReportPreserved=True,
            fullReportPendingObservedAfterReload=watched not in receipts(birth_saved),
            repeatedSettlementReplayTested=False,
            sameFrameStopAndStartupClaimed=False, trace=str(trace))
        self.checkpoint("actual-explore-restart-end")
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.console("actual-explore-restart-console")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "observer", "input"):
        parser.add_argument("--" + name, required=True, type=Path)
    for name in ("manifest-sha", "input-sha", "input-origin", "unity-lease"):
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--purpose", choices=["independent-acceptance"], default="independent-acceptance")
    parser.add_argument("--case", choices=["explore"], required=True,
        help="Only explore is prepared; hospital/inn/graveyard paid restarts are not prepared.")
    parser.add_argument("--phase", choices=["Moving", "Executing"], default="Executing")
    parser.add_argument("--hero", type=int, choices=[125, 143], default=143)
    parser.add_argument("--seconds", type=float, default=300)
    parser.add_argument("--observe-seconds", type=float, default=90)
    parser.add_argument("--settle-seconds", type=float, default=3)
    parser.add_argument("--min-remaining-seconds", type=float, default=2)
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--recording-backend", choices=["window", "jpg"], default="window")
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if min(args.seconds, args.observe_seconds, args.settle_seconds, args.min_remaining_seconds) <= 0:
        parser.error("Observation durations must be positive.")
    args.select_area = None
    args.rules = []
    args.food_batches = 0
    args.medicine_batches = 0
    args.require_main_and_secondary = False
    args.require_hospital_loop = False
    existing.ExploreReview = RestartReview
    existing.execute(args)


if __name__ == "__main__":
    main()
