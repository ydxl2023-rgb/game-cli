"""Verify raw UTF-8 candidate text with the Unity-calibrated SpookyHash V2 digest."""
import argparse
import hashlib
import json
from pathlib import Path

import spookyhash


def unity_hash128(raw):
    """Unity prints the 16 digest bytes in little-endian order, with zero seeds."""
    return spookyhash.hash128(raw, seed1=0, seed2=0).to_bytes(16, "little").hex()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("report", type=Path)
    parser.add_argument("--target", default="49841f5a727cf0ffe56ae3693dec06ed")
    args = parser.parse_args()
    report = json.loads(args.report.read_text(encoding="utf-8-sig"))
    rows = []
    for item in report["candidates"]:
        name = item["file"]
        raw = (args.report.parent / name).read_bytes()
        if hashlib.sha256(raw).hexdigest() != Path(name).stem:
            raise ValueError(f"Candidate SHA-256 mismatch: {name}")
        digest = unity_hash128(raw)
        rows.append({"file": name, "bytes": len(raw), "unityHash128": digest,
                     "match": digest == args.target})
    print(json.dumps({"target": args.target, "candidates": rows}, indent=2))


if __name__ == "__main__":
    main()
