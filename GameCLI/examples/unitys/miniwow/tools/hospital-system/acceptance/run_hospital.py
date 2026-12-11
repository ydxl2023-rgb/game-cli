"""Protected hospital replay using existing native pointers, capture and restoration.

Default is offline. Actual work requires the frozen candidate, fresh current-user
protection and M's exclusive Unity lease. No inventory, wallet, seed, ownership,
task receipt, service deadline or positive arrival is manufactured.
"""
import argparse
import hashlib
import json
from pathlib import Path
import sys
import time
import traceback

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools/growth-capability-batch/acceptance"))
from run_growth import GrowthReview, purchase_module


class HospitalReview(GrowthReview):
    def call(self, owner, member, *values):
        pending = getattr(self, "startup_trace_pending", None)
        if owner == "MiniwowSessionProbe" and member == "ClickStart" and pending is not None:
            assert super().call("HospitalReviewObserver", "BeginTrace", str(pending.resolve())).lower() == "true"
            self.startup_trace_pending = None
        return super().call(owner, member, *values)

    def parsed(self, member, *values):
        if member == "Navigation":
            return json.loads(self.call("HospitalReviewObserver", "Navigation", *values))
        return super().parsed(member, *values)

    def hospital(self, label=None):
        value = json.loads(self.call("HospitalReviewObserver", "Snapshot"))
        for visit in (value.get("observedVisitHistory") or []) + (value.get("visits") or []):
            self.observed_visits[visit["visitId"]] = visit
        with (self.output / "hospital-observations.jsonl").open("a", encoding="utf-8") as stream:
            stream.write(json.dumps(value, ensure_ascii=False) + "\n")
        if label:
            self.save(self.stamp(label), value)
        return value

    def checkpoint(self, label):
        preferences = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        path = self.output / (label + "-preferences.json")
        self.save(label + "-preferences", preferences)
        input_fields = getattr(self.arguments, "declared_fields", [])
        injury_fields = getattr(self, "injury_fields", ["recruit.health[" + str(self.arguments.hero) + "]"]) \
            if self.injury_installed else []
        self.save(label + "-checkpoint-origin", {"kind": "actual hospital replay with declared minimal injury"
            if self.injury_installed else self.arguments.input_kind,
            "sha256": hashlib.sha256(path.read_bytes()).hexdigest(), "sourceRun": str(self.output),
            "sourceInputKind": self.arguments.input_kind,
            "syntheticGameplayFields": list(dict.fromkeys(input_fields + injury_fields)),
            "naturalHuntingInjuryClaimed": False, "wholeSystemAccepted": False})
        self.hospital(label + "-state")

    def pointer_page(self, type_name, button_name):
        self.wait(lambda: any(button["name"] == button_name and button["active"]
            and button["interactable"] and button["ownsTopRaycast"]
            for page in self.page(type_name)["pages"] if page["active"]
            for button in page["buttons"]), "actual top-raycast readiness " + type_name + "/" + button_name, 30)
        value = json.loads(self.call("HospitalReviewObserver", "ClickPage", type_name, button_name))
        self.save(self.stamp("actual-pointer-" + type_name + "-" + button_name), value)
        assert value["pointer"]["accepted"], "Rejected real pointer; preserve it instead of repeating business."
        assert value["before"]["frame"] == value["after"]["frame"]
        return value

    def close_page(self, type_name):
        self.pointer_page(type_name, "CloseClick")
        self.wait(lambda: not any(row["active"] for row in self.page(type_name)["pages"]),
            "actual page close " + type_name, 20)

    def pointer_recipe(self, system, product_id, material=True):
        if system == "Hospital":
            for attempt in range(8):
                probe = json.loads(self.call("HospitalPointerReview", "Recipe", product_id, material))
                self.save(self.stamp("actual-native-recipe-visibility-" + str(product_id)), probe)
                if probe["active"] and probe["visible"]:
                    break
                assert self.call("HospitalPointerReview", "Scroll", "Materials" if material else "Products",
                    probe["direction"] > 0).lower() == "true"
                self.save(self.stamp("actual-recipe-list-pointer-drag"), self.wait(lambda: json.loads(
                    self.call("HospitalPointerReview", "ScrollResult")), "actual finite native list drag", 15))
            else:
                raise AssertionError("Bound hospital recipe remains clipped after bounded real native drags.")
        def ready():
            value = json.loads(self.call("HospitalReviewObserver", "Recipe", system, product_id, material))
            return value if value["active"] and value["interactable"] and value["ownsTopRaycast"] else None

        self.save(self.stamp("actual-recipe-hierarchy-" + system + "-" + str(product_id)),
            self.wait(ready, "actual bound recipe top raycast " + system + "/" + str(product_id), 30))
        value = json.loads(self.call("HospitalReviewObserver", "ClickRecipe", system, product_id, material))
        self.save(self.stamp("actual-recipe-pointer-" + system + "-" + str(product_id)), value)
        assert value["pointer"]["accepted"], "Rejected actual material pointer; inspect instead of blind retry."
        assert value["before"]["frame"] == value["after"]["frame"]
        return value

    def craft_primary_medicine(self):
        self.begin_recording(self.stamp("lawful-herb-to-medicine-real-pointers"))
        self.walk_to(60018)
        self.growth_pointer("UIHomeBuildingEntries", "EnterClick")
        self.wait_page("UIHospital")
        self.save(self.stamp("actual-hospital-native-list-geometry"),
            json.loads(self.call("MiniwowHospitalSystemSetup", "InspectLists")))
        self.save(self.stamp("actual-bound-hospital-recipes-before-crafting"),
            json.loads(self.call("HospitalReviewObserver", "Recipes")))
        for batch in range(self.arguments.medicine_batches):
            result = self.pointer_recipe("Hospital", 77101)
            before, after = result["before"]["saved"], result["after"]["saved"]
            assert after["items"].get("77001", 0) == before["items"].get("77001", 0) - 1
            assert after["items"].get("77101", 0) == before["items"].get("77101", 0) + 1
            assert after["hospital"]["crafts"].get("77101", 0) == before["hospital"]["crafts"].get("77101", 0) + 1
            assert after["heroGold"] == before["heroGold"] and after["heroGoldById"] == before["heroGoldById"]
            began = time.monotonic()
            self.wait(lambda: time.monotonic() >= began + 3.1,
                "post-commit original medicine production presentation", 8)
        self.close_page("UIHospital")
        self.end_recording()

    def supply_actual_inn(self):
        self.begin_recording(self.stamp("existing-lawful-fish-to-food-for-real-departure"))
        self.walk_to(60017)
        self.growth_pointer("UIHomeBuildingEntries", "HotelClick")
        self.wait_page("UIInn")
        for batch in range(self.arguments.food_batches):
            result = self.pointer_recipe("Inn", 77111)
            before, after = result["before"]["saved"], result["after"]["saved"]
            assert after["items"].get("77011", 0) == before["items"].get("77011", 0) - 1
            assert after["items"].get("77111", 0) == before["items"].get("77111", 0) + 1
            began = time.monotonic()
            self.wait(lambda: time.monotonic() >= began + 3.1,
                "existing post-commit inn production presentation", 8)
        self.close_page("UIInn")
        self.end_recording()

    def early_chain(self):
        self.install_exact_input()
        initial = self.hospital("actual-lawful-input-loaded")
        hero = self.arguments.hero
        assert hero != initial["saved"]["heroId"] and hero in initial["saved"]["recruit"]["heroes"]
        assert initial["saved"]["heroGoldById"][str(hero)] >= 50
        assert initial["saved"]["items"].get("77001", 0) >= self.arguments.medicine_batches
        assert initial["saved"]["items"].get("77011", 0) >= self.arguments.food_batches
        trace = self.output / "actual-hospital-world-frames.jsonl"
        assert self.call("HospitalReviewObserver", "BeginTrace", str(trace.resolve())).lower() == "true"
        self.craft_primary_medicine()
        self.supply_actual_inn()
        self.begin_recording(self.stamp("declared-nonprimary-injury-real-return-hospital-and-next-departure"))
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")

        def away():
            value = self.hospital()
            row = value["saved"]["explore"]["dispatches"].get(str(hero))
            return value if row and row["phase"] in [1, 2, 3] and row["stamina"] > 0 else None

        departed = self.wait(away, "nonprimary real departure after lawful existing inn service", 240)
        self.save("actual-nonprimary-before-declared-injury", departed)
        injury = json.loads(self.call("HospitalReviewObserver", "SetDeclaredHealth", hero, 50))
        self.save("minimal-declared-health-input", injury)
        expected = json.loads(json.dumps(injury["before"]))
        expected["recruit"]["health"][str(hero)] = 50
        assert expected == injury["after"], "Only the explicitly declared health input is permitted."
        self.injury_installed = True
        self.close_page("UIBattleEntry")
        before_wallet = injury["after"]["heroGoldById"][str(hero)]

        def finished():
            current = self.hospital()
            saved = current["saved"]
            receipts = set(saved["hospital"]["treatmentReceipts"])
            visits = [visit for key, visit in self.observed_visits.items()
                if visit["heroId"] == hero and key in receipts]
            if not visits:
                return None
            visit = max(visits, key=lambda row: row["startTicks"])
            dispatch = saved["explore"]["dispatches"].get(str(hero))
            complete = visit["phase"] == "Complete" and dispatch and dispatch["phase"] in [1, 2, 3]
            return {"state": current, "visit": visit} if complete else None

        result = self.wait(finished, "nonprimary actual wait/arrival/payment/deadline/discharge/next exploration", 330)
        visit = result["visit"]
        assert visit["paidGold"] > 0 and visit["recoveredHealth"] == 50 and visit["recoveryPercent"] == 100
        assert visit["startTicks"] > 0 and visit["endTicks"] >= visit["startTicks"]
        assert result["state"]["saved"]["recruit"]["health"][str(hero)] == 100
        assert result["state"]["saved"]["heroGoldById"][str(hero)] <= before_wallet - visit["paidGold"]
        self.save("early-real-nonprimary-chain-result", {"passed": True, "hero": hero,
            "actualVisit": visit, "finalState": result["state"], "naturalHuntingInjuryClaimed": False,
            "declaredInput": "only recruit.health[" + str(hero) + "]=50 after real departure",
            "wholeSystemAccepted": False, "trace": str(trace), "mediaReviewPending": True})
        self.checkpoint("early-nonprimary-hospital-chain-complete")
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.console("early-chain-current-console")

    def claim_task(self, task_id):
        self.wait(lambda: self.task(task_id)["status"] == "Completed",
            "actual task completion before hand claim " + str(task_id), 60)
        self.wait(lambda: self.plain()["tracked"] == task_id,
            "actual tracked task before hand claim " + str(task_id), 20)
        result = self.pointer_page("UIHome", "TaskClick")
        before, after = result["before"]["saved"], result["after"]["saved"]
        assert set(after["receipts"]) - set(before["receipts"]) == {task_id}
        self.wait(lambda: self.task(task_id)["status"] == "Claimed",
            "actual hand-claimed task " + str(task_id), 20)
        self.save(self.stamp("actual-task-" + str(task_id) + "-hand-claim"), result)
        return result

    def main_chain(self):
        self.install_exact_input()
        initial = self.hospital("actual-first-recruit-natural-checkpoint-loaded")
        saved = initial["saved"]
        assert saved["heroId"] == 125 and saved["healthPercent"] == 20
        assert saved["recruitmentAcknowledged"] and saved["items"]["70001"] == 19000
        assert not saved["buildings"] and saved["crafts"] == 0 and not saved["receipts"]
        assert self.task(60004)["status"] == "Claimed" and self.plain()["tracked"] == 60101
        trace = self.output / "actual-primary-natural-hospital-and-first-explore-frames.jsonl"
        assert self.call("HospitalReviewObserver", "BeginTrace", str(trace.resolve())).lower() == "true"
        self.begin_recording(self.stamp("primary-natural-repair-original-shop-material-and-crafting"))
        self.walk_to(60018)
        self.growth_pointer("UIHomeBuildingEntries", "RepairClick")
        repaired = self.wait(lambda: current if (current := self.hospital())["saved"]["buildings"].get("60018") == 1
            else None, "real hospital repair after original cost flight", 30)
        assert repaired["saved"]["items"]["70001"] == saved["items"]["70001"] - 280
        if any(page["active"] for page in self.page("UIHospital")["pages"]):
            self.close_page("UIHospital")
        self.claim_task(60101)
        self.growth_pointer("UIHomeBuildingEntries", "EnterClick")
        self.wait_page("UIHospital")
        shortage = self.pointer_recipe("Hospital", 77101)
        assert shortage["before"]["saved"]["items"] == shortage["after"]["saved"]["items"]
        assert shortage["before"]["saved"]["crafts"] == shortage["after"]["saved"]["crafts"]
        self.wait_page("UIHospitalMaterialBubble")
        self.page("UIHospitalMaterialBubble", "actual-zero-herb-original-material-bubble-and-source")
        self.capture("actual-zero-herb-original-material-bubble")
        source = json.loads(self.call("HospitalReviewObserver", "ClickMaterialBubbleSource"))
        self.save("actual-current-herb-source-native-pointer", source)
        assert source["pointer"]["accepted"]
        self.wait_page("UIShop")
        shop_before = self.hospital("before-actual-original-herb-offer6001")
        self.save("actual-herb-offer6001-pointer", {"accepted": self.call("MiniwowShopProbe", "ClickOffer", 6001)})
        self.wait_page("UIShopPurchase")
        purchase = self.pointer_page("UIShopPurchase", "ConfirmClick")
        before, after = purchase["before"]["saved"], purchase["after"]["saved"]
        offer = purchase_module.module.configuration("ShopGoods")["6001"]
        assert after["items"].get(str(offer["ItemID"]), 0) == before["items"].get(str(offer["ItemID"]), 0) + offer["Amount"]
        assert after["items"][str(offer["CurrencyID"])] == before["items"][str(offer["CurrencyID"])] - offer["Price"]
        assert before["heroGold"] == after["heroGold"] and before["heroGoldById"] == after["heroGoldById"]
        self.close_page("UIShop")
        self.claim_task(60102)
        self.walk_to(60018)
        self.growth_pointer("UIHomeBuildingEntries", "EnterClick")
        self.wait_page("UIHospital")
        legacy = self.output / "actual-paid-primary-legacy-preferences.json"
        assert self.call("HospitalReviewObserver", "ArmPaidLegacyCapture", str(legacy.resolve())).lower() == "true"
        self.pointer_recipe("Hospital", 77101)
        self.hospital("actual-primary-natural-medicine-committed")
        self.end_recording()
        self.begin_recording(self.stamp("primary-natural-wait-arrival-personal-paid-treatment-and-explore"))

        def recovered():
            value = self.hospital()
            visits = [visit for visit in value.get("visits") or [] if visit["heroId"] == 125
                and visit["visitId"] in value["saved"]["hospital"]["treatmentReceipts"]]
            return {"state": value, "visit": visits[0]} if visits and visits[0]["phase"] == "Complete" else None

        treatment = self.wait(recovered, "actual primary natural treatment and original discharge", 60)
        assert treatment["state"]["saved"]["healthPercent"] == 100
        assert treatment["visit"]["paidGold"] == 50 and treatment["visit"]["recoveredHealth"] == 80
        assert treatment["state"]["saved"]["heroGold"] == saved["heroGold"] - 50
        self.save("primary-natural-actual-paid-treatment", treatment)
        self.close_page("UIHospital")
        self.claim_task(60103)
        self.claim_task(60104)
        self.wait(lambda: self.hospital()["saved"]["explore"]["journeyId"] > 0,
            "actual first exploration intention after60104 hand claim", 30)
        completed = self.wait(lambda: value if (value := self.hospital())["saved"]["explore"]["phase"] == 5
            and value["saved"]["explore"]["counts"].get("4", 0) >= 1 else None,
            "actual first HerbPicking4 departure/event/return", 120)
        self.save("primary-natural-first-explore-complete", completed)
        self.claim_task(60105)
        self.checkpoint("primary-natural-hospital-through60105-hand-claim")
        self.save("primary-natural-scope-result", {"passed": True, "syntheticGameplayFields": [],
            "sourceScope": "byte-preserved actual first-recruit checkpoint continued by current native operations",
            "currentCandidateFreshOpeningClaimed": False, "primaryTreatment": treatment["visit"],
            "AdventureEventTimesParameter4": "original HerbPicking enum4; actual configured introductory journey",
            "wholeSystemAccepted": False, "trace": str(trace), "mediaReviewPending": True})
        self.end_recording()
        self.begin_recording(self.stamp("primary-natural-actual-hospital-income-collection"))
        before_collection = self.hospital("actual-hospital-income-before-reentry")
        assert before_collection["saved"]["hospitalRevenue"] == 50
        self.walk_to(60019)
        self.walk_to(60018)
        collected = self.wait(lambda: value if (value := self.hospital())["saved"]["hospitalRevenue"] == 0 else None,
            "actual range reentry/original coin flight/real hospital collection", 30)
        old, new = before_collection["saved"], collected["saved"]
        assert new["items"]["70001"] == old["items"]["70001"] + 50
        assert new["hospitalCollections"] == old["hospitalCollections"] + 1
        added = set(new["hospital"]["collectionReceipts"]) - set(old["hospital"]["collectionReceipts"])
        assert len(added) == 1
        receipt = next(iter(added))
        assert new["hospital"]["collectionReceipts"][receipt] == 50
        repeated = json.loads(self.call("HospitalReviewObserver", "RepeatActualCollection", receipt))
        assert not repeated["accepted"] and repeated["liveExactlyUnchanged"]
        self.save("actual-hospital-income-receipt-and-duplicate-result", {"before": before_collection,
            "after": collected, "duplicate": repeated, "passed": True, "wholeSystemAccepted": False})
        self.wait(lambda: not self.hospital()["world"].get("feedback"),
            "original independent collection amount finishes and releases", 15)
        self.end_recording()
        self.call("HospitalReviewObserver", "EndTrace")
        self.console("primary-natural-current-console")

    def chain(self):
        if self.arguments.mode == "hospital-main":
            self.main_chain()
        else:
            self.early_chain()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "protection", "observer", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    for name in ["manifest-sha", "input-sha", "input-origin", "unity-lease"]:
        parser.add_argument("--" + name, required=True)
    parser.add_argument("--mode", choices=["early", "main"], default="early")
    parser.add_argument("--hero", type=int, default=129)
    parser.add_argument("--medicine-batches", type=int, default=3)
    parser.add_argument("--food-batches", type=int, default=8)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    execute(args)


def execute(args, review_type=HospitalReview):
    release_pending = ROOT / "client/Library/GameCLI/HospitalSystem/acceptance/R-lease-return-pending.json"
    if args.execute and release_pending.exists():
        print(json.dumps({"notExecuted": True, "reason": "Parent requested the lease after the current natural run",
            "unityCalled": False, "wholeSystemAccepted": False}), flush=True)
        return
    assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha
    assert hashlib.sha256(args.input.read_bytes()).hexdigest() == args.input_sha
    candidate = purchase_module.module.check_manifest(args.manifest)
    if not args.execute:
        print(json.dumps({"offlineOnly": True, "candidate": candidate, "wholeSystemAccepted": False}))
        return
    assert args.unity_lease in ["R-exclusive-hospital-" + args.mode,
        "R-exclusive-final-hospital-acceptance", "R-exclusive-hospital-final"]
    target = json.loads((args.protection.parent / "full-native-namespace-stopped.json").read_text(encoding="utf-8"))
    assert purchase_module.module.namespace() == target, "Protect newer user changes before any replay."
    args.purchase_observer = args.observer
    args.growth_observer = args.observer
    args.inspector_observer = args.observer
    args.fresh = False
    args.resume_run = None
    args.mode = "hospital-" + args.mode
    args.stage = 201002
    args.speed = 2
    args.expected_win = "observe"
    args.input_kind = getattr(args, "input_kind", "byte-preserved-lawful-checkpoint-continued-by-real-operations")
    args.height = 1920
    args.safe_area = False
    args.record_video = False
    args.skip_restart = True
    review = review_type(args)
    review.staging_started = False
    review.injury_installed = False
    review.observed_visits = {}
    print(review.output, flush=True)
    archive = review.output / "hospital-independent-source-at-start"
    archive.mkdir()
    source_hashes = []
    for source in Path(__file__).resolve().parent.iterdir():
        if source.suffix in [".py", ".cs"]:
            (archive / source.name).write_bytes(source.read_bytes())
            source_hashes.append({"path": str(source), "sha256": hashlib.sha256(source.read_bytes()).hexdigest()})
    review.save("hospital-independent-source-hashes-at-start", source_hashes)
    review.save("hospital-execution-contract", {"candidate": candidate, "input": str(args.input),
        "inputSha256": args.input_sha, "inputOrigin": args.input_origin, "restorationSource": str(args.protection),
        "wholeSystemAccepted": False, "allowedSyntheticGameplayFields": getattr(args, "declared_fields",
            ["recruit.health[" + str(args.hero) + "]"] if args.mode == "hospital-early" else [])})
    try:
        review.start()
        review.load_observer()
        review.chain()
    except BaseException:
        review.save("original-hospital-run-failure", {"traceback": traceback.format_exc()})
        try:
            review.save("original-console-before-restoration", review.cli("console", "--type", "error", "--count", "100"))
            review.checkpoint("failure-state-preserved")
        except BaseException:
            review.save("failure-observation-tool-error", {"traceback": traceback.format_exc()})
        raise
    finally:
        if review.staging_started:
            try:
                review.load_observer()
                review.call("HospitalReviewObserver", "EndTrace")
                review.purchase("Stop")
            finally:
                review.end_recording()
                review.restore_latest()
        review.save("candidate-after", purchase_module.module.check_manifest(args.manifest))
        review.save("full-native-after", purchase_module.module.namespace())
        review.save("final-editor-status", review.cli("run", "status"))


if __name__ == "__main__":
    main()
