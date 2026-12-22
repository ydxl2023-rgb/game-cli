"""Recheck source, raw evidence, and added-default diagnostics for saved history runs."""
import csv
import json
import re
import sys
from pathlib import Path
from save_db import digest, require

ROOT = Path(__file__).resolve().parents[2]
writer = csv.writer(sys.stdout, lineterminator="\n")
writer.writerow(("case", "chapter", "tasks", "receipts", "reports", "strict_codes", "added_defaults",
                 "typed_reopen", "defaults_log_sha256", "source", "sha256"))
for folder in sys.argv[1:]:
    directory = Path(folder)
    for line in (directory / "manifest.jsonl").read_bytes().splitlines():
        entry = json.loads(line)
        name = entry["case"]
        require(entry["sourceUnchanged"] and digest(ROOT / entry["source"]) == entry["sha256"], name)
        for run in entry["runs"]:
            log = directory / (name + "-" + run["name"] + ".log")
            require(digest(log) == run["sha256"], name)
            if run["code"] == 0:
                require(b"PASS all tasks" in log.read_bytes() and b"PASS cold histories" in log.read_bytes(), name)
        path = directory / (name + "-defaults.log")
        details = path.read_text(encoding="utf-8-sig")
        match = re.search(r"PASS opening additions=(\d+)", details)
        require(match and details.count("PASS original and typed defaults") == 2, name)
        require(details.count("added ") == int(match[1]), name)
        counts = entry["database"]["counts"]
        writer.writerow((name, entry["chapter"], counts["task"], counts["ledger_receipts"], counts["reports"],
                         "/".join(str(test["code"]) for test in entry["runs"]), match[1], "pass", digest(path),
                         entry["source"], entry["sha256"]))
