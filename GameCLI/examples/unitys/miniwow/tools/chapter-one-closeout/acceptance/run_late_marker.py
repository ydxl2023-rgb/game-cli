"""Observe the actual late entry window without forcing or delaying a loader."""
from pathlib import Path
import argparse
import json
import time
from run_chapter import ChapterReview


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output", "observer"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Execute only under frozen independent ownership.")
    review = ChapterReview(args)
    with review.protected_case("natural-late-entry"):
        review.call("System.Reflection.Assembly", "LoadFrom", str(args.observer.resolve()))
        review.call("AcceptanceFeatureConditions", "Install", "Unlocked")
        review.call("AcceptanceMarkerLifecycle", "Begin")
        try:
            review.begin_recording("actual-entry-load-and-cover")
            try:
                review.call("MiniwowSessionProbe", "ClickStart")
                def loaded():
                    row = json.loads(review.call("AcceptanceMarkerLifecycle", "Snapshot"))
                    covered = [frame for frame in row["renderedFrames"] if frame.get("mapVisible") and frame.get("entryBound")]
                    return row if len(covered) >= 20 else None
                review.wait(loaded, "real map and hospital entry readiness", timeout=45)
                review.capture("actual-covered-entry")
            finally:
                review.end_recording()
        finally:
            actual = json.loads(review.call("AcceptanceMarkerLifecycle", "End"))
            review.save("actual-native-entry-frames", actual)
        assert not any("observerError" in frame for frame in actual["frames"] + actual["renderedFrames"])
        bound = [frame for frame in actual["renderedFrames"] if frame.get("mapVisible") and frame.get("entryBound")]
        assert bound and all(not marker["active"] for frame in bound for marker in frame["markers"])
        projected = [frame for frame in actual["frames"] if frame.get("mapVisible") and frame.get("entryBound")]
        assert all(frame["entryFacilityCovered"] or frame["entryMapCovered"] for frame in projected)
        review.save("actual-render-boundary-audit", {
            "passed": True, "renderedBoundFrames": len(bound),
            "allRenderedMarkersHidden": True,
            "editorBeforeLateUpdateActiveFrames": sum(any(marker["active"] for marker in frame["markers"]) for frame in projected),
            "allBoundEntryCoverFlagsSet": True,
            "reference": "UIHomeHospitalEntry.ShowFacility stores the flag; LateUpdate projects actual active state. Only native WaitForEndOfFrame observations establish rendered visibility."})
        status = "passed" if actual["actualLateWindow"] and actual["actualBoundUnderMap"] else "incomplete"
        review.save("actual-late-window-result", {
            "status": status,
            "boundMapMarkerCoverPassed": True,
            "reason": "Actual open-map-before-entry window observed." if status == "passed" else
                      "Native loads did not expose an open-map frame before entry binding; no fake delay introduced.",
            "actualLateWindow": actual["actualLateWindow"],
            "actualBoundUnderMap": actual["actualBoundUnderMap"]})
        review.click("CloseClick")
        review.wait_visible_home()
        review.capture("actual-returned-entry")
    review.save("scoped-result", {"lateWindowStatus": status, "wholeAcceptanceComplete": False})


if __name__ == "__main__":
    main()
