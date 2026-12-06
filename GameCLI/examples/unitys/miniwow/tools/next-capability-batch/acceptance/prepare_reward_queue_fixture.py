"""Prepare declared127-new/138-duplicate presentation queue, never natural task rewards."""
import argparse
import copy
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--source", type=Path, required=True)
parser.add_argument("--output", type=Path, required=True)
args = parser.parse_args()
assert hashlib.sha256(args.source.read_bytes()).hexdigest() == "97f55cb27df7ecef28f4ef6b9c97e474479b1e6b0ac499521ea76367ca32e7f4"
assert args.output.resolve().is_relative_to((ROOT / "client/Library").resolve())
typed = json.loads(args.source.read_text(encoding="utf-8"))
saved = json.loads(typed["home.homeentity.village"])
before = copy.deepcopy(saved)
assert 127 in saved["recruit"]["heroes"] and 138 in saved["recruit"]["heroes"]
saved["recruit"]["pendingRewards"] = [
    {"taskId": 60753, "itemId": 30127, "heroId": 127, "newHero": True, "fragments": 0},
    {"taskId": 60753, "itemId": 30138, "heroId": 138, "newHero": False, "fragments": 10}]
saved["items"]["31138"] = saved["items"].get("31138", 0) + 10
typed["home.homeentity.village"] = json.dumps(saved, ensure_ascii=False)
raw = (json.dumps(typed, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
args.output.parent.mkdir(parents=True, exist_ok=True)
with args.output.open("xb") as stream:
    stream.write(raw)
origin = {"kind": "declared-boundary-fixture", "fixture": "reward127-new-then138-duplicate-presentation",
    "source": str(args.source.resolve()), "sourceSha256": hashlib.sha256(args.source.read_bytes()).hexdigest(),
    "fixtureSha256": hashlib.sha256(raw).hexdigest(), "before": before, "after": saved,
    "naturalChapterEvidence": False, "actualTaskGrantEvidence": False,
    "declaration": "Declared generic two-item pending presentation queue only. Original60753 formal rewards remain unchanged and do not contain30127. The fixture declares committed127-new and138-duplicate10 receipts plus matching fragment balance; only subsequent actual UI projection, acknowledgement and restart are evidence. This does not prove either acquisition or a natural reward batch."}
with args.output.with_suffix(".origin.json").open("x", encoding="utf-8") as stream:
    json.dump(origin, stream, ensure_ascii=False, indent=2)
print(json.dumps({"fixtureSha256": origin["fixtureSha256"], "naturalChapterEvidence": False}))
