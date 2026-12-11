"""Independent official marker-only authoring repeat; refuses any frozen-file drift."""
from pathlib import Path
import argparse
import json
import time
from run_battle import Review, CLIENT


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Execute only after explicit frozen independent handoff and permitted marker-only replay.")
    review = Review(args)
    request = CLIENT / "Library/GameCLI/ChapterOneCloseout/markers.request"
    review.check_frozen("frozen-before")
    review.native_guard("native-before")
    assert review.stopped() and not request.exists()
    for index, action in enumerate(("dry-run", "apply", "apply")):
        result = request.parent / ("markers-" + action + ".json")
        stamp = result.stat().st_mtime_ns if result.exists() else None
        if result.exists():
            (review.output / (str(index) + "-prior-" + action + ".json")).write_bytes(result.read_bytes())
        review.check_frozen(str(index) + "-before")
        request.write_text(action, encoding="utf-8")
        review.wait(lambda: not request.exists() and result.exists() and result.stat().st_mtime_ns != stamp,
                    "official marker-only " + action, timeout=60)
        value = json.loads(result.read_text(encoding="utf-8"))
        review.save(str(index) + "-" + action, value)
        assert value["passed"], value
        assert review.stopped()
        review.check_frozen(str(index) + "-after")
    review.native_guard("native-after")
    review.save("scoped-result", {"passed": True, "scope": "official marker-only dry-run and two actual applies, frozen files unchanged"})


if __name__ == "__main__":
    main()
