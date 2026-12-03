"""Independent A02 regression using an actual retained completed-but-unclaimed preference checkpoint."""
from pathlib import Path
import argparse
import hashlib
import json
from run_chapter import ChapterReview


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output", "observer", "preferences"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Execute only after frozen independent handoff.")
    review = ChapterReview(args)
    with review.protected_case("actual-reward-83010"):
        original = args.preferences.read_bytes()
        data = json.loads(original)
        fixture = {"villageRaw": data["home.homeentity.village"], "tasksRaw": data["task.taskcollectionentity.chapterid"],
                   "openingPresent": "home.homeentity.opening" in data, "opening": data.get("home.homeentity.opening", 0)}
        review.save("exact-completed-checkpoint", fixture)
        review.save("checkpoint-provenance", {"source": str(args.preferences.resolve()), "sha256": hashlib.sha256(original).hexdigest(),
                                             "origin": "Actual development gameplay completed without claim; no progress injected by acceptance.", "fullFreshRun": False})
        review.call("System.Reflection.Assembly", "LoadFrom", str(args.observer.resolve()))
        review.call("AcceptanceLegacySave", "InstallRaw", str(review.output / "exact-completed-checkpoint.json"))
        review.call("MiniwowSessionProbe", "ClickStart")
        review.wait_read(lambda: review.reliability("HomeReady").lower() == "true", "actual completed checkpoint Home")
        before = review.completed(60106)
        review.begin_recording("actual-whistle-claim")
        try:
            review.click("TaskClick")
            def read_icon():
                row = json.loads(review.call("AcceptanceRewardView", "Snapshot"))
                return row if any(item["active"] and item["sprite"] and item["sprite"].endswith("/big_whistle.png") for item in row["icons"]) else None
            icon = review.wait(read_icon, "actual big-whistle reward instance", timeout=3)
            review.save("actual-whistle-icon", icon)
            review.capture("actual-whistle-icon")
            def read_caption():
                row = json.loads(review.call("AcceptanceRewardView", "Snapshot"))
                return row if any(item["active"] and item["a"] > .5 and item["text"] for item in row["captions"]) else None
            caption = review.wait(read_caption, "actual localized reward caption", timeout=3)
            review.save("actual-whistle-caption", caption)
            review.capture("actual-whistle-caption")
            after = review.task(60112)
            assert after["save"]["items"].get("83010", 0) == before["save"]["items"].get("83010", 0) + 1
            console = review.cli("console", "--type", "error", "--count", "100")
            review.save("normal-claim-console", console)
            assert console["totalCount"] == 0
            assert args.preferences.read_bytes() == original
        finally:
            review.end_recording()
    review.save("scoped-result", {"passed": True, "defect": "A02", "fullFreshRun": False})


if __name__ == "__main__":
    main()
