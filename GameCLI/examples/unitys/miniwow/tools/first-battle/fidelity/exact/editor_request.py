"""Atomically publish one explicit authoring request and retain its completed editor result."""
from pathlib import Path
import argparse
import json
import os
import time
import uuid

ROOT = Path(__file__).resolve().parents[4]
DIRECTORY = ROOT / "client/Library/MW024"


def request(operation, evidence=None):
    pending = DIRECTORY / "rebuild.request"
    result = DIRECTORY / "rebuild.result"
    if pending.exists():
        raise RuntimeError("Another authoring request is still pending")
    stamp = result.stat().st_mtime_ns if result.exists() else None
    temporary = DIRECTORY / ("request-" + uuid.uuid4().hex + ".tmp")
    temporary.write_text(operation + "\n", encoding="utf8")
    # On Windows rename refuses an existing destination, preserving another writer's request.
    os.rename(temporary, pending)
    deadline = time.monotonic() + 30
    while True:
        if not pending.exists() and result.exists() and result.stat().st_mtime_ns != stamp:
            try:
                raw = result.read_text(encoding="utf8")
            except PermissionError:
                raw = ""
            if raw:
                if raw.strip() != "ok":
                    if raw.lstrip().startswith(("[", "{")):
                        try:
                            json.loads(raw)
                        except json.JSONDecodeError:
                            raw = ""
                    else:
                        raise RuntimeError(raw)
                if raw:
                    if evidence:
                        Path(evidence).write_text(raw, encoding="utf8")
                    return raw
        if time.monotonic() >= deadline:
            raise TimeoutError("Editor request has not completed; inspect the live editor before retrying")
        time.sleep(.05)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("operation")
    parser.add_argument("--evidence")
    args = parser.parse_args()
    value = request(args.operation, args.evidence)
    print(json.dumps({"operation": args.operation, "completed": True, "resultBytes": len(value.encode("utf8"))}))
