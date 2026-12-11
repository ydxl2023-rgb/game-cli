"""Finish actual qualification rejections and one-owner statistics using protected, sourced inputs."""
import argparse
import json
from pathlib import Path
import traceback
from run_construction_cases import ConstructionSession
from s2_runner import ROOT, check_manifest
from check_s2_transactions import rows


class QualificationSession(ConstructionSession):
    def batch(self):
        inputs = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/candidate02-boundary-inputs"
        self.load_case("stats-one", inputs / "stats-one.json", "Statistics-only fixture reuses exact village actually captured after real125 trade, with same-run task metadata; no ownership/equipment invented, origin JSON retained")
        self.open_deployment()
        one = self.deployment("actual-one-owner-statistics")
        assert one["equippedHeroes"] == 1
        for hero in [125, 139]:
            row = next(row for row in one["owned"] if row["heroId"] == hero)
            assert row["equippedPieces"] == (1 if hero == 125 else 0)
            assert row["equippedSlots"] == ([1] if hero == 125 else [])
        self.capture("actual-one-owner-equipment-count")
        self.click("CloseClick")
        results = []
        for name, hero in [("qual-zero139", 139), ("qual-healing125", 125), ("qual-rest125", 125)]:
            before = self.load_case(name, inputs / (name + ".json"), "Protected qualification boundary only; exact ownership/equipment from real natural checkpoint, explicit HP/recovery/rest plus removed target/compacted slots in origin JSON")
            self.begin_recording(name + "-real-rejection")
            self.open_deployment()
            value = self.deployment(name + "-actual-owned-eligibility")
            target = next(row for row in value["owned"] if row["heroId"] == hero)
            assert target["eligible"] is False
            trade = next(row["Trade"] for row in rows("BlacksmithHero") if row["ID"] == hero)
            self.click(["TankClick", "CaptainClick", "RangerClick", "MageClick", "HealerClick"][trade])
            view = self.deployment()
            card = next(row for row in view["visibleCards"] if row["heroId"] == hero)
            if card["button"]["interactable"] and card["button"]["hitOwnsCenter"]:
                pointer = self.parsed("ClickDeploymentHero", hero)
                self.save(name + "-actual-card-pointer", pointer)
                assert pointer["pointer"]["accepted"]
            else:
                self.save(name + "-disabled-card-and-explicit-rejected-request", {
                    "actualCard": card, "request": self.parsed("RequestDeploymentBoundary", hero, True)})
            after = self.state(name + "-actual-rejection-state")
            self.assert_page_ledger_unchanged(before["save"], after["save"], name + "-qualification-rejection")
            assert after["save"]["deployment"] == before["save"]["deployment"]
            self.capture(name + "-actual-feedback")
            self.click("CloseClick")
            self.end_recording()
            results.append({"case": name, "heroId": hero, "rejected": True})
        self.save("qualification-and-stats-result", {"passed": True, "oneOwnerStatistics": True, "rejections": results,
            "scope": "P03 actual0HP/healing/rest rejection plus earlier duplicate/nonowned/invalid slot/lane/missing-party evidence; P07 actual one-equipped-owner plus existing actual0/2-owner and3/4deployed representative counts"})


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "observer", "protection"]:
        parser.add_argument("--" + name, type=Path, required=True)
    args = parser.parse_args()
    args.mode = "qualification-statistics"
    candidate = check_manifest(args.manifest)
    session = QualificationSession(args)
    print(session.output, flush=True)
    try:
        session.save("candidate-before", candidate)
        session.start()
        session.batch()
        errors = session.cli("console", "--type", "error", "--count", "80")
        session.save("console-after-qualified-statistics", errors)
        assert errors["totalCount"] == 0
    except Exception:
        session.save("failure", {"traceback": traceback.format_exc()})
        raise
    finally:
        session.end_recording()
        session.finish()
        session.save("console-after-stop", session.cli("console", "--type", "error", "--count", "80"))
        session.save("candidate-after", check_manifest(args.manifest))
        session.save("s0-user-restored", __import__("protect").verify(session.original_protection))
