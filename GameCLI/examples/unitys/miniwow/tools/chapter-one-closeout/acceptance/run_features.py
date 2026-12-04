"""Independent isolated feature gates, actual direct intents and full-Play restoration."""
from pathlib import Path
import argparse
import json
import time
from run_battle import Review


class FeatureReview(Review):
    def load(self):
        self.call("System.Reflection.Assembly", "LoadFrom", str(self.args.observer.resolve()))

    def feature(self, method, *arguments):
        return json.loads(self.call("AcceptanceFeatureConditions", method, *arguments))

    def test_boundary(self, boundary):
        with self.protected_case(boundary):
            self.load()
            self.save(boundary + "-fixture", self.feature("Install", boundary))
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "feature fixture Home")
            time.sleep(1)
            before = self.feature("Snapshot")
            self.save(boundary + "-computed", before)
            expected_hospital = boundary != "HospitalCompleted"
            expected_inn = boundary == "Unlocked"
            assert before["hospitalAvailable"] == expected_hospital
            assert before["innAvailable"] == expected_inn
            assert before["battleStatus"] == ("Available" if expected_inn else "Locked")
            assert before["battleRequiredTask"] == 60101
            unsupported = self.feature("UnsupportedCondition")
            self.save(boundary + "-unsupported", unsupported)
            assert unsupported["failure"] and unsupported["restored"]
            for feature, available, widget in (("Hospital", expected_hospital, "UIHomeHospital"),
                                               ("Inn", expected_inn, "UIInn"),
                                               ("Battle", expected_inn, "UIBattleEntry")):
                self.save(boundary + "-" + feature + "-direct", self.feature("Signal", feature))
                if available:
                    state = self.wait(lambda: (row if widget in (row := self.feature("Snapshot"))["widgets"] else None),
                                      "available direct " + feature, timeout=90)
                    self.save(boundary + "-" + feature + "-opened", state)
                    self.click("CloseClick")
                    self.wait(lambda: widget not in self.feature("Snapshot")["widgets"], "closed " + feature)
                else:
                    time.sleep(1.5)
                    state = self.feature("Snapshot")
                    self.save(boundary + "-" + feature + "-blocked", state)
                    assert widget not in state["widgets"]
                assert state["saved"]["items"] == before["saved"]["items"]
                assert state["saved"]["receipts"] == before["saved"]["receipts"]
            self.cli("run", "stop")
            self.wait(self.stopped, "feature full Stop")
            self.restore_visible_editor(boundary + "-restart")
            self.cli("run", "play")
            self.prepare_game_view()
            self.wait_read(lambda: self.reliability("LoginReady").lower() == "true", "feature restarted Login")
            self.load()
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "feature restarted Home")
            restored = self.feature("Snapshot")
            self.save(boundary + "-restored-gates", restored)
            assert all(restored[key] == before[key] for key in ("hospitalAvailable", "innAvailable", "battleStatus", "battleRequiredTask"))
            assert restored["saved"]["items"] == before["saved"]["items"]

    def presentation_controls(self):
        with self.protected_case("entry-presentation-contract"):
            self.probe("Prepare", True)
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait_read(lambda: self.reliability("HomeReady").lower() == "true", "entry presentation Home")
            self.load()
            original = self.feature("PresentationEntry")
            self.save("presentation-entry-source", original)
            self.save("feedback-language-contract", json.loads(self.call("MiniwowHomeProbe", "VerifyFeedbackLanguage")))
            try:
                for visible, unlocked in ((False, False), (False, True), (True, False), (True, True)):
                    assert self.call("MiniwowHomeProbe", "SetEntryAvailability", original["id"], visible, unlocked).lower() == "true"
                    actual = self.feature("DirectEntry", original["id"])
                    self.save("presentation-" + str(visible) + "-" + str(unlocked), actual)
                    row = next(entry for entry in actual["presentation"]["entries"] if entry["id"] == original["id"])
                    assert row["visible"] == visible and row["locked"] == (not unlocked)
                    assert actual["decision"] == ("Invalid" if not visible else "Allowed" if unlocked else "Locked")
                    assert actual["presentation"]["feedbackVisible"] and actual["presentation"]["feedback"]
            finally:
                self.call("MiniwowHomeProbe", "SetEntryAvailability", original["id"], original["visible"], original["unlocked"])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output", "observer"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Execution requires frozen independent ownership handoff.")
    review = FeatureReview(args)
    for boundary in ("HospitalCompleted", "InnCompleted", "Unlocked"):
        review.test_boundary(boundary)
    review.presentation_controls()
    review.save("scoped-result", {"passed": True, "scope": "claimed boundaries, direct intentions, unsupported conditions and full Play restart"})


if __name__ == "__main__":
    main()
