"""Independent source reveal, duplicate transaction and owned-resource lifecycle checks."""
from pathlib import Path
import argparse
import json
import time
from run_supplemental import SupplementalReview


class CallingReview(SupplementalReview):
    def calling(self, label=None):
        value = json.loads(self.call("ChapterTwoCallingObserver", "Snapshot"))
        if label:
            self.save(label, value)
        return value

    def ready_result(self):
        return self.wait(lambda: (value if (value := self.calling())["owner"]
                         and value["owner"]["ResultVisible"] and not value["playing"] else None),
                         "actual original reveal finished and saved result visible", timeout=30)

    def check_commit(self, before, after):
        assert after["save"]["items"]["81001"] == before["save"]["items"]["81001"] - 1
        assert after["save"]["recruit"]["regularCount"] == 1
        assert after["save"]["recruit"]["pendingCall"] == 139
        assert set(after["save"]["recruit"]["heroes"]) == set(before["save"]["recruit"]["heroes"]) | {139}

    def run(self):
        with self.protected_case(self.args.case):
            self.launch(self.args.fixture)
            baseline = self.calling("home-baseline")
            assert baseline["home"]["CampVisible"]
            self.first_call()
            before = self.state("before-real-call")
            native = self.calling("source-main-before-call")
            assert not native["home"]["CampVisible"]
            assert native["owner"]["TaskText"].endswith("(0/1)")
            snapshot = json.loads(self.call("ChapterTwoObserver", "Snapshot"))
            assert all(button["name"] not in ("MultipleClick", "UnavailableClick") for button in snapshot["buttons"])
            self.visual("source-main-before-call")
            self.call("ChapterTwoCallingObserver", "Begin")
            self.begin_recording("actual-calling-" + self.args.case)
            try:
                self.click("DrawClick")
                committed = self.completed(60219)
                self.check_commit(before, committed)
                actual = self.calling("actual-calling-start")
                assert actual["playing"] and actual["owner"]["CallingVisible"]
                assert not actual["home"]["CampVisible"]
                assert actual["owner"]["TaskText"].endswith("(1/1)")
                duplicate = self.driver("DuplicateCall")
                self.save("repeat-business-intent-during-calling", duplicate)
                assert duplicate["before"] == duplicate["after"]
                self.visual("actual-calling-start")
                if self.args.case == "normal":
                    started = time.monotonic()
                    for index, offset in enumerate((2, 4, 7, 9)):
                        while time.monotonic() < started + offset:
                            time.sleep(.05)
                        if self.calling()["playing"]:
                            self.calling("actual-calling-phase-" + str(index))
                            self.visual("actual-calling-phase-" + str(index))
                    self.ready_result()
                elif self.args.case == "skip":
                    self.click("CallingSkipClick")
                    self.ready_result()
                else:
                    self.save("calling-before-interrupt", self.calling())
                    if self.args.case == "full-stop":
                        self.save("trace-before-full-stop", json.loads(self.call("ChapterTwoCallingObserver", "End")))
                        self.restart("calling-full-stop")
                    else:
                        self.call("MiniwowSessionProbe", "Return")
                        self.wait(lambda: self.reliability("LoginReady").lower() == "true", "Login after real calling interrupt")
                        retired = self.calling("calling-login-resource-baseline")
                        assert not retired["playing"] and not retired["stage"]
                        assert all(camera["target"] == 0 for camera in retired["cameras"])
                        self.call("MiniwowSessionProbe", "ClickStart")
                        self.wait(lambda: self.reliability("HomeReady").lower() == "true", "recreated Home with saved pending result")
                    self.ready_result()
                if self.args.case != "full-stop":
                    trace = json.loads(self.call("ChapterTwoCallingObserver", "End"))
                    self.save("actual-calling-transition-trace", trace)
                self.end_recording()
                final = self.state("result-before-acknowledgement")
                for name in ("items", "recruit", "receipts", "assemblies", "passedStages", "lastFight"):
                    assert final["save"][name] == committed["save"][name], name
                result = self.calling("actual-result-releases-effects")
                assert not result["playing"] and not result["stage"]
                assert all(camera["target"] == 0 for camera in result["cameras"])
                self.visual("actual-original-result")
                if self.args.case == "normal":
                    timeline = trace["transitions"]
                    selected = []
                    for row in timeline:
                        if row.get("light", "") and "choukaguang" in row["light"] and row.get("colors"):
                            white = [index for index, color in enumerate(row["colors"]) if color > .99]
                            if len(white) == 1 and (not selected or white[0] != selected[-1]["index"]):
                                selected.append({"index": white[0], "elapsed": row["elapsed"]})
                    self.save("observed-original-candidate-order", selected)
                    assert [row["index"] for row in selected] == [0, 1, 2] * 8, selected
                    active = [row["elapsed"] for row in timeline if row["playing"]]
                    end = next(row["elapsed"] for row in timeline if not row["playing"] and row["elapsed"] > active[0])
                    duration = end - active[0]
                    assert 12.1 <= duration <= 15, duration
                    self.save("source-timing-comparison", {"sourceSeconds": 12.205814677640603,
                        "observedSeconds": duration, "frameSchedulingToleranceSeconds": 2.8,
                        "orderedHighlights": len(selected), "passed": True})
                self.click("ResultCloseClick")
                self.wait(lambda: self.calling()["home"]["CampVisible"], "main HUD restores after explicit result close")
                closed = self.calling("closed-result-hud-and-camera-baseline")
                assert closed["owner"] is None and not closed["stage"]
                time.sleep(2)
                assert self.calling()["owner"] is None
                after_ack = self.state("after-one-real-acknowledgement")
                assert after_ack["save"]["recruit"]["pendingCall"] == 0
                assert after_ack["save"]["items"] == committed["save"]["items"]
                self.visual("main-hud-restored-after-result")
                self.console_zero("calling-before-stop")
            finally:
                self.end_recording()
        self.console_zero("calling-after-stop")
        self.save("scoped-result", {"passed": True, "case": self.args.case, "wholeAcceptanceComplete": False,
                  "scope": "source Calling presentation and one durable transaction; no fresh-first-chapter claim"})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output", "observer", "fixture"):
        parser.add_argument("--"+name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--opening-observer", type=Path)
    parser.add_argument("--from-fixture", type=Path)
    parser.add_argument("--case", choices=("normal", "skip", "interrupt", "full-stop"), required=True)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    assert args.execute, "Explicit independent handoff required."
    CallingReview(args).run()


if __name__ == "__main__":
    main()
