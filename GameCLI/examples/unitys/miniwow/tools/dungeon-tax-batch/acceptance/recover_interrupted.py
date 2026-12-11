"""Restore only a named interrupted run from its own fresh protection; no business staging."""
import argparse
import datetime
import importlib.util
import json
from pathlib import Path
from types import SimpleNamespace

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("dungeon_recovery_review", HERE / "run_natural.py")
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--run", type=Path, required=True)
parser.add_argument("--observer", type=Path, required=True)
args = parser.parse_args()
contract = json.loads((args.run / "execution-contract.json").read_text(encoding="utf-8-sig"))
options = SimpleNamespace(manifest=Path(contract["candidate"]),
    manifest_sha=contract["manifestSha256"], protection=Path(contract["currentProtection"]),
    observer=args.observer, fresh=False, mode="restore-interrupted-only", record_video=False)
# A normal test constructor rejects the expected in-flight test preferences. Recovery
# uses only existing restoration methods, without start/install or a gameplay action.
review = module.DungeonReview.__new__(module.DungeonReview)
review.arguments = review.args = options
review.protection = json.loads(options.protection.read_text(encoding="utf-8-sig"))
review.backup = None
review.serial = 0
review.output = args.run / ("interrupted-recovery-" + datetime.datetime.now().strftime("%H%M%S"))
review.output.mkdir(exist_ok=False)
review.save("interrupted-run-origin", {"run": str(args.run.resolve()), "contract": contract,
    "businessActions": [], "soleProtection": contract["currentProtection"]})
print(review.output, flush=True)
review.wait_read(lambda: review.cli("screenshot", "--dst", str((review.output / "restore-editor-window.png").resolve())),
    "native Editor bridge before interrupted restoration", 180)
review.wait_read(lambda: review.call("System.Reflection.Assembly", "LoadFrom", str(args.observer.resolve())),
    "read-only external bridge before restoring interrupted run", 180)
review.call("DungeonTaxReviewObserver", "Environment")
review.backup = json.loads((args.run / "typed-backup.json").read_text(encoding="utf-8-sig"))
review.restore_latest()
review.save("final-editor-status", review.cli("run", "status"))
review.save("candidate-after", module.check_manifest(review.arguments.manifest))
