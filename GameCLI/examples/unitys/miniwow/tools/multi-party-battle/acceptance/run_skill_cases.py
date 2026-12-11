"""Acquire missing143 through real normal-call transactions, then play remaining approved skill cases."""
import argparse
import hashlib
import json
from pathlib import Path
import traceback
from run_natural_i01 import NaturalSession
from run_construction_cases import ConstructionSession
from s2_runner import check_manifest, assert_draw, reveal_and_acknowledge, wait_button


class SkillSession(NaturalSession):
    def run_skills(self):
        self.install_exact_input()
        actual_owned = {row["heroId"] for row in self.parsed("OpeningInputs")["heroes"]}
        if not {127, 143}.issubset(actual_owned):
            self.save("repeat-page-boundary-scope", {"kind": "already unlocked normal-call feature boundary for missing skill hero; not naturalI01", "noOwnershipOrSeedEdits": True})
            assert self.call("PartyReviewObserver", "OpenRepeatRecruitBoundary").lower() == "true"
            wait_button(self, "DrawClick")
            self.begin_recording("actual-required-healer-acquisition")
            for index in range(5):
                before = self.state("skill-real-draw-" + str(index) + "-before")
                assert before["save"]["items"].get("81001", 0) > 0
                self.click("DrawClick")
                after = self.state("skill-real-draw-" + str(index) + "-committed")
                self.save("skill-real-draw-" + str(index) + "-independent-ledger", assert_draw(before, after))
                reveal_and_acknowledge(self, "skill-real-" + str(index))
                if {127, 143}.issubset(set(after["save"]["recruit"]["heroes"])):
                    break
            else:
                raise RuntimeError("No143 legitimately obtained with the existing sourced whistles; no fabricated ownership is permitted.")
            self.click("CloseClick")
            self.end_recording()
        self.checkpoint("actual-owned143-before-skill-boundary")
        source = self.output / "actual-owned143-before-skill-boundary-natural-preferences.json"
        preferences = json.loads(source.read_text(encoding="utf8"))
        saved = json.loads(preferences["home.homeentity.village"])
        assert {127, 129, 143}.issubset(set(saved["recruit"]["heroes"])) and saved["heroId"] == 125
        before = json.loads(json.dumps(saved))
        saved["healthPercent"] = 44
        saved["recruit"]["health"]["143"] = 44
        saved["deployment"] = {"version": 1, "slots": [
            {"ownedHeroId": 125, "lane": 1, "slot": 0}, {"ownedHeroId": 143, "lane": 1, "slot": 1},
            {"ownedHeroId": 129, "lane": 2, "slot": 0}, {"ownedHeroId": 127, "lane": 3, "slot": 0}]}
        preferences["home.homeentity.village"] = json.dumps(saved, ensure_ascii=False)
        target = self.output / "declared-owned-skill-hp-party-boundary.json"
        target.write_text(json.dumps(preferences, ensure_ascii=False, indent=2), encoding="utf8")
        self.save("declared-skill-input-origin", {"source": str(source), "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(),
            "inputSha256": hashlib.sha256(target.read_bytes()).hexdigest(), "kind": "explicit HP and legal four-person party boundary only; not I01",
            "delta": {key: {"before": before.get(key), "after": saved.get(key)} for key in set(before) | set(saved) if before.get(key) != saved.get(key)},
            "fabricatedOwnershipEquipmentSeedOrProgress": False})
        ConstructionSession.load_case(self, "skills", target,
            "Actual newly recruited143 and existing125/129/127; only125/143 HP44 and legal125+143/129/127 party changed, precise provenance saved")
        self.arguments.stage, self.arguments.speed, self.arguments.expected_win = 101002, 2, "observe"
        self.arguments.observe_hud, self.arguments.record_video = True, True
        self.battle()
        self.save("actual-skill-battle-result", {"passedActualRun": True,
            "scope": "real143 legal recruitment, exact44%125+143 wounded healing pair,129 combo,127 block/counter andBoss; effect/selection audits saved; full B05 requires explicit per-skill ledger review"})


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "observer", "protection", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--input-origin", required=True)
    args = parser.parse_args()
    args.mode, args.input_kind = "skill-cases", "natural-checkpoint"
    candidate = check_manifest(args.manifest)
    session = SkillSession(args)
    print(session.output, flush=True)
    try:
        session.save("candidate-before", candidate)
        session.start()
        session.run_skills()
        errors = session.cli("console", "--type", "error", "--count", "80")
        session.save("console-after-skill-cases", errors)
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
