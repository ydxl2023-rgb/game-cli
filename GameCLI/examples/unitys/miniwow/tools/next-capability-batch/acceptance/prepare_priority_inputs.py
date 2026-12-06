"""Compose explicit dual-pending presentation fixtures from actual paid and activation receipts.

These combinations never claim a natural chapter, cost source or historical state.
"""
import copy
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
RUNS = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance"
activation = RUNS / "20261206-102555-party-activation-ui/actual60753-committed-unacknowledged-natural-preferences.json"
paid_call = RUNS / "20261206-101430-party-natural-prefix/natural-draw-committed-0.json"
paid_horn = ROOT / "client/Library/GameCLI/ChapterTwo/runs/20261203-155902-paid-video-diagnosis/actual-state.json"
source_typed = json.loads(activation.read_text(encoding="utf-8"))
source_save = json.loads(source_typed["home.homeentity.village"])
call_save = json.loads(paid_call.read_text(encoding="utf-8"))["save"]
horn_save = json.loads(paid_horn.read_text(encoding="utf-8"))["save"]
out = ROOT / "client/Library/GameCLI/NextCapabilityBatch/acceptance/dual-pending-fixtures"
out.mkdir(parents=True, exist_ok=True)
for kind in ["call", "horn"]:
    typed = copy.deepcopy(source_typed)
    saved = copy.deepcopy(source_save)
    if kind == "call":
        rewards = saved["recruit"]["pendingRewards"]
        saved["recruit"] = copy.deepcopy(call_save["recruit"])
        saved["recruit"]["pendingRewards"] = rewards
        if 138 not in saved["recruit"]["heroes"]:
            saved["recruit"]["heroes"].append(138)
        if "138" in source_save["recruit"]["health"]:
            saved["recruit"]["health"]["138"] = source_save["recruit"]["health"]["138"]
    else:
        saved["recruit"]["pendingHorn"] = horn_save["recruit"]["pendingHorn"]
        saved["recruit"]["completed"] = [value for value in saved["recruit"]["completed"] if value != 60112]
        saved["receipts"] = [value for value in saved["receipts"] if value != 60112]
        tasks = json.loads(typed["task.taskcollectionentity.chapterid"])
        next(row for row in tasks["tasks"] if row["id"] == 60112).update(status=0, progress=0)
        typed["task.taskcollectionentity.chapterid"] = json.dumps(tasks, ensure_ascii=False)
    typed["home.homeentity.village"] = json.dumps(saved, ensure_ascii=False)
    path = out / (kind + ".json")
    path.write_text(json.dumps(typed, ensure_ascii=False, indent=2), encoding="utf-8")
    origin = {"kind": "declared-boundary-fixture", "fixture": "dual-pending-" + kind,
        "fixtureSha256": hashlib.sha256(path.read_bytes()).hexdigest(), "naturalChapterEvidence": False,
        "sources": [{"path": str(p), "sha256": hashlib.sha256(p.read_bytes()).hexdigest()}
            for p in [activation, paid_call if kind == "call" else paid_horn]],
        "declaration": "Explicit composite of independently retained actual committed pending receipts. Associated hero138 ownership and task prerequisite context remain declared from the activation fixture; pendingCall fields reuse the actual paid natural draw, pendingHorn identity reuses an actual paid original-movie observation. This combination never existed as a natural checkpoint. Economic acquisition and chapter progression are not tested here.",
        "recruitBefore": source_save["recruit"], "recruitAfter": saved["recruit"],
        "taskContextBefore": json.loads(source_typed["task.taskcollectionentity.chapterid"]),
        "taskContextAfter": json.loads(typed["task.taskcollectionentity.chapterid"])}
    path.with_suffix(".origin.json").write_text(json.dumps(origin, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"path": str(path), "sha256": origin["fixtureSha256"]}))
