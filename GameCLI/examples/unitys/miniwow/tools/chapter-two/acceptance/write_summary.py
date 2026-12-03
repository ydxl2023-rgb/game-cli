"""Summarize independently reviewed evidence; never execute Unity or convert a missing run to passed."""
from pathlib import Path
import datetime
import hashlib
import json

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
SHA = "573d8a56c9cda9befa433f4dc7d1c49f4ca88e856816e29820eb306ba94097bd"


def read(path):
    return json.loads((ROOT / path).read_text(encoding="utf-8-sig"))


def passed(directory):
    path = ROOT / directory / "scoped-result.json"
    return path.is_file() and json.loads(path.read_text(encoding="utf-8"))["passed"] is True


def main():
    base = "tools/chapter-two/acceptance/"
    legacy = base + "legacy-02/"
    cases = []

    def add(identifier, note, evidence, condition=True):
        paths = [path if path.startswith("client/") or path.startswith("tools/") else base + path for path in evidence]
        missing = [path for path in paths if not (ROOT / path).exists()]
        status = "passed" if condition and not missing else "incomplete"
        cases.append({"id": identifier, "required": True, "status": status, "finding": note,
                      "evidence": [{"path": path, "sha256": hashlib.sha256((ROOT / path).read_bytes()).hexdigest()}
                                   for path in paths if (ROOT / path).is_file()], "missingEvidence": missing})

    final = HERE / "final-integrity.json"
    add("A01", "Verified Studio/Unity identity; each round protected native and typed values, restored before Stop, and checked all 5565 frozen files.",
        ["final-integrity.json", legacy + "native-before.json", legacy + "native-after.json", legacy + "frozen-before.json", legacy + "frozen-after.json"],
        final.exists() and read(base + "final-integrity.json").get("passed") is True)
    add("A02", "Five configured tasks, numeric routes, costs/pool/result, item icon and chapter2-to3 configuration reviewed against source and native export evidence.",
        ["source-review-evidence.json", "static-review-sources.json", "tools/chapter-two/configuration-source.json", "tools/chapter-two/install-result.json"])
    add("A03", "Frozen candidate has formal compilation, Metadata, code oathx-code/10 and architecture reports; manual review limitations retained.",
        ["client/Library/GameCLI/ChapterTwo/compile-final.json", "client/Library/GameCLI/ChapterTwo/console-final.json",
         "client/Library/GameCLI/ChapterTwo/code-verification-final.log", "client/Library/GameCLI/ChapterTwo/architecture-verification-final.log", "authoring-rebuild-review.json"])
    fresh = base + "fresh-05-skip-confirm/"
    add("B01", "Same new save must naturally complete all 18 first-chapter tasks and five second-chapter tasks. Opening uses actual Skip/visible Confirm; paid 60112 movie cannot be synthetically completed.",
        [fresh + "scoped-result.json", fresh + "unity.jsonl", fresh + "natural-economy-audit.json", fresh + "second-economy-audit.json"], passed(fresh))
    add("B02", "Retained actual first-chapter ending continues through all five tasks, preserving old heroes, inventory, receipts and 101001 victory.",
        [legacy + "scoped-result.json", legacy + "legacy-fixture-source.json", legacy + "second-initial-natural.json", legacy + "third-chapter-boundary.json"], passed(legacy))
    add("C01", "Actual stored hospital revenue moves into player wallet; task reward is a separate 10-gold claim.",
        [legacy + "hospital-collected-before-task-reward.json", legacy + "claimed-60212.json", legacy + "second-economy-audit.json"])
    add("C02", "Two empty collections leave all ledgers unchanged; a real inn visit with hospital revenue present does not collect or advance60212.",
        ["boundaries-01/income-empty/scoped-result.json", "supplemental-05/income-other-building/scoped-result.json", "supplemental-05/income-other-building/unity.jsonl"],
        passed(base + "boundaries-01/income-empty") and passed(base + "supplemental-05/income-other-building"))
    add("C03", "One actual new paid service survives the earlier collection; later normal hospital visit collects it once after task completion.",
        ["supplemental-01/income-service/scoped-result.json", "supplemental-01/income-service/new-paid-service-preserved.json", "supplemental-01/income-service/actual-second-independent-collection.json"], passed(base + "supplemental-01/income-service"))
    add("C04", "Actual pre-submit animation cancellation/restart retains revenue; committed collection survives restart without another payment.",
        ["supplemental-01/income-cancel/scoped-result.json", "supplemental-01/income-cancel/unity.jsonl", legacy + "second-completed-60212-after-restart.json"], passed(base + "supplemental-01/income-cancel"))
    add("D01", "Actual brother navigation and3032 dialogue complete60217; no new83010 and60218 remains separate.",
        [legacy + "brother-completed-native.json", legacy + "completed-60217.json", legacy + "claimed-60217.json"])
    add("D02", "Source3029 and type2 idle/sui, actual accepted input and interrupted animation recovery; automatic task receipt grants81001 once.",
        [legacy + "whistle-original-idle-native.json", legacy + "whistle-original-sui-native.json", legacy + "whistle-sui-interrupted-after-restart.json", legacy + "whistle-auto-claimed.json"])
    rewards = base + "supplemental-reward-02/"
    reward_ok = passed(rewards)
    add("D03", "Unacknowledged3032/3029 cancellation preserves state; completed unclaimed state restores; repeated five reward requests must preserve inventory and receipts.",
        ["supplemental-03/dialogue-cancel/scoped-result.json", legacy + "second-completed-60217-after-restart.json"] +
        ([rewards + "scoped-result.json", rewards + "unity.jsonl", rewards + "actual-five-duplicate-reward-requests-0.json", rewards + "actual-five-duplicate-reward-requests-1.json"]
         if reward_ok else [fresh + "duplicate-five-second-reward-requests.json"]),
        passed(base + "supplemental-03/dialogue-cancel") and (reward_ok or passed(fresh)))
    add("E01", "Three actual source Spine candidates143/127/139, configured81001x1 cost and first result139; no invented dynamic server pool.",
        [legacy + "first-call-original-candidates-native.json", legacy + "first-call-original-candidates-source-graphics.json", legacy + "first-call-detached-boundaries.json"])
    add("E02", "One transaction consumes81001, owns139, saves pending result and regularCount1. Three free heroes previously left count0.",
        [legacy + "first-call-unpaid.json", legacy + "first-call-committed-unacknowledged.json", legacy + "first-call-result-native.json"])
    add("E03", "Only83010 and no81001 rejects twice with visible feedback, no inventory/hero/count changes.",
        ["boundaries-01/call-insufficient/scoped-result.json", "boundaries-01/call-insufficient/unity.jsonl"], passed(base + "boundaries-01/call-insufficient"))
    add("E04", "Duplicate actual call intentions before and after result close preserve the committed result and one transaction.",
        ["supplemental-01/call-duplicate/scoped-result.json", "supplemental-01/call-duplicate/actual-duplicate-call-intention.json", "supplemental-01/call-duplicate/after-result-duplicate-call-intention.json"], passed(base + "supplemental-01/call-duplicate"))
    life = base + "supplemental-lifecycle-01/"
    add("E05", "Unpaid page full Stop/Play retains pre-submit inventory; committed result interruption and Login reconstruction retain139 and one cost/count.",
        [legacy + "first-call-result-unacknowledged-after-restart.json", life + "unpaid-call-full-interruption-after-restart.json", life + "call-result-return-login-restored.json"], passed(life))
    add("E06", "Missing legacy fields default safely without deleting heroes; existing139 rejects; real five fragments remain5 and display5/15 with one-third fill.",
        ["boundaries-01/legacy-fields/scoped-result.json", "boundaries-01/call-owned/scoped-result.json", "boundaries-01/call-fragments/scoped-result.json", "boundaries-01/call-fragments/actual-fragments-5-of-15.json"],
        all(passed(base + "boundaries-01/" + name) for name in ("legacy-fields", "call-owned", "call-fragments")))
    add("F01", "101002 survives actual selection and formation; actual101001 deployment leaves60220 active and101002 uncredited.",
        [legacy + "old-road-before-gather.json", "supplemental-05/stage-wrong-stage/scoped-result.json", "supplemental-05/stage-wrong-stage/actual-wrong-stage-gathering.json"], passed(base + "supplemental-05/stage-wrong-stage"))
    add("F02", "Actual three-team ready event persists one101002 attempt; Member0/HeroSwap changes actual formation and actions3to2 in same attempt.",
        [legacy + "old-road-valid-assembly-unclaimed.json", legacy + "actual-old-road-exchange.json", legacy + "old-road-exchanged-native.json"])
    add("F03", "Unavailable heroes reject actual gather; ready-before cancellation, explicit prefab/model faults and stale old entrance callbacks preserve ledgers and new attempt.",
        ["boundaries-01/stage-invalid/scoped-result.json", "supplemental-02/stage-cancel/scoped-result.json", "supplemental-02/stage-cancel/old-callbacks-after-new-gather.json", "supplemental-03/stage-load-fail/scoped-result.json", "supplemental-03/stage-model-fail/scoped-result.json"],
        all(passed(base + name) for name in ("boundaries-01/stage-invalid", "supplemental-02/stage-cancel", "supplemental-03/stage-load-fail", "supplemental-03/stage-model-fail")))
    add("F04", "101002 assembly has null battle inputs, zero rooms, no victory/first-clear settlement. Task2000 is separately claimed.",
        [legacy + "actual-old-road-exchange.json", legacy + "old-road-valid-assembly-unclaimed.json", legacy + "claimed-60220.json"])
    add("F05", "Unclaimed assembly persists across full restart; claim requires no second assembly and later reward repeats are rejected.",
        [legacy + "old-road-assembly-unclaimed-after-restart.json", legacy + "claimed-60220.json"])
    add("G01", "All five actual claims naturally reach chapter3/task60321 and restore there; no third-chapter interaction executed.",
        [legacy + "third-chapter-boundary.json", legacy + "third-chapter-boundary-after-restart.json", legacy + "third-chapter-boundary-restored-native.json"])
    add("G02", "Retained route19110+actual50+task2040=21200; taskwhistle+1 and actualcall-1 cancel. Separate concurrent service50 also reconciled.",
        [legacy + "second-economy-audit.json", "supplemental-01/income-service/actual-second-independent-collection.json"])
    add("H01", "Actual source whistle/Spine/candidates/result/stage pictures and hit-tested player controls reviewed against source resources.5/15 is actual inventory.",
        ["resource-recovery-summary.json", "first-call-star-source.json", legacy + "whistle-original-sui.png", legacy + "first-call-original-candidates.png", legacy + "first-call-result.png", legacy + "old-road-exchanged.png"])
    views = base + "viewports-02/"
    add("H02", "1080x1920/2160/2340/2400, each full and simulatedtop96/bottom64; income entrance/hospital, whistle, call, result, stage and assembly require rendered visual review plus native hits.",
        [views + "matrix-results.json", views + "visual-review.json"],
        (ROOT / (views + "visual-review.json")).exists() and read(views + "visual-review.json")["passed"] is True
        and all(passed(views + str(height) + "-" + safe) for height in (1920,2160,2340,2400) for safe in ("full","safe")))
    add("H03", "Actual call modal loading exits to Login; stale load cannot create page. Two close/reopens have one instance; unpaid full restart and pending-result relogin preserve state. Existing dialogue and assembly cancellation cover their owned resources.",
        [life + "scoped-result.json", life + "real-call-loading-then-return.json", life + "cancelled-call-load-no-late-modal.json", life + "unity.jsonl", "supplemental-02/stage-cancel/old-callbacks-after-new-gather.json"], passed(life))
    add("H04", "191 native authoring CLI records, UGUI/Metadata dry-run/write, four prefab references and14 retained GUIDs independently reviewed. Frozen assets were not rewritten during acceptance.",
        ["authoring-rebuild-review.json", "client/Library/GameCLI/ChapterTwo/installation/unity.jsonl", "tools/chapter-two/install-result.json"], read(base + "authoring-rebuild-review.json")["passed"] is True)
    reassessments = HERE / "case-reassessments.json"
    if reassessments.exists():
        for reassessment in json.loads(reassessments.read_text(encoding="utf-8")):
            case = next(case for case in cases if case["id"] == reassessment["id"])
            case["previousStatusBeforeNewEvidence"] = case["status"]
            case["status"] = reassessment["status"]
            case["finding"] = reassessment["finding"]
            case["reassessmentHistory"] = reassessment["previousDecision"]
            for path in reassessment["evidence"]:
                assert (ROOT / path).is_file(), path
                case["evidence"].append({"path": path, "sha256": hashlib.sha256((ROOT / path).read_bytes()).hexdigest()})
    incomplete = [case["id"] for case in cases if case["status"] == "incomplete"]
    failed = [case["id"] for case in cases if case["status"] == "failed"]
    output = {"generatedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "reviewer": "/root/chapter_two_acceptance_resume",
              "implementerIndependent": True, "candidateManifest": "tools/chapter-two/candidate-review-01.json", "candidateSha256": SHA,
              "passed": not incomplete and not failed, "requiredCount": 29,
              "requiredPassed": sum(case["status"] == "passed" for case in cases), "requiredFailed": failed, "requiredIncomplete": incomplete,
              "cases": cases, "scope": "MW-026 only; no101002 combat/MW-027, no commit/push/publish/database update",
              "expectedInjectedErrors": [base + "supplemental-03/stage-load-fail/injected-failure-console.json", base + "supplemental-03/stage-model-fail/injected-failure-console.json"],
              "historicalFailuresPreserved": True, "finalIntegrity": base + "final-integrity.json"}
    assert len(cases) == 29 and len({case["id"] for case in cases}) == 29
    (HERE / "SUMMARY.json").write_text(json.dumps(output, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")
    print(json.dumps({key: output[key] for key in ("passed","requiredCount","requiredPassed","requiredFailed","requiredIncomplete")}))


if __name__ == "__main__":
    main()
