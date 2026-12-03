"""Explicit supplementary interruptions based on actual natural snapshots; not a new full fresh run."""
from pathlib import Path
import argparse
import hashlib
import json
import time
from run_chapter import ChapterReview


class SupplementReview(ChapterReview):
    def load(self):
        self.call("System.Reflection.Assembly", "LoadFrom", str(self.args.observer.resolve()))

    def install_snapshot(self):
        original = self.args.snapshot.read_bytes()
        self.load()
        staged = json.loads(self.call("AcceptanceFeatureConditions", "InstallSnapshot", str(self.args.snapshot.resolve())))
        self.save("supplementary-fixture", {"source": str(self.args.snapshot.resolve()),
                                          "sourceSha256": hashlib.sha256(original).hexdigest(),
                                          "transformation": "Natural village JSON and task states reconstructed into typed preference format.",
                                          "preferences": staged, "fullFreshRun": False})
        assert self.args.snapshot.read_bytes() == original
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "supplementary Home")
        self.wait_visible_home()

    def paid_horn(self):
        with self.protected_case("paid-horn-interruption"):
            self.install_snapshot()
            before = self.task(60112)
            assert before["save"]["recruit"]["pendingHorn"] == 0
            config = json.loads((Path(__file__).resolve().parents[3] / "client/Assets/Data/Jsons/Excels/RecruitStepConfig.bytes").read_text(encoding="utf-8-sig"))["data"]["60112"]
            cost_item = str(config["CostItemID"])
            self.click("TaskClick")
            deadline = time.monotonic() + 120
            pending = None
            while time.monotonic() < deadline:
                state = self.state()
                if state["save"]["recruit"]["pendingHorn"] == 60112:
                    pending = state
                    break
                if not self.press("ContinueClick"):
                    self.press("HornClick")
                time.sleep(.25)
            assert pending, "The actual paid movie never entered its persistent pending boundary."
            self.save("paid-horn-before-interruption", pending)
            assert pending["save"]["items"].get(cost_item, 0) == before["save"]["items"].get(cost_item, 0) - config["CostCount"]
            self.restart("paid-horn-pending")
            self.load()
            # No new recruitment intention is sent; the product resumes the paid movie itself.
            self.task(60113, timeout=180)
            after = self.state("paid-horn-natural-finish")
            assert after["save"]["recruit"]["pendingHorn"] == 0
            assert after["save"]["items"].get(cost_item, 0) == pending["save"]["items"].get(cost_item, 0)
            assert 60112 in after["save"]["recruit"]["completed"]
            assert any(row["id"] == 60112 and row["status"] == "Claimed" for row in after["tasks"])

    def treatment(self):
        with self.protected_case("real-treatment-interruption"):
            self.install_snapshot()
            self.begin_recording("actual-patient-count")
            try:
                self.completed(60103)
                self.click("TaskClick")
                self.task(60104)
                healing = self.wait(lambda: (row if (row := self.state())["save"]["recovery"] == 2 else None), "actual live treatment", timeout=90)
                self.save("actual-treatment-before-stop", healing)
                self.click("CloseClick")
                def actual_patient():
                    state = self.state()
                    markers = {row["name"]: row for row in state["markers"] or []}
                    return state if state["save"]["recovery"] == 2 and markers.get("hospitalPeople", {}).get("active") else None
                patients = self.wait(actual_patient, "real patient1 visible in town", timeout=3)
                self.save("actual-patient-markers", patients)
                marker = next(row for row in patients["markers"] if row["name"] == "hospitalPeople")
                assert any(item["name"] == "HospitalPeopleCount" and item["text"].endswith("1") for item in marker["graphics"])
                self.capture("actual-patient1")
                self.restart("actual-healing")
                self.completed(60104)
                after = self.state("actual-treatment-complete")
                assert after["save"]["items"] == healing["save"]["items"]
                assert after["save"]["heroGold"] == healing["save"]["heroGold"]
                assert after["save"]["healthPercent"] == 100
            finally:
                self.end_recording()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output", "observer", "snapshot"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--case", choices=("horn", "treatment"), required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Execute only under frozen independent ownership.")
    review = SupplementReview(args)
    {"horn": review.paid_horn, "treatment": review.treatment}[args.case]()
    review.save("scoped-result", {"passed": True, "case": args.case, "fullFreshRun": False})


if __name__ == "__main__":
    main()
