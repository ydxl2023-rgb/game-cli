"""Focused real pending-result teardown using existing protected session and input tools."""
import argparse
import hashlib
import json
from pathlib import Path
import time
import traceback

from run_boundaries import Boundaries
from run_natural import INPUT_SHA, namespace
from s2_runner import check_manifest

parser = argparse.ArgumentParser(description=__doc__)
for name in ["manifest", "observer", "protection", "input"]:
    parser.add_argument("--" + name, type=Path, required=True)
parser.add_argument("--run", action="store_true")
args = parser.parse_args()
args.mode = "chapter3-pending-result-lifecycle"
assert hashlib.sha256(args.input.read_bytes()).hexdigest() == INPUT_SHA
if not args.run:
    print(json.dumps({"candidate": check_manifest(args.manifest), "preflightOnly": True}))
    raise SystemExit(0)
s = Boundaries(args)
print(s.output, flush=True)
try:
    s.save("candidate-before", check_manifest(args.manifest))
    s.save("full-namespace-before", namespace())
    s.start()
    path = s.fixture(args.input, "declared1100-level1-lifecycle", {"gold": 1100})
    # First Home initialization in this Play reads the supplied preferences;
    # no prior Home entity is reused, and actual state is checked before any action.
    s.call("MiniwowPrebattleProbe", "RestoreUser", str(path.resolve()))
    s.call("MiniwowSessionProbe", "ClickStart")
    s.wait_read(lambda: s.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "first real Home ready", 45)
    s.load_observer()
    first = s.state("declared-lifecycle-input-actually-loaded")
    assert first["save"]["settlementLevel"] == 1 and first["save"]["items"]["70001"] == 1100
    s.console("lifecycle-opening-console")
    s.begin_recording("pending-result-return-and-healthy-reopen")
    s.open_settlement("lifecycle")
    result = json.loads(s.call("ChapterReviewObserver", "RequestAndReturn", True))
    s.save("actual-pending-result-request-return", result)
    assert "UIHomeSettlementUpgrade" in result["requested"]["loading"]
    s.wait_read(lambda: s.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true", "normal Login after pending result", 45)
    s.wait(lambda: not (v := json.loads(s.call("ChapterReviewObserver", "Lifecycle")))["pages"]
        and not v["loading"], "owned windows and pending load released", 30)
    s.console("original-play-immediate-console-after-pending-return")
    time.sleep(1)
    s.console("original-play-delayed-console-after-pending-return")
    s.call("MiniwowSessionProbe", "ClickStart")
    s.wait_read(lambda: s.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true", "healthy Home reopened", 45)
    recovered = s.state("committed-once-level2-and-input-after-reopen")
    assert recovered["save"]["settlementLevel"] == 2 and recovered["save"]["items"]["70001"] == 0
    assert recovered["input"]
    s.call("ChapterReviewObserver", "UpgradeIntent")
    s.unchanged(recovered, s.state("no-second-charge-on-reopened-next-gate"))
    s.console("healthy-reopen-original-play-console")
    s.end_recording()
    s.save("lifecycle-runtime-result", {"passed": True, "actualPendingOwnerObserved": True,
        "source": "Declared gold1100 rule input only, no natural chapter or level3 claim",
        "originalPlayImmediateAndDelayedConsoleZero": True, "notWholeAcceptanceVerdict": True})
except Exception:
    s.save("failure", {"traceback": traceback.format_exc()})
    try:
        s.save("original-play-console-before-teardown", s.cli("console", "--type", "error", "--count", "100"))
    except Exception:
        pass
    raise
finally:
    s.end_recording()
    status = s.wait_read(lambda: s.cli("run", "status"), "stable status for final protected restoration", 90)
    if status["isPlaying"]:
        s.finish()
    s.save("candidate-after", check_manifest(args.manifest))
    s.save("full-namespace-after", namespace())
    s.save("after-stop-console", s.wait_read(lambda: s.cli("console", "--type", "error", "--count", "100"),
        "stable post-stop Console read", 45))
