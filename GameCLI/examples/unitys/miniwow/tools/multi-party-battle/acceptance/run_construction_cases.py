"""Independent remaining10010 boundary/migration/idempotence cases on exact protected inputs.

Actual construction/claim/art were already completed by the final natural I01.
This batch closes the missing rejection/legacy/retry cases without replaying I01.
"""
import argparse
import hashlib
import json
from pathlib import Path
import traceback
import time
from run_natural_i01 import NaturalSession
from s2_runner import ROOT, check_manifest


class ConstructionSession(NaturalSession):
    def load_case(self, label, source, origin, kind="declared-boundary-fixture"):
        self.end_recording()
        if self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true":
            assert self.call("MiniwowSessionProbe", "Return").lower() == "true"
            self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
                           "normal Login before next isolated fixture", 30)
        self.arguments.input = source
        self.arguments.input_origin = origin
        self.arguments.input_kind = kind
        self.save(label + "-input-origin", {"path": str(source),
            "sha256": hashlib.sha256(source.read_bytes()).hexdigest(), "kind": kind, "origin": origin})
        self.install_exact_input()
        return self.state(label + "-actually-loaded")

    def open_fixture_forge(self, label, expected_pages=1):
        self.save(label + "-explicit-feature-boundary", json.loads(self.call("EquipmentReviewObserver", "OpenAtBoundary")))
        self.wait(lambda: self.equipment_state()["pages"] == expected_pages, "actual fixture forge availability", 20)
        return self.state(label + "-after-real-feature-open")

    @staticmethod
    def economy(value):
        return {key: value["save"].get(key) for key in ["items", "receipts", "buildings", "blacksmith", "recruit", "heroGold", "heroGoldById", "passedStages", "fightReceipts"]}

    def batch(self):
        real = self.arguments.real_run
        boundaries = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/candidate02-boundary-inputs"
        original = ROOT / "tools/chapter-two/acceptance/candidate04/fresh-final-01/fixture-preferences-before-restore.json"
        if not self.arguments.skip_locked:
            before = self.load_case("locked", original, "Original natural60321,60329 not claimed; no forge construction", "natural-checkpoint")
            after = self.open_fixture_forge("locked", 0)
            assert not any(row["id"] == 10010 for row in after["tasks"])
            assert self.economy(after) == self.economy(before)

        level0 = real / "after-first-victory-and-real60329-claim-natural-preferences.json"
        before = self.load_case("legal-level0", level0, "Exact real candidate02 first victory/60329 claimed checkpoint; forge not repaired", "natural-checkpoint")
        self.begin_recording("gpu-frame-preflight")
        first_frame = int(self.state()["frame"])
        time.sleep(1.5)
        final_frame = int(self.state()["frame"])
        self.end_recording()
        preflight = json.loads((self.output / "gpu-frame-preflight-raw-manifest.json").read_text(encoding="utf8"))
        if preflight.get("captureKind") == "window-video":
            validation = preflight["validation"]
            assert validation["frames"] >= 3 and validation["lastPts"] > validation["firstPts"]
            assert final_frame > first_frame
            self.save("gpu-frame-preflight-actual-advance", {"source": preflight["source"],
                "samples": validation["frames"], "firstFrame": first_frame, "finalFrame": final_frame,
                "seconds": validation["lastPts"] - validation["firstPts"], "desktopRegionCapture": False,
                "captureKind": "window-video", "unityFrameEvidence": "PartyReviewObserver.Snapshot.frame reads Time.frameCount; separate from video frame numbers"})
        else:
            frames = Path(preflight["source"]) / "frames.tsv"
            samples = [line.split("\t") for line in frames.read_text(encoding="utf8").splitlines()]
            assert len(samples) >= 3 and int(samples[-1][2]) > int(samples[0][2]) and float(samples[-1][0]) > float(samples[0][0])
            self.save("gpu-frame-preflight-actual-advance", {"source": preflight["source"], "samples": len(samples),
                "firstFrame": int(samples[0][2]), "finalFrame": int(samples[-1][2]),
                "seconds": float(samples[-1][0]) - float(samples[0][0]), "desktopRegionCapture": False})
        self.open_fixture_forge("legal-level0")
        assert not any(row["id"] == 10010 for row in self.state()["tasks"])
        self.click("CloseClick")
        after = self.state("legal-level0-real-close-without-repair")
        assert self.economy(before) == self.economy(after)

        before = self.load_case("poor-repair", boundaries / "construction-poor.json", "Exact legal level0 checkpoint; only player gold set1099, one below real1100 repair cost; full source/delta in construction-poor-origin.json")
        self.begin_recording("real-insufficient-repair")
        self.open_fixture_forge("poor-repair")
        self.click("RepairClick")
        after = self.state("real-insufficient-repair-rejected")
        assert self.economy(before) == self.economy(after)
        assert not any(row["id"] == 10010 for row in after["tasks"])
        self.capture("actual-insufficient-repair-feedback")
        self.click("CloseClick")
        self.end_recording()

        before = self.load_case("legacy-missing", boundaries / "construction-missing.json", "Actual real repaired-before-claim checkpoint; only remove10010 task receipt to represent an old legal repaired save; full origin JSON")
        source = json.loads(json.loads((boundaries / "construction-missing.json").read_text())["home.homeentity.village"])
        after = self.open_fixture_forge("legacy-missing")
        task = next(row for row in after["tasks"] if row["id"] == 10010)
        assert task["status"] == "Completed" and task["progress"] == 1
        assert sum(row["id"] == 10010 for row in after["tasks"]) == 1
        assert after["save"]["items"] == source["items"] and after["save"]["receipts"] == source["receipts"]
        for index in range(2):
            self.save("legacy-missing-repeat-observation-" + str(index), self.parsed("RepeatVillageObservationBoundary"))
        assert self.economy(after) == self.economy(self.state())
        self.click("CloseClick")
        rejected = self.parsed("RetryTaskClaimBoundary", 10010, True)
        self.save("legacy10010-missing-receiver-real-claim-rejected", rejected)
        assert rejected["before"] == rejected["after"] and rejected["actualStatus"] == "Completed"
        self.begin_recording("legacy-real-reward-and-return")
        self.click("TaskClick")
        def claimed_task():
            value = self.state()
            return value if any(row["id"] == 10010 and row["status"] == "Claimed" for row in value["tasks"]) else None
        claimed = self.wait(claimed_task, "actual old-save HUD10010 claim", 20)
        self.save("legacy10010-actual-HUD-claim", claimed)
        assert claimed["save"]["items"].get("76002", 0) == source["items"].get("76002", 0) + 10
        assert claimed["save"]["items"].get("81005", 0) == source["items"].get("81005", 0) + 100
        self.observe_task_rewards("legacy10010", {76002, 81005})
        self.end_recording()
        for task_id in [10010, 60329]:
            value = self.parsed("RetryTaskClaimBoundary", task_id, False)
            self.save("legacy-duplicate-real-claim-" + str(task_id), value)
            assert value["before"] == value["after"] and value["actualStatus"] == "Claimed"
        self.full_restart()
        self.load_observer()
        assert self.economy(self.state("legacy-after-claim-full-restart")) == self.economy(claimed)

        before = self.load_case("legacy-active", boundaries / "construction-active.json", "Actual repaired checkpoint with same real10010 task restored Active/progress0 to test absolute building observation migration; no receipt/economy fabrication")
        after = self.open_fixture_forge("legacy-active")
        task = next(row for row in after["tasks"] if row["id"] == 10010)
        assert task["status"] == "Completed" and task["progress"] == 1
        assert sum(row["id"] == 10010 for row in after["tasks"]) == 1
        assert 10010 not in after["save"]["receipts"]
        assert self.economy(before) == self.economy(after)
        self.click("CloseClick")

        before = self.load_case("already-claimed", real / "after-real-two-owner-equipment-natural-preferences.json", "Exact real natural10010 claimed and two weapons traded; zero shards remain from two real recipe costs", "natural-checkpoint")
        for index in range(2):
            self.open_fixture_forge("already-claimed-" + str(index))
            self.save("already-claimed-reobserve-" + str(index), self.parsed("RepeatVillageObservationBoundary"))
            self.click("CloseClick")
        for task_id in [10010, 60329]:
            value = self.parsed("RetryTaskClaimBoundary", task_id, False)
            self.save("already-claimed-duplicate-" + str(task_id), value)
            assert value["before"] == value["after"] and value["actualStatus"] == "Claimed"
        after = self.state("already-claimed-after-reopen-retry")
        assert self.economy(before) == self.economy(after)
        assert sum(row["id"] == 10010 for row in after["tasks"]) == 1
        assert all(row["status"] != "Claimed" for row in after["tasks"] if row["id"] in [60321, 60325])
        self.save("construction-boundaries-result", {"passed": True,
            "scope": "locked/level0/no action/real failed1100 repair; old repaired missing task issued once with no auto grant; missing receiver fails atomically; old Active observes real level; real HUD claim and duplicate10010/60329 claims/reopen/restart idempotent; no parent progression"})


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "observer", "protection", "real-run"]:
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--run", action="store_true")
    parser.add_argument("--skip-locked", action="store_true")
    args = parser.parse_args()
    args.mode = "construction-boundaries"
    if not args.run:
        print(json.dumps({"prepared": True, "unityOperated": False}))
        raise SystemExit(0)
    candidate = check_manifest(args.manifest)
    session = ConstructionSession(args)
    print(session.output, flush=True)
    try:
        session.save("candidate-before", candidate)
        session.start()
        session.batch()
        errors = session.cli("console", "--type", "error", "--count", "80")
        session.save("console-after-construction-cases", errors)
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
