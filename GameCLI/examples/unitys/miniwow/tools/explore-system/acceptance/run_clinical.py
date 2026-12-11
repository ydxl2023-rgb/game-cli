"""Declared-patient clinical replay through actual world routes, payment and departure.

The input declaration is external and recorded by the existing protected runner.
This tool never installs health, moves actors, requests arrival or completes a service.
"""
import argparse
import hashlib
import json
from pathlib import Path
import struct
import time

import run_explore as existing
from run_cases import CaseReview


class ClinicalReview(CaseReview):
    def check_live_guards(self):
        super().check_live_guards()
        if not getattr(self, "business_guards_started", False) or getattr(self, "restoring", False):
            return
        original = json.loads(self.arguments.input.read_text(encoding="utf-8-sig"))
        original_saved = json.loads(original["home.homeentity.village"])
        excluded = {visit["visitId"] for owner in ["hospital", "inn"]
            for visit in (original_saved.get(owner) or {}).get("visits", {}).values()}
        raw = self.call("MiniwowChapterProbe", "CapturePreferences")
        typed = json.loads(raw)
        saved = json.loads(typed["home.homeentity.village"])
        captured = getattr(self, "actual_paid_checkpoint_ids", set())
        for owner in ["hospital", "inn"]:
            for visit in saved[owner]["visits"].values():
                identity = visit["visitId"]
                if visit["phase"] != 3 or visit["paidGold"] <= 0 or identity in excluded | captured:
                    continue
                folder = self.output / "actual-paid-checkpoints" / (owner + "-" + str(visit["heroId"]) + "-" + identity)
                folder.mkdir(parents=True, exist_ok=False)
                payload = raw.encode("utf-8")
                (folder / "preferences.json").write_bytes(payload)
                origin = {"inputSha256": hashlib.sha256(payload).hexdigest(),
                    "sourceInput": str(self.arguments.input.resolve()), "sourceInputSha256": self.arguments.input_sha,
                    "sourceInputOrigin": self.arguments.input_origin,
                    "syntheticGameplayFields": self.arguments.declared_fields,
                    "actualObservedUnix": time.time(), "actualServiceOwner": owner, "actualServiceRecord": visit,
                    "capturedFrom": "unmodified whole MiniwowChapterProbe.CapturePreferences return",
                    "typedKeys": sorted(typed), "servicePaymentOrDeadlineManufactured": False,
                    "naturalHuntingInjuryClaimed": False, "wholeSystemAccepted": False}
                (folder / "origin.json").write_text(json.dumps(origin, ensure_ascii=False, indent=2), encoding="utf-8")
                captured.add(identity)
                self.save(self.stamp("actual-paid-whole-typed-checkpoint"), {"path": str(folder), "origin": origin})
        self.actual_paid_checkpoint_ids = captured

    def chain(self):
        self.install_exact_input()
        self.business_guards_started = True
        self.check_live_guards()
        initial = self.observe("declared-patient-input-actually-loaded")
        targets = [initial["saved"]["heroId"], self.arguments.hero]
        assert len(set(targets)) == 2
        self.initial_patient_visits = {v["visitId"] for v in initial["saved"]["hospital"]["visits"].values()}
        self.initial_patient_dispatches = {str(hero): initial["saved"]["explore"]["dispatches"][str(hero)]["dispatchId"]
            for hero in targets}
        self.trace_path = self.output / "actual-clinical-world-and-ledgers.jsonl"
        assert self.call("HospitalReviewObserver", "BeginTrace", str(self.trace_path.resolve())).lower() == "true"
        if self.arguments.medicine_batches:
            self.craft_primary_medicine()
        if self.arguments.food_batches:
            self.supply_actual_inn()
        self.begin_recording(self.stamp("actual-main-secondary-clinical-routes-and-recovery"))
        self.walk_to(60018)

        def loops():
            current = self.observe()
            saved = current["saved"]
            known = current.get("observedVisitHistory", []) + current.get("visits", [])
            completed = {v["visitId"]: v for v in known if v["visitId"] not in self.initial_patient_visits
                and v["visitId"] in saved["hospital"]["treatmentReceipts"] and v["recoveredHealth"] > 0}
            proofs = []
            for hero in targets:
                dispatch = saved["explore"]["dispatches"].get(str(hero))
                if not dispatch or dispatch["dispatchId"] == self.initial_patient_dispatches[str(hero)]:
                    continue
                for visit in completed.values():
                    if visit["heroId"] == hero and dispatch["phase"] in [1, 2, 3] \
                            and dispatch["startedTicks"] >= visit["endTicks"] and saved["healthPoints"][str(hero)] > 0:
                        proofs.append({"heroId": hero, "completedVisit": visit, "newDispatch": dispatch,
                            "actualHealth": saved["healthPoints"][str(hero)], "observedFrame": current["frame"]})
                        break
            self.save("current-declared-patient-real-clinical-progress", {"proofs": proofs,
                "snapshot": current, "declaredFields": self.arguments.declared_fields,
                "naturalHuntingInjuryClaimed": False, "wholeSystemAccepted": False})
            return proofs if {p["heroId"] for p in proofs} == set(targets) else None

        proofs = self.wait(loops, "both actual patients complete treatment and depart again", self.arguments.seconds)
        self.capture(self.stamp("actual-clinical-loop-end"))
        self.checkpoint("actual-declared-patients-real-clinical-loops-complete")
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.audit_clinical_trace(targets, proofs)
        self.console("actual-main-secondary-clinical-console")

    def audit_clinical_trace(self, targets, proofs):
        raw_rows = [json.loads(line) for line in self.trace_path.read_text(encoding="utf-8-sig").splitlines()]
        assert not any(row.get("samplerError") for row in raw_rows)
        assert all("saved" in row or row.get("present") is False for row in raw_rows), \
            "A non-startup observation lost its saved data; preserve the unknown gap."
        rows = [row for row in raw_rows if "saved" in row]
        self.save("clinical-explicit-absent-Home-preamble", {"rawRows": len(raw_rows),
            "liveSavedRows": len(rows), "absentRows": [index for index, row in enumerate(raw_rows)
                if "saved" not in row], "rawTraceRewritten": False})
        config = existing.ROOT / "client/Assets/Data/Jsons/Excels"
        levels = json.loads((config / "HomeBuildingLevelConfig.bytes").read_text(encoding="utf-8-sig"))["data"]
        goods = json.loads((config / "HomeBuildingGoodsConfig.bytes").read_text(encoding="utf-8-sig"))["data"]
        items = json.loads((config / "HomeBuildingItemConfig.bytes").read_text(encoding="utf-8-sig"))["data"]
        single = lambda value: struct.unpack("f", struct.pack("f", value))[0]
        payments = []
        completions = []
        for line, (before, after) in enumerate(zip(rows, rows[1:]), 2):
            a, b = before["saved"], after["saved"]
            paid = [v for hero, v in b["hospital"]["visits"].items() if v["paidGold"] > 0
                and v["visitId"] not in self.initial_patient_visits
                and (a["hospital"]["visits"].get(hero, {}).get("visitId") != v["visitId"]
                    or not a["hospital"]["visits"].get(hero, {}).get("paidGold"))]
            for visit in paid:
                hero = visit["heroId"]
                level_id = 60018 * 1000 + a["buildings"]["60018"]
                level = levels[str(level_id)]
                good = next(row for row in goods.values()
                    if row["LevelID"] == level_id and row["ProductID"] == visit["productId"])
                expected_price = round(single(single(good["ServiceBasePrice"])
                    * single(1 + single(level["PricePercent"] / 100))))
                expected_seconds = items[str(visit["productId"])]["UseSeconds"] - level["CutSeconds"]
                assert visit["paidGold"] == expected_price and visit["recoveryPercent"] == good["RecoveryPercent"]
                assert visit["endTicks"] - visit["startTicks"] == int(expected_seconds * 10000000)
                wallet_a = a["heroGold"] if hero == a["heroId"] else a["heroGoldById"][str(hero)]
                wallet_b = b["heroGold"] if hero == b["heroId"] else b["heroGoldById"][str(hero)]
                assert wallet_a - wallet_b == visit["paidGold"]
                payments.append({"line": line, "heroId": hero, "visit": visit,
                    "walletBefore": wallet_a, "walletAfter": wallet_b,
                    "sourceGood": good, "sourceLevel": level,
                    "independentPrice": expected_price, "independentServiceSeconds": expected_seconds})
            if paid:
                for product in {str(v["productId"]) for v in paid}:
                    crafted = b["hospital"]["crafts"].get(product, 0) - a["hospital"]["crafts"].get(product, 0)
                    assert b["items"].get(product, 0) == a["items"].get(product, 0) + crafted \
                        - sum(str(v["productId"]) == product for v in paid)
                collected = sum(n for receipt, n in b["hospital"]["collectionReceipts"].items()
                    if receipt not in a["hospital"]["collectionReceipts"])
                assert b["hospitalRevenue"] - a["hospitalRevenue"] + collected == sum(v["paidGold"] for v in paid)
            new = set(b["hospital"]["treatmentReceipts"]) - set(a["hospital"]["treatmentReceipts"])
            for visit in b["hospital"]["visits"].values():
                if visit["visitId"] not in new:
                    continue
                hero = str(visit["heroId"])
                maximum = next(row["maximum"] for row in before["explorationReview"]["heroes"]
                    if row["heroId"] == visit["heroId"])
                expected_recovery = min(maximum - a["healthPoints"][hero],
                    (maximum * visit["recoveryPercent"] + 99) // 100)
                assert visit["recoveredHealthUnit"] == 1 and after["utcTicks"] >= visit["endTicks"]
                assert b["healthPoints"][hero] - a["healthPoints"][hero] == visit["recoveredHealth"] == expected_recovery > 0
                completions.append({"line": line, "visit": visit,
                    "healthBefore": a["healthPoints"][hero], "healthAfter": b["healthPoints"][hero],
                    "actualMaximum": maximum, "independentRecovery": expected_recovery})
        assert set(targets) <= {p["heroId"] for p in payments}
        assert set(targets) <= {c["visit"]["heroId"] for c in completions}
        self.save("clinical-independent-economic-and-health-audit", {"payments": payments, "completions": completions,
            "actualNewDepartures": proofs, "passed": True, "declaredInputFields": self.arguments.declared_fields,
            "naturalHuntingInjuryClaimed": False, "worldPresentationAccepted": False, "wholeSystemAccepted": False})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, required=True, type=Path)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--purpose", choices=["development-observation", "independent-acceptance"], default="independent-acceptance")
    parser.add_argument("--recording-backend", choices=["window", "jpg"], default="window")
    parser.add_argument("--hero", type=int, default=143)
    parser.add_argument("--medicine-batches", type=int, default=0)
    parser.add_argument("--food-batches", type=int, default=0)
    parser.add_argument("--seconds", type=int, default=420)
    parser.add_argument("--declared-fields", nargs="*", default=[])
    parser.add_argument("--stop-request", type=Path)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    args.require_main_and_secondary = False
    args.require_hospital_loop = True
    args.select_area = None
    args.rules = []
    existing.ExploreReview = ClinicalReview
    existing.execute(args)


if __name__ == "__main__":
    main()
