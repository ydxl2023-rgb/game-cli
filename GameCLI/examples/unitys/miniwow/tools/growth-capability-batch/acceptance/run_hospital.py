"""Real hospital upgrade and craft, followed by an explicitly declared wounded patient boundary.

No stock, currency, stage, receipt or hero ownership is granted. The patient boundary
changes only recovery/health/deadline after real medicine has been produced.
"""
import hashlib
import json
from run_growth import GrowthReview, main
from run_green import GreenReview


class HospitalReview(GrowthReview):
    def chain(self):
        # Start from this run's protected actual user at Login; no source fields have been staged yet.
        self.call("MiniwowSessionProbe", "ClickStart")
        self.wait(lambda: self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
            "actual protected user's Home", 60)
        original_user = self.growth("actual-protected-user-unmet-boss-input")
        assert 101004 not in original_user["passedStages"]
        self.begin_recording(self.stamp("actual-protected-user-unmet-boss-condition"))
        self.walk_to(60002)
        self.click("ForgeClick")
        self.wait_page("UIBlacksmith")
        condition = self.page("UIBlacksmith", "actual-unmet101004-player-condition-text")
        self.capture(self.stamp("actual-unmet101004-player-condition"))
        visible = [text["text"] for page in condition["pages"] for text in page["texts"]
            if text["active"] and text["name"] == "UpgradeRequirement"]
        self.save("actual-player-condition-description-review", {"visible": visible,
            "rawBossIdVisible": any("101004" in text for text in visible),
            "expectedOriginalNames": ["霍尔山", "4.林间岔路", "通关"],
            "productAcceptancePassed": False})
        self.close_pages()
        self.end_recording()
        self.return_login("actual current-user condition-only review finished")
        self.install_exact_input()
        self.begin_recording(self.stamp("actual-existing-inn-owner-open-and-close-without-purchase"))
        self.walk_to(60017)
        self.click("HotelClick")
        self.wait_page("UIInn")
        self.page("UIInn", "actual-inn-owner-before-normal-close")
        self.growth_pointer("UIInn", "CloseClick")
        self.wait(lambda: not any(page["active"] for page in self.page("UIInn")["pages"]),
            "actual specific inn owner closes", 30)
        self.growth("actual-existing-inn-after-normal-close")
        self.end_recording()
        GreenReview.buy_one_horn(self)
        self.begin_recording(self.stamp("actual-current-progress-paid-meal-and-next-exploration-cycle"))
        self.restore_primary_energy()
        self.growth_pointer("UIHome", "MapClick")
        self.wait_page("UIBattleEntry")
        cycle_before = self.growth("actual-new-meal-cycle-before-next-event")
        trace = self.output / "continuous-exploration-repeat-observations.jsonl"

        def cycle_observation():
            value = self.growth()
            with trace.open("a", encoding="utf-8") as stream:
                stream.write(json.dumps(value, ensure_ascii=False) + "\n")
            return value

        cycle_after = self.wait(lambda: value if sum((value := cycle_observation())["explore"]["counts"].values())
            > sum(cycle_before["explore"]["counts"].values()) else None,
            "current progress's actual paid next cycle commits an output", 90)
        self.save("actual-new-meal-cycle-first-event", cycle_after)
        self.growth_pointer("UIBattleEntry", "CloseClick")
        self.end_recording()
        initial = self.growth("actual-hospital-legal-source")
        assert initial["buildings"]["60018"] == 1 and initial["settlementLevel"] >= 2
        self.begin_recording(self.stamp("actual-hospital-level1-to2-and-real-medicine"))
        self.save("declared-existing-hospital-navigation-intent",
            json.loads(self.call("EquipmentPurchaseHospitalFixture", "NavigatePlayerThroughExistingOwner")))
        self.wait_page("UIHomeHospital")
        self.growth_pointer("UIHomeHospital", "CloseClick")
        self.growth_pointer("UIHomeHospitalEntry", "EnterClick")
        self.wait_page("UIHomeHospital")
        self.page("UIHomeHospital", "actual-level1-service-and-upgrade")
        pointer = self.growth_pointer("UIHomeHospital", "UpgradeClick")
        before, after = pointer["before"], pointer["after"]
        assert before["buildings"]["60018"] == 1 and after["buildings"]["60018"] == 2
        assert after["items"]["70001"] == before["items"]["70001"] - 280
        assert after["hospitalService"]["price"] == 52
        assert after["hospitalService"]["seconds"] == 4
        self.page("UIHomeHospital", "actual-level2-price52-duration4-feedback")
        self.capture(self.stamp("actual-hospital-upgrade-and-service-quote"))
        service = after["hospitalService"]
        product, material = str(service["productId"]), str(service["materialId"])
        if after["items"].get(product, 0) == 0:
            craft = self.growth_pointer("UIHomeHospital", "CraftClick")
            assert craft["after"]["items"].get(product, 0) == craft["before"]["items"].get(product, 0) + 1
            assert craft["after"]["items"][material] == craft["before"]["items"][material] - 1
            self.wait(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "CraftClick").lower()
                == "true", "actual hospital production presentation completes", 30)
        self.close_pages()
        primary = str(self.growth()["heroId"])
        self.wait(lambda: self.growth()["explore"]["dispatches"][primary]["phase"] in [0, "Home"],
            "actual explorer returns before the declared patient boundary", 120)
        self.checkpoint("actual-hospital-level2-and-legally-produced-medicine")
        self.end_recording()

        source = self.output / "actual-hospital-level2-and-legally-produced-medicine-natural-preferences.json"
        original = json.loads(source.read_text(encoding="utf-8"))
        fixture = dict(original)
        key = "home.homeentity.village"
        village = json.loads(fixture[key])
        previous = {name: village[name] for name in ["healthPercent", "recovery", "healingEndTicks"]}
        village.update(healthPercent=25, recovery=1, healingEndTicks=0)
        fixture[key] = json.dumps(village, ensure_ascii=False)
        target = self.output / "declared-wounded-traveling-patient-input.json"
        target.write_text(json.dumps(fixture, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        self.save("declared-patient-fixture-origin", {"source": str(source),
            "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(), "before": previous,
            "after": {"healthPercent": 25, "recovery": 1, "healingEndTicks": 0},
            "currencyStockReceiptsOwnershipAndTasksUnchanged": True,
            "naturalWoundingOrTreatmentRequestClaimed": False})
        baseline = village
        self.return_login("declared patient boundary after real upgrade and craft")
        self.arguments.input = target
        self.arguments.input_sha = hashlib.sha256(target.read_bytes()).hexdigest()
        self.arguments.input_kind = "declared-patient-boundary-no-resources-granted"
        self.arguments.input_origin = "See declared-patient-fixture-origin.json; only health/recovery/deadline changed."
        self.save("natural-hospital-input-provenance-retained", original)
        self.install_exact_input()
        self.begin_recording(self.stamp("declared-patient-real-walk-arrival-payment52-and-healing"))
        trace = self.output / "declared-hospital-service-real-observations.jsonl"

        def observed():
            value = self.growth()
            with trace.open("a", encoding="utf-8") as stream:
                stream.write(json.dumps(value, ensure_ascii=False) + "\n")
            return value

        completed = self.wait(lambda: value if (value := observed())["recovery"] in [3, "Complete"]
            else None, "actual declared patient navigation and four-second service complete", 90)
        assert completed["heroGold"] == baseline["heroGold"] - 52
        assert completed["items"].get(product, 0) == baseline["items"].get(product, 0) - 1
        assert completed["hospitalRevenue"] == baseline["hospitalRevenue"] + 52
        assert completed["healthPercent"] == 100
        self.page("UIHomeHospital", "actual-declared-patient-completed-level2-service")
        self.capture(self.stamp("actual-declared-patient-completed-service"))
        self.end_recording()
        self.close_pages()
        self.full_restart()
        self.load_observer()
        restarted = self.growth("actual-hospital-level2-service-after-full-restart")
        for name in ["buildings", "heroGold", "healthPercent", "recovery", "hospitalRevenue"]:
            assert restarted[name] == completed[name], name
        self.console("hospital-level2-and-service-original-play-console")
        self.save("hospital-scoped-result", {"upgradeAndMedicineFromUnmodifiedLegalSource": True,
            "level1To2Cost": 280, "actualServicePrice": 52, "actualServiceSeconds": 4,
            "declaredPatientBoundary": True, "naturalWoundingClaimed": False,
            "productAcceptancePassed": False})


if __name__ == "__main__":
    main(HospitalReview, "hospital-level2-service")
