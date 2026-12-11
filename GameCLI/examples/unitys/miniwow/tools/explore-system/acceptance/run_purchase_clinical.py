"""Real existing green equipment purchase followed by the owner's actual hospital loop.

Starts from a retained lawful checkpoint and observes its actual fine injury. No health, equipment, materials,
currency, arrivals, task receipts or service deadlines are installed by this tool.
"""
import argparse
import json
from pathlib import Path

import run_explore as existing
from run_clinical import ClinicalReview
import audit_trace as source_purchase_auditor
from audit_purchase_concurrent import audit as audit_concurrent_purchase


class PurchaseClinicalReview(ClinicalReview):
    def ensure_shelf_instance(self, recipe_id):
        saved = self.state()["save"]
        if not any(item["recipeId"] == recipe_id for item in saved["blacksmith"]["shelf"]):
            costs = existing.purchase_module.module.configuration("BlacksmithCost")
            missing = [{"itemId": row["ItemID"], "required": row["Amount"],
                "actual": saved["items"].get(str(row["ItemID"]), 0)} for row in costs.values()
                if row["RecipeID"] == recipe_id and saved["items"].get(str(row["ItemID"]), 0) < row["Amount"]]
            self.save(self.stamp("actual-original-recipe-cost-preflight"), {"recipeId": recipe_id,
                "missing": missing, "inventory": saved["items"]})
            assert not missing, "Actual lawful materials are insufficient; no successful forge is claimed."
        return super().ensure_shelf_instance(recipe_id)

    def buy_existing_green(self, hero, recipe_id):
        recipe = existing.purchase_module.module.configuration("BlacksmithRecipe")[str(recipe_id)]
        self.walk_to(60002)
        self.click("ForgeClick")
        self.wait_page("UIBlacksmith")
        identity = self.ensure_shelf_instance(recipe_id)
        self.pointer("Click", "UIBlacksmith", "HeroClick")
        for _ in range(8):
            row = next(row for row in self.equipment_state()["rows"] if row["heroId"] == hero)
            if any(button["hitOwnsCenter"] for button in row["buttons"]):
                break
            assert self.call("EquipmentReviewObserver", "ScrollBuyers").lower() == "true"
            self.wait(lambda: json.loads(self.call("EquipmentReviewObserver", "BuyerDragResult")),
                "actual buyer scroll finishes", 15)
        self.pointer("ClickHero", hero)
        self.pointer("ClickEquipment", identity)
        trace = self.output / "actual-existing-green-purchase-real-frames.jsonl"
        self.purchase("Start", str(trace.resolve()))
        try:
            pointer = json.loads(self.purchase("ConfirmAndClose"))
            self.save("actual-existing-green-confirm-close", pointer)
            assert pointer["confirm"]["accepted"] and pointer["close"]["accepted"]
            order = next(row for row in pointer["confirm"]["after"]["purchases"] if row["heroId"] == hero)
            assert order["equipmentId"] == identity and not order["committed"]
            def finished():
                current = self.purchase_state()
                equipped = current["economy"]["blacksmith"]["equipped"].get(str(hero))
                return current if equipped and equipped["id"] == identity \
                    and not any(row["purchaseId"] == order["purchaseId"] for row in current["purchases"]) \
                    and current["purchaseViews"] and all(str(hero) not in row["fields"]["visuals"]
                        and str(hero) not in row["fields"]["results"] for row in current["purchaseViews"]) else None
            self.save("actual-existing-green-purchase-cleaned", self.wait(finished,
                "real buyer route, original half-second commit and two-second feedback", 150))
        finally:
            self.purchase("Stop")
        definitions = existing.purchase_module.module.configuration("ExploreDispatchEvent")
        verdict = audit_concurrent_purchase(trace, definitions, hero, identity, recipe_id,
            recipe["Price"], source_purchase_auditor)
        self.save("actual-existing-green-independent-purchase-audit", verdict)
        return identity

    def chain(self):
        self.trace_path = self.output / "actual-green-maximum-clinical-world-and-ledgers.jsonl"
        self.startup_trace_pending = self.trace_path
        installed = False
        try:
            self.install_exact_input()
            installed = True
        finally:
            if not installed:
                self.startup_trace_pending = None
        assert self.startup_trace_pending is None
        self.business_guards_started = True
        self.check_live_guards()
        initial = self.observe("actual-lawful-existing-fine-injury-before-green")
        hero = self.arguments.hero
        original = next(row for row in initial["explorationReview"]["heroes"] if row["heroId"] == hero)
        assert not any("healthPoints" in field for field in self.arguments.declared_fields)
        self.initial_patient_visits = {v["visitId"] for v in initial["saved"]["hospital"]["visits"].values()}
        if self.arguments.medicine_batches:
            self.craft_primary_medicine()
        if self.arguments.food_batches:
            self.supply_actual_inn()
        if self.arguments.buy_missing_copper:
            self.begin_recording(self.stamp("actual-original-shop-copper-for-existing-recipe"))
            self.buy_missing_copper()
            self.end_recording()
        if self.arguments.wait_natural_injury:
            def fine_injury():
                snapshot = self.observe()
                target = next(row for row in snapshot["explorationReview"]["heroes"] if row["heroId"] == hero)
                return snapshot if 80 * target["maximum"] < 100 * target["actualHealth"] \
                    < 100 * target["maximum"] else None
            initial = self.wait(fine_injury, "actual original hunting fine injury before the equipment purchase",
                self.arguments.seconds)
            original = next(row for row in initial["explorationReview"]["heroes"] if row["heroId"] == hero)
            self.save("actual-natural-fine-injury-before-equipment", initial)
        assert 80 * original["maximum"] < 100 * original["actualHealth"] < 100 * original["maximum"]
        old_dispatch = initial["saved"]["explore"]["dispatches"][str(hero)]["dispatchId"]
        self.begin_recording(self.stamp("actual-forge-own-purchase-and-hospital-arbitration"))
        identity = self.buy_existing_green(hero, self.arguments.recipe)
        self.walk_to(60018)
        def recovered():
            state = self.observe()
            saved = state["saved"]
            known = state.get("observedVisitHistory", []) + state.get("visits", [])
            visit = next((row for row in known if row["heroId"] == hero
                and row["visitId"] not in self.initial_patient_visits
                and row["visitId"] in saved["hospital"]["treatmentReceipts"] and row["recoveredHealth"] > 0), None)
            dispatch = saved["explore"]["dispatches"].get(str(hero))
            proof = {"heroId": hero, "completedVisit": visit, "newDispatch": dispatch,
                "actualHealth": saved["healthPoints"][str(hero)], "observedFrame": state["frame"]}
            self.save("current-actual-green-clinical-progress", {"proof": proof, "snapshot": state,
                "healthOrEquipmentOrEconomyFixtureInstalled": False, "wholeSystemAccepted": False})
            return [proof] if visit and dispatch and dispatch["dispatchId"] != old_dispatch \
                and dispatch["phase"] in [1, 2, 3] and dispatch["startedTicks"] >= visit["endTicks"] else None
        proofs = self.wait(recovered, "green buyer's actual own paid treatment and new exploration departure", self.arguments.seconds)
        self.checkpoint("actual-natural-fine-injury-green-maximum-clinical-complete")
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.audit_clinical_trace([hero], proofs)
        previous = None
        committed = None
        for line in self.trace_path.open(encoding="utf-8-sig"):
            current = json.loads(line)
            equipment = current["saved"]["blacksmith"]["equipped"].get(str(hero))
            if previous is not None and equipment and equipment["id"] == identity:
                a = next(row for row in previous["explorationReview"]["heroes"] if row["heroId"] == hero)
                b = next(row for row in current["explorationReview"]["heroes"] if row["heroId"] == hero)
                assert a["actualHealth"] == b["actualHealth"] and a["maximum"] < b["maximum"]
                assert b["actualHealth"] * 100 <= b["maximum"] * 80
                committed = {"before": a, "after": b, "beforeFrame": previous["frame"], "afterFrame": current["frame"]}
                break
            previous = current
        assert committed is not None
        self.save("actual-equipment-maximum-change-preserves-hp-and-enters-clinical-threshold", {
            "originalLawfulFineInjury": original, "purchaseCommit": committed, "completedClinical": proofs,
            "newHealthOrEquipmentFieldWrittenByTool": False, "wholeSystemAccepted": False})
        self.console("actual-existing-green-clinical-console")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, required=True, type=Path)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--purpose", choices=["development-observation", "independent-acceptance"], default="independent-acceptance")
    parser.add_argument("--hero", type=int, default=143)
    parser.add_argument("--recipe", type=int, default=110105)
    parser.add_argument("--seconds", type=int, default=420)
    parser.add_argument("--medicine-batches", type=int, default=0)
    parser.add_argument("--food-batches", type=int, default=0)
    parser.add_argument("--buy-missing-copper", action="store_true")
    parser.add_argument("--wait-natural-injury", action="store_true")
    parser.add_argument("--recording-backend", choices=["window", "jpg"], default="window")
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    args.require_main_and_secondary = False
    args.require_hospital_loop = True
    args.select_area = None
    args.rules = []
    existing.ExploreReview = PurchaseClinicalReview
    existing.execute(args)


if __name__ == "__main__":
    main()
