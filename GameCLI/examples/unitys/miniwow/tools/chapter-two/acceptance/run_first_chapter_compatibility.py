"""Focused chapter-one event compatibility from retained checkpoints; never a full B01 substitute."""
from pathlib import Path
import argparse
import hashlib
import json
from run_supplemental import SupplementalReview


class CompatibilityReview(SupplementalReview):
    def home(self, label):
        value = json.loads(self.call("ChapterTwoCallingObserver", "Snapshot"))
        self.save(label, value)
        return value

    def run(self):
        with self.protected_case(self.args.case):
            self.launch(self.args.fixture)
            initial = self.state("first-chapter-compatibility-initial")
            assert initial["chapter"] == 1
            if self.args.case == "first-dialogue":
                assert initial["tracked"] == 60106
                self.click("TaskClick")
                self.wait(lambda: "ContinueClick" in self.names(), "actual first-chapter brother dialogue")
                actual = self.home("first-chapter-dialogue-keeps-original-main-HUD")
                assert actual["home"]["CampVisible"]
                self.visual("first-chapter-brother-original-HUD")
                self.call("MiniwowSessionProbe", "Return")
                self.wait(lambda: self.reliability("LoginReady").lower() == "true", "Login after old dialogue cancellation")
                self.call("MiniwowSessionProbe", "ClickStart")
                self.wait(lambda: self.reliability("HomeReady").lower() == "true", "chapter-one Home reconstructed")
                after = self.state("first-chapter-cancelled-dialogue-unchanged")
                assert after["tracked"] == 60106 and after["status"] == "Active"
                assert after["save"]["items"] == initial["save"]["items"]
                assert after["save"]["recruit"] == initial["save"]["recruit"]
                self.conversation(60106, 60112)
                assert self.home("first-chapter-closed-dialogue-main-HUD")["home"]["CampVisible"]
                assert self.state()["save"]["recruit"]["regularCount"] == 0
            else:
                assert initial["tracked"] == 60113
                self.conversation(60113, 60114)
                assert self.home("first-free-hero-closed-main-HUD")["home"]["CampVisible"]
                self.conversation(60114, 60107)
                assert self.home("second-free-hero-closed-main-HUD")["home"]["CampVisible"]
                after = self.state("free-three-heroes-regular-count-zero")
                assert set(after["save"]["recruit"]["heroes"]) == {129,133}
                assert after["save"]["recruit"]["regularCount"] == 0
                assert after["save"]["items"].get("83010",0) == initial["save"]["items"].get("83010",0)
                self.click("TaskClick")
                self.click("RepairClick")
                self.claim(60107)
                self.close_page()
                assert self.home("first-chapter-repair-closed-HUD")["home"]["CampVisible"]
                self.save("actual-inn-navigation", self.driver("VisitResident", 60017))
                self.wait(lambda: any(widget["type"] == "UIInn" and widget["count"] == 1
                    for widget in json.loads(self.call("ChapterTwoObserver", "Snapshot"))["widgets"]), "real first-chapter inn page", timeout=90)
                # Inn/Hospital keep their existing underlying Camp VM visible;
                # their page graphics cover it. Only explicit replacement pages
                # request hideMainUI in HomeFacilityPresentationChanged.
                assert self.home("first-chapter-inn-original-covered-HUD")["home"]["CampVisible"]
                self.visual("first-chapter-inn-original-HUD-behavior")
                self.click("CloseClick")
                self.wait(lambda: self.home("first-chapter-inn-closes-restored-HUD")["home"]["CampVisible"], "HUD restores after first-chapter inn")
                self.save("actual-hospital-navigation", self.driver("VisitHospital"))
                self.wait(lambda: any(widget["type"] == "UIHomeHospital" and widget["count"] == 1
                    for widget in json.loads(self.call("ChapterTwoObserver", "Snapshot"))["widgets"]), "real first-chapter hospital page", timeout=90)
                assert self.home("first-chapter-hospital-original-covered-HUD")["home"]["CampVisible"]
                self.visual("first-chapter-hospital-old-facility-behavior")
                self.click("CloseClick")
                self.wait(lambda: self.home("first-chapter-hospital-closes-restored-HUD")["home"]["CampVisible"], "HUD restores after first-chapter hospital")
            self.console_zero("first-chapter-compatibility-before-stop")
        self.console_zero("first-chapter-compatibility-after-stop")
        self.save("scoped-result", {"passed": True, "case": self.args.case,
                  "scope": "Focused chapter-one HomeFacility event compatibility; paid movie and full fresh B01 not executed",
                  "wholeAcceptanceComplete": False, "B01Passed": False})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest","protection","output","observer","fixture"):
        parser.add_argument("--"+name,type=Path,required=True)
    parser.add_argument("--manifest-sha",required=True)
    parser.add_argument("--case",choices=("first-dialogue","free-heroes-facilities"),required=True)
    parser.add_argument("--opening-observer",type=Path)
    parser.add_argument("--from-fixture",type=Path)
    parser.add_argument("--execute",action="store_true")
    args = parser.parse_args()
    assert args.execute
    CompatibilityReview(args).run()


if __name__ == "__main__":
    main()
