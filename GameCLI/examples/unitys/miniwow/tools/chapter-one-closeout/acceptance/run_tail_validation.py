"""Validate remaining real controls from an exact isolated preference checkpoint; never a full-fresh acceptance."""
from pathlib import Path
import argparse
import hashlib
import json
from run_chapter import ChapterReview


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output", "observer", "preferences", "initial"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Execute only after frozen independent ownership handoff.")
    review = ChapterReview(args)
    with review.protected_case("isolated-tail-validation"):
        review.call("System.Reflection.Assembly", "LoadFrom", str(args.observer.resolve()))
        source = json.loads(args.preferences.read_text(encoding="utf-8"))
        fixture = {"villageRaw": source["home.homeentity.village"],
                   "tasksRaw": source["task.taskcollectionentity.chapterid"],
                   "openingPresent": "home.homeentity.opening" in source,
                   "opening": source.get("home.homeentity.opening", 0)}
        review.save("exact-isolated-checkpoint", fixture)
        review.save("checkpoint-provenance", {"source": str(args.preferences.resolve()),
                    "sha256": hashlib.sha256(args.preferences.read_bytes()).hexdigest(),
                    "fullFreshRun": False, "purpose": "Validate remaining player controls before the final complete fresh run."})
        review.call("AcceptanceLegacySave", "InstallRaw", str(review.output / "exact-isolated-checkpoint.json"))
        review.call("MiniwowSessionProbe", "ClickStart")
        review.wait_read(lambda: review.reliability("HomeReady").lower() == "true", "tail actual Home")
        review.begin_recording("tail-start")
        try:
            review.recruit_and_finish(json.loads(args.initial.read_text(encoding="utf-8")))
        finally:
            review.end_recording()
    review.save("scoped-result", {"passed": True, "fullFreshRun": False, "scope": "remaining first-chapter controls from exact isolated checkpoint"})


if __name__ == "__main__":
    main()
