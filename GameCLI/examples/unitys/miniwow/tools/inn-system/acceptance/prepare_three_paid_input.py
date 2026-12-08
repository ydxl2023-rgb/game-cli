"""Remove the unsupported fourth hero from the existing declared paid boundary.

Three formal consumers125/129/133, existing future-tier food and every economic
field remain exactly the recorded boundary. This does not claim natural food.
"""
import argparse
import hashlib
import json
from pathlib import Path

from prepare_boundary_inputs import differences


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    original_preferences = json.loads(args.source.read_text(encoding="utf-8-sig"))
    original = json.loads(original_preferences["home.homeentity.village"])
    saved = json.loads(json.dumps(original))
    assert saved["explore"]["dispatches"]["139"]["heroId"] == 139
    del saved["explore"]["dispatches"]["139"]
    del saved["inn"]["visits"]["139"]
    assert set(saved["inn"]["visits"]) == {"125", "129", "133"}
    preferences = dict(original_preferences)
    preferences["home.homeentity.village"] = json.dumps(saved, ensure_ascii=False, separators=(",", ":"))
    with args.output.open("x", encoding="utf-8") as stream:
        json.dump(preferences, stream, ensure_ascii=False, indent=2)
    origin = {"source": str(args.source.resolve()), "sourceSha256": hashlib.sha256(args.source.read_bytes()).hexdigest(),
        "output": str(args.output.resolve()), "sha256": hashlib.sha256(args.output.read_bytes()).hexdigest(),
        "kind": "declared level51 tier6 stock/three real unpaid reservations; no natural-source claim",
        "purpose": "Real paid10s lifecycle/retired-owner boundaries with no unrelated unsupported fourth dispatch.",
        "diffs": differences(original, saved), "unityCalls": 0}
    args.output.with_suffix(".origin.json").write_text(json.dumps(origin, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"output": str(args.output), "sha256": origin["sha256"]}))


if __name__ == "__main__":
    main()
