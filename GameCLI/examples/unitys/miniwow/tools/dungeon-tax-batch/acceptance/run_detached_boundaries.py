"""Independent detached transaction fixtures, never natural acquisition or runtime/navigation proof."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import traceback

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("dungeon_review_for_detached", HERE / "run_natural.py")
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


def exercise(review, input_path, report_path):
    directory = review.output / "detached"
    result = json.loads(review.call("DungeonTaxBoundaryObserver", "Run", str(input_path.resolve()),
        str(report_path.resolve()), str(directory.resolve())))
    review.save("actual-detached-boundary-results", result)
    assert result["livePreferenceUnchanged"] and result["liveEntityUnchanged"] and result["temporaryKeyAbsent"]
    for case in result["results"]:
        kind = case["kind"]
        if kind == "insufficient":
            assert not case["assembly"] and case["exactUnchanged"]
        elif kind == "cancel":
            assert case["assembly"] and case["repeatedAssembly"] and case["cancelled"]
            assert not case["repeatedCancel"] and not case["lateSettlement"]
            assert case["paidHorn"] == case["remainingHorn"] and case["taxEntries"] == 0
        else:
            assert case["assembly"] and case["repeatedAssembly"] and case["settled"]
            assert not case["repeatedSettlement"] and case["duplicateUnchanged"]
            assert case["eventClaim"] == (kind != "terminal-one-winning-lane") and not case["repeatedEventClaim"]
            assert case["frozenTaxRate"] == (22 if kind == "tax22" else 21)
            assert case["originalMonsterGoldPreserved"]
            if kind == "tax22":
                assert case["receivedDuringDelivery"], "actual interleaved delivery/collection parameter not reached"
            assert all(not row["wrongHero"] and row["delivered"] and not row["repeatedDelivery"] for row in case["deliveries"])
            assert case["received"] and not case["repeatedReceive"] and case["secondReceive"]
            assert case["finalBalance"] == 0 and case["collections"] == 2
            if case["secondEvent"]:
                assert all(value for key, value in case["secondEvent"].items() if key != "lateFirst")
                assert not case["secondEvent"]["lateFirst"]
            paid = json.loads((directory / (kind + "-paid.json")).read_text(encoding="utf-8-sig"))
            terminal = json.loads((directory / (kind + "-terminal.json")).read_text(encoding="utf-8-sig"))
            review.save(kind + "-independent-conserved-terminal", module.audit(terminal["lastFight"], paid, terminal))
    review.console("detached-original-play-console")
    review.save("detached-scoped-result", {"passed": True, "scope": "finite detached aggregate economic cases only",
        "naturalChapterPassed": False, "runtimeFailurePassed": False, "taxNavigationPassed": False})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input", "report"]:
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ["manifest-sha", "input-sha", "report-sha", "input-origin"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    for path, expected in [(args.manifest, args.manifest_sha), (args.input, args.input_sha), (args.report, args.report_sha)]:
        assert hashlib.sha256(path.read_bytes()).hexdigest() == expected
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "unityOperated": False, "scope": "declared detached transactions only"}))
        return
    args.fresh = False
    args.mode = "dungeon-detached-boundaries"
    args.input_kind = "declared-boundary-fixture"
    args.stage = 201001
    args.speed = 2
    args.expected_win = "observe"
    args.record_video = False
    args.skip_restart = True
    review = module.DungeonReview(args)
    try:
        review.save("candidate-before", module.check_manifest(args.manifest))
        review.start()
        review.load_observer()
        review.install_exact_input()
        exercise(review, args.input, args.report)
    except BaseException:
        review.save("failure", {"traceback": traceback.format_exc()})
        review.save("original-play-console-before-teardown", review.cli("console", "--type", "error", "--count", "100"))
        raise
    finally:
        review.end_recording()
        review.restore_latest()
        review.save("candidate-after", module.check_manifest(args.manifest))
        review.save("full-native-after", module.namespace())


if __name__ == "__main__":
    main()
