"""Independent paid hospital/inn checkpoint restart; whole-system acceptance remains separate.

Imports perform no tool calls. Default is file-only preflight. Only an explicit
--execute enters the existing protected runner. No fixture fields are created.
"""
import argparse
import hashlib
import json
from pathlib import Path
import sys
import time


def read(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def product_root():
    for ancestor in Path(__file__).resolve().parents:
        if (ancestor / "tools/explore-system/acceptance/run_explore.py").is_file() \
                and (ancestor / "client/ProjectSettings/GameCLIProject.json").is_file():
            return ancestor
    raise RuntimeError("Keep this draft inside the explicitly targeted Miniwow product.")


def preflight(args):
    source = args.input.resolve(strict=True)
    assert source.name == "preferences.json" and "actual-paid-checkpoints" in source.parts
    assert sha(source) == args.input_sha, "Original whole checkpoint SHA mismatch."
    origin_path = source.with_name("origin.json")
    origin = read(origin_path)
    assert origin["inputSha256"] == args.input_sha
    owner = "hospital" if args.case == "paid-hospital" else "inn"
    assert origin["actualServiceOwner"] == owner
    typed = read(source)
    assert set(typed) == {"home.homeentity.village", "home.homeentity.opening",
        "task.taskcollectionentity.chapterid"}, "The original three typed keys are required."
    saved = json.loads(typed["home.homeentity.village"])
    visit = origin["actualServiceRecord"]
    assert saved[owner]["visits"][str(visit["heroId"])] == visit
    assert visit["phase"] == 3 and visit["paidGold"] > 0 and visit["startTicks"] < visit["endTicks"]
    receipt_field = "treatmentReceipts" if owner == "hospital" else "mealReceipts"
    assert visit["visitId"] not in saved[owner][receipt_field]
    assert origin["servicePaymentOrDeadlineManufactured"] is False
    root = product_root()
    dependency_path = root / "client/Library/GameCLI/ExploreSystem/acceptance/preparation/paid-restart-adoption-r01/SOURCE-DEPENDENCIES.json"
    dependencies = read(dependency_path)
    drift = [row["path"] for row in dependencies["runnerSources"]
        if not (root / row["path"]).is_file() or sha(root / row["path"]) != row["sha256"]]
    return {"offlineOnly": not args.execute, "acceptanceClaimed": False, "owner": owner,
        "draftSourceSha256": sha(__file__),
        "source": str(source), "sourceBytes": source.stat().st_size, "sourceSha256": args.input_sha,
        "origin": str(origin_path), "originSha256": sha(origin_path),
        "declaredFields": origin["syntheticGameplayFields"],
        "sourceNature": "actual paid full checkpoint with inherited prerequisite declaration",
        "receiptField": receipt_field, "visit": visit, "saved": saved,
        "dependencyPath": str(dependency_path), "dependencySha256": sha(dependency_path),
        "runnerSourceDrift": drift, "unityCalledByPreflight": False}


def wallet(saved, hero):
    return saved["heroGold"] if hero == saved["heroId"] else saved["heroGoldById"][str(hero)]


def power(saved, hero):
    if hero == saved["heroId"]:
        return saved["energyPercent"], 100
    dispatch = saved["explore"]["dispatches"][str(hero)]
    return dispatch["stamina"], dispatch["staminaCapacity"]


def recorded_payments(saved):
    return {(owner, visit["visitId"]): visit for owner in ("hospital", "inn")
        for visit in saved[owner]["visits"].values() if visit.get("paidGold", 0) > 0}


def payment_ledger(before, rows, owner, target):
    """Account for actual new visits/crafts/collections, excluding the already-paid source visit."""
    seen = set(recorded_payments(before))
    payments = []
    for row in rows:
        for key, visit in recorded_payments(row["saved"]).items():
            if key not in seen:
                payments.append({"owner": key[0], "visit": visit, "frame": row["frame"]})
                seen.add(key)
    after = rows[-1]["saved"]
    new_owner = [row["visit"] for row in payments if row["owner"] == owner]
    product = str(target["productId"])
    crafted = after[owner]["crafts"].get(product, 0) - before[owner]["crafts"].get(product, 0)
    consumed = sum(visit["productId"] == target["productId"] for visit in new_owner)
    stock_exact = after["items"].get(product, 0) == before["items"].get(product, 0) + crafted - consumed
    collections = sum(amount for key, amount in after[owner]["collectionReceipts"].items()
        if key not in before[owner]["collectionReceipts"])
    revenue_exact = after[owner + "Revenue"] - before[owner + "Revenue"] + collections \
        == sum(visit["paidGold"] for visit in new_owner)
    target_new_payments = [row for row in payments if row["visit"]["heroId"] == target["heroId"]]
    wallet_exact = wallet(after, target["heroId"]) == wallet(before, target["heroId"]) \
        - sum(row["visit"]["paidGold"] for row in target_new_payments)
    return {"newActualPayments": payments, "stockExact": stock_exact, "revenueExact": revenue_exact,
        "walletExactWithoutUnexplainedIncome": wallet_exact, "craftsDelta": crafted,
        "actualNewProductPayments": consumed, "actualNewCollections": collections,
        "targetWalletBefore": wallet(before, target["heroId"]),
        "targetWalletAfter": wallet(after, target["heroId"]),
        "qualification": "Any unexplained income/consumption makes this draft unverified, never silently passed."}


def make_review(existing, base_type, context):
    class PaidRestartDraft(base_type):
        def __init__(self, args):
            super().__init__(args)
            context["review"] = self

        def unverified(self, reason, **facts):
            self.save("paid-restart-scope-result", {"preparationOnly": False, "status": "unverified",
                "reason": reason, "case": self.arguments.case, "wholeSystemAccepted": False,
                "acceptanceClaimed": False, **facts})
            raise RuntimeError("UNVERIFIED paid-replay scope: " + reason)

        def trace_rows(self, trace):
            return [json.loads(line) for line in trace.read_text(encoding="utf-8-sig").splitlines()
                if line.strip()]

        def chain(self):
            plan = preflight(self.arguments)
            assert not plan["runnerSourceDrift"]
            self.save("paid-restart-input-and-dependencies", plan)
            archive = self.output / "paid-runner-source-at-start"
            archive.mkdir()
            for source in Path(__file__).parent.iterdir():
                if source.suffix in (".py", ".json", ".md"):
                    (archive / source.name).write_bytes(source.read_bytes())
            own = plan["owner"]
            receipt_field = plan["receiptField"]
            original = plan["visit"]
            hero = str(original["heroId"])
            identity = original["visitId"]
            trace = self.output / "paid-first-install-earliest-Home.jsonl"
            self.startup_trace_pending = trace
            self.capture_stopped_restart = True
            installed = False
            try:
                # The inherited installer does the FIRST actual Stop/Play of the original paid checkpoint.
                self.install_exact_input()
                installed = True
            finally:
                self.capture_stopped_restart = False
                if not installed:
                    self.startup_trace_pending = None
            assert self.startup_trace_pending is None, "Earliest-Home trace hook did not execute."
            assert hasattr(self, "stopped_restart_preferences"), "Actual Stopped typed observation is missing."
            self.business_guards_started = True
            self.check_live_guards()
            stopped_typed = self.stopped_restart_preferences
            stopped = json.loads(stopped_typed["home.homeentity.village"])
            self.save("paid-restart-actual-Stopped-whole-village", stopped)
            current = stopped[own]["visits"].get(hero)
            if current is None or current["visitId"] != identity or current["phase"] != 3 \
                    or identity in stopped[own][receipt_field]:
                self.unverified("The original paid phase3 was not pending at actual Stop.", stoppedVisit=current)
            for name in ("visitId", "heroId", "productId", "paidGold", "recoveryPercent", "startTicks", "endTicks"):
                assert current[name] == original[name], ("stopped-frozen-paid-field", name)
            pending_effect = ("recoveredHealth", "recoveredHealthUnit") if own == "hospital" \
                else ("recoveredPower", "powerCapacity")
            for name in pending_effect:
                assert current[name] == original[name], ("stopped-pending-effect", name)
            assert wallet(stopped, original["heroId"]) == wallet(plan["saved"], original["heroId"])
            rows = self.trace_rows(trace)
            home_rows = [row for row in rows if row.get("present") and isinstance(row.get("saved"), dict)]
            if not home_rows:
                self.unverified("No earliest actual Home snapshot was captured.", trace=str(trace))
            birth = home_rows[0]
            self.save("paid-restart-earliest-Home", birth)
            observed_pending = identity not in birth["saved"][own][receipt_field]
            pending_was_future = False
            if observed_pending:
                first = birth["saved"][own]["visits"].get(hero)
                if first is None or first["visitId"] != identity:
                    self.unverified("Earliest Home has a different visit; no original boundary proof.", first=first)
                for name in ("phase", "productId", "paidGold", "recoveryPercent", "startTicks", "endTicks"):
                    assert first[name] == original[name], ("earliest-pending-field", name)
                for name in pending_effect:
                    assert first[name] == original[name], ("earliest-pending-effect", name)
                pending_was_future = birth["utcTicks"] < original["endTicks"]
                # Overdue phase3 may legitimately await the first real service clock tick.
            self.begin_recording(self.stamp("real-paid-restart-observation"))

            def completed():
                observed = self.observe()
                return observed if observed.get("present") \
                    and identity in observed["saved"][own][receipt_field] else None

            terminal = birth if not observed_pending else self.wait(completed,
                "original paid visit completion receipt", self.arguments.seconds)
            self.save("paid-restart-original-receipt-observed", terminal)
            assert terminal["utcTicks"] >= original["endTicks"], "Service completed before the original deadline."
            end = terminal["saved"]
            visit = end[own]["visits"].get(hero)
            if visit is None or visit["visitId"] != identity:
                self.unverified("Original visit was already replaced; receipt alone cannot isolate its effect.",
                    receipt=identity, terminal=terminal)
            assert visit["phase"] in (4, 5)
            for name in ("productId", "paidGold", "recoveryPercent", "startTicks", "endTicks"):
                assert visit[name] == original[name], ("completed-frozen-paid-field", name)
            if own == "hospital":
                maxima = {row["heroId"]: row["maximum"] for row in terminal["explorationReview"]["heroes"]}
                maximum = maxima[original["heroId"]]
                health_before = stopped["healthPoints"][hero]
                expected = min(maximum - health_before, (maximum * original["recoveryPercent"] + 99) // 100)
                assert visit["recoveredHealthUnit"] == 1 and visit["recoveredHealth"] == expected
                effect_exact = end["healthPoints"][hero] == health_before + expected
                effect = {"unit": "actual-health", "maximum": maximum, "before": health_before,
                    "after": end["healthPoints"][hero], "expectedGain": expected}
            else:
                before_power, capacity = power(stopped, original["heroId"])
                gain = original["recoveryPercent"] if original["heroId"] == stopped["heroId"] \
                    else (capacity * original["recoveryPercent"] + 99) // 100
                expected = min(capacity, before_power + gain) - before_power
                assert visit["recoveredPower"] == expected and visit["powerCapacity"] == capacity
                actual_power, _ = power(end, original["heroId"])
                effect_exact = actual_power == before_power + expected
                effect = {"unit": "primary-percent" if capacity == 100 else "native-dispatch-power",
                    "capacity": capacity, "before": before_power, "after": actual_power, "expectedGain": expected}
            self.save("paid-restart-frozen-completion-effect", {"effect": effect, "exact": effect_exact})
            if not effect_exact:
                self.unverified("A later natural effect may overlap the first captured completion; review raw trace.",
                    effect=effect, visit=visit)
            until = time.monotonic() + self.arguments.settle_seconds
            final = terminal
            while time.monotonic() < until:
                self.check_live_guards()
                final = self.observe()
                assert identity in final["saved"][own][receipt_field]
                time.sleep(.2)
            self.end_recording()
            self.call("HospitalReviewObserver", "EndTrace")
            rows = [row for row in self.trace_rows(trace) if row.get("present") and isinstance(row.get("saved"), dict)]
            # Analyze only the trace up to the isolated completion for the payment/effect boundary.
            through_completion = [row for row in rows if row["frame"] < terminal["frame"] or row["frame"] == terminal["frame"] and row["utcTicks"] <= terminal["utcTicks"]]
            assert through_completion and through_completion[0]["frame"] == birth["frame"]
            through_completion.append(terminal)
            economic = payment_ledger(stopped, through_completion, own, original)
            self.save("paid-restart-economic-draft-audit", economic)
            if not all(economic[name] for name in ("stockExact", "revenueExact", "walletExactWithoutUnexplainedIncome")):
                self.unverified("Unexplained payment/production/income delta; inspect, do not waive it.", economic=economic)
            saved = final["saved"]
            new_receipts = set(saved[own][receipt_field]) - set(stopped[own][receipt_field])
            assert identity in new_receipts
            counter_delta = saved["hospital"]["treatments"] - stopped["hospital"]["treatments"] \
                if own == "hospital" else saved["innMeals"] - stopped["innMeals"]
            assert counter_delta == len(new_receipts), "Completion count differs from unique new service receipts."
            self.save("paid-restart-scope-result", {"preparationOnly": False, "status": "contract-checked",
                "case": self.arguments.case, "originalVisit": original, "completionVisit": visit,
                "receipt": identity, "newCompletionReceipts": sorted(new_receipts), "counterDelta": counter_delta,
                "originalPendingObservedAtHome": observed_pending, "futureDeadlineObservedAtHome": pending_was_future,
                "overdueCheckpointRecoveryOnly": not pending_was_future, "effect": effect, "economic": economic,
                "actualStaminaHealthWereNotInjected": True, "acceptanceClaimed": False,
                "fullScreenPresentationAccepted": False, "wholeSystemAccepted": False})
            self.checkpoint("paid-restart-end")
            self.console("paid-restart-console")

    return PaidRestartDraft


def verify_restoration(review, args):
    expected = read(read(args.protection)["completeNamespace"])
    actual = read(review.output / "full-native-after.json")
    status = read(review.output / "final-editor-status.json")
    restored = read(review.output / "restoration-summary.json")
    execution_sources = read(review.output / "execution-sources-after.json")
    exact = actual == expected and restored["exactNamespaceRestored"] and not restored["activeBackup"]
    stopped = not status["isPlaying"] and not status["isPlayingOrWillChangePlaymode"]
    unchanged = sha(__file__) == args.draft_source_sha
    review.save("paid-restart-restoration-audit", {"preparationOnly": False, "exactLatestNamespace": exact,
        "Stopped": stopped, "restoration": restored, "draftSourceUnchanged": unchanged,
        "publicExecutionSourceChanges": execution_sources["changed"],
        "acceptanceClaimed": False})
    assert exact and stopped, "Original latest namespace restoration/Stopped must be verified."
    assert unchanged, "Draft source changed; retain the archived loaded version and do not sign."
    # Shared-file disk changes require review against the loaded source archive, not an automatic abort.


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--case", choices=["paid-hospital", "paid-inn"], required=True)
    parser.add_argument("--input", type=Path, required=True)
    parser.add_argument("--input-sha", required=True)
    parser.add_argument("--input-origin", default="original actual-paid-checkpoint; inherited declarations retained")
    for name in ("manifest", "protection", "observer"):
        parser.add_argument("--" + name, type=Path)
    parser.add_argument("--manifest-sha")
    parser.add_argument("--unity-lease")
    parser.add_argument("--purpose", choices=["independent-acceptance"], default="independent-acceptance")
    parser.add_argument("--seconds", type=float, default=60)
    parser.add_argument("--settle-seconds", type=float, default=3)
    parser.add_argument("--recording-backend", choices=["window", "jpg"], default="window")
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if min(args.seconds, args.settle_seconds) <= 0:
        parser.error("Observation durations must be positive.")
    plan = preflight(args)
    args.draft_source_sha = plan["draftSourceSha256"]
    if not args.execute:
        print(json.dumps({key: value for key, value in plan.items() if key != "saved"}, ensure_ascii=True))
        return
    missing = [name for name in ("manifest", "manifest_sha", "protection", "observer", "unity_lease")
        if getattr(args, name) is None]
    if missing:
        parser.error("Protected execution requires: " + ", ".join(missing))
    assert not plan["runnerSourceDrift"], "Dependencies changed; R must review and freeze its own revised draft."
    # Deferred imports cannot start or stage Unity on module import or --help.
    sys.dont_write_bytecode = True
    sys.path.insert(0, str(product_root() / "tools/explore-system/acceptance"))
    import run_explore as existing
    from run_restart import RestartReview
    args.hero = plan["visit"]["heroId"]
    args.select_area = None
    args.rules = []
    args.food_batches = 0
    args.medicine_batches = 0
    args.require_main_and_secondary = False
    args.require_hospital_loop = False
    context = {}
    review_type = make_review(existing, RestartReview, context)
    existing.ExploreReview = review_type
    original_error = None
    try:
        existing.execute(args)
    except BaseException as error:
        original_error = error
        raise
    finally:
        if "review" in context:
            try:
                verify_restoration(context["review"], args)
            except BaseException as restoration_error:
                context["review"].save("paid-restart-restoration-failure", {
                    "preparationOnly": False, "error": repr(restoration_error), "acceptanceClaimed": False})
                if original_error is None:
                    raise
                original_error.add_note("Restoration proof also failed: " + repr(restoration_error))


if __name__ == "__main__":
    main()
