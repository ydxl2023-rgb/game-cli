"""M-owned development self-check using shared external utilities, never independent R acceptance.

Only the actual five-owner input copy is used; no draws, new ownership, seed, balances,
task completions or outcomes are manufactured. M must hold the shared Unity lease.
"""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import time
import traceback

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("dungeon_natural_review_utility", HERE / "run_natural.py")
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)
DungeonReview = module.DungeonReview
check_manifest = module.check_manifest
namespace = module.namespace


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for key in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + key, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--input-sha", required=True)
    parser.add_argument("--input-origin", required=True)
    parser.add_argument("--tax-only", action="store_true", help="Continue exact retained real battle bytes; no deployment, discovery or battle.")
    parser.add_argument("--tax-timeout", type=float, default=30,
        help="Default30 preserves the original failure bound; enlarge only with retained evidence of ongoing normal travel.")
    parser.add_argument("--execute-development", action="store_true")
    args = parser.parse_args()
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    assert hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
    declaration = {"implementationIndependent": False, "independentAcceptance": False,
        "operator": "M implementation self-check", "scope": "one current five-owner natural dungeon/tax chain",
        "claimsMW061Passed": False, "claimsMW028Passed": False, "claimsMW029Passed": False, "claimsMW031Passed": False,
        "input": str(args.input), "inputSha256": args.input_sha, "protection": str(args.protection)}
    declaration["taxOnlyActualContinuation"] = args.tax_only
    if not args.execute_development:
        print(json.dumps({**declaration, "offlineOnly": True, "unityOperated": False}))
        return
    args.fresh = False
    args.implementation_independent = False
    args.mode = "development-dungeon-keychain"
    args.input_kind = "natural-checkpoint"
    args.stage = 201001
    args.speed = 2
    args.expected_win = "observe"
    args.record_video = False
    args.skip_restart = True
    args.height = 1920
    args.safe_area = False
    review = DungeonReview(args)
    print(review.output, flush=True)
    try:
        review.save("DEVELOPMENT-ONLY", declaration)
        review.save("candidate-before", check_manifest(args.manifest))
        review.save("full-native-before", namespace())
        review.start()
        review.load_observer()
        review.install_exact_input()
        initial = review.state("development-real-input-loaded")
        owned = {initial["save"]["heroId"]} | set(initial["save"]["recruit"]["heroes"])
        assert len(owned) == 5, "Use this latest actual five-owner input copy; do not substitute historical six-owner results."
        if args.tax_only:
            report = initial["save"]["lastFight"]
            assert report["stageId"] == 201001 and report["mode"] in [1, "Random"]
            assert review.task(60330)["status"] == "Claimed" and review.task(60431)["status"] == "Active"
            assert initial["save"]["tax"]["balance"] > 0
            review.save("development-retained-real-battle-for-tax-only", report)
        else:
            review.deploy_owned()
            assert ({review.state()["save"]["heroId"]} | set(review.state()["save"]["recruit"]["heroes"])) == owned
            review.dungeon("development-before-real-discovery")
            report = review.random_battle()
            if review.task(60330)["status"] == "Completed":
                review.claim(60330)
        review.begin_recording(review.stamp("development-real-tax-point-receive-and-event-claim"))
        review.wait(lambda: review.dungeon()["saved"]["tax"]["balance"] > 0,
            "real owned hero reaches original tax point", 180)
        if review.task(60431)["status"] != "Active":
            raise module.NaturalDependencyBlocked("A real terminal produced no completed60330/active60431 tax entry; retain this actual result without forcing progress.")
        diagnostic = module.ROOT / "client/Library/GameCLI/DungeonTaxBatch/tax-navigation-diagnostic-r02/TaxNavigationDiagnostics.dll"
        if diagnostic.exists():
            review.call("System.Reflection.Assembly", "LoadFrom", str(diagnostic.resolve()))
            review.save("development-tax-navigation-before", json.loads(review.call("TaxNavigationDiagnostics", "Observe")))
            review.save("development-resident-navigation-targets", json.loads(review.call("TaxNavigationDiagnostics", "Targets")))
        review.click("TaskClick")
        if diagnostic.exists():
            review.save("development-tax-navigation-after", json.loads(review.call("TaxNavigationDiagnostics", "Observe")))
            time.sleep(2)
            review.save("development-tax-navigation-after-2seconds", json.loads(review.call("TaxNavigationDiagnostics", "Observe")))
        review.native_click("UIHomeTax", "ReportClick")
        review.dungeon("development-actual-tax-report")
        review.capture("development-actual-tax-report")
        review.native_click("UIHomeTaxReport", "CloseClick")
        pointer = review.native_click("UIHomeTax", "ReceiveButton")
        review.save("development-independent-math-only-tax-ledger", module.tax_collection(
            pointer["economicBefore"], pointer["economicAfter"], pointer["collectionAmount"]))
        review.close_pages()
        if review.task(60431)["status"] == "Completed":
            review.claim(60431)
        review.claim_event()
        review.dungeon("development-final-actual-dungeon-and-tax-state")
        review.checkpoint("development-current-copy-real-chain")
        # Let the real reward queue and flying instances finish in this same Play.
        baseline = json.loads(review.call("TaskRewardFlowReviewObserver", "Snapshot"))
        review.reward_idle("development-final-natural-reward-cleanup", set(), baseline["rootPermanentChildren"])
        review.console("development-final-original-play-console")
        review.end_recording()
        review.save("development-result", {**declaration, "selfCheckReachedEnd": True,
            "actualWon": report["won"], "eventId": report["eventId"], "attemptId": report["attemptId"]})
    except BaseException:
        review.save("development-failure", {**declaration, "traceback": traceback.format_exc()})
        try:
            review.save("development-original-play-console-before-teardown", review.cli("console", "--type", "error", "--count", "100"))
            review.state("development-failure-business-state")
        except BaseException:
            review.save("development-failure-observation-error", {"traceback": traceback.format_exc()})
        raise
    finally:
        review.end_recording()
        review.restore_latest()
        review.save("candidate-after", check_manifest(args.manifest))
        review.save("full-native-after", namespace())
        review.save("final-editor-status", review.cli("run", "status"))


if __name__ == "__main__":
    main()
