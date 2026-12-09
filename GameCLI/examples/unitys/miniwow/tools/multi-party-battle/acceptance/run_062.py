"""Independent equipment capability checks; execute only after frozen Unity handoff.

Inputs explicitly stage forge prerequisites for S2. They never count as the final
natural player entrance, a passed parent chapter, or actual multiplayer combat.
"""
import argparse
import copy
import hashlib
import json
from pathlib import Path
import time
import traceback
from s2_runner import AcceptanceSession, check_manifest, read_json
from check_s2_transactions import rows, verify

ROOT = Path(__file__).resolve().parents[3]


def transaction_ledger(state):
    return {key: state["save"][key] for key in ["items", "blacksmith", "heroGold", "heroGoldById", "recruit",
                                              "passedStages", "receipts"]}


class EquipmentReview(AcceptanceSession):
    """Record real UI operations and independently check their actual durable results."""

    def __init__(self, arguments):
        super().__init__("062-" + arguments.mode, arguments.protection)
        self.arguments = arguments

    def state(self, label=None):
        value = json.loads(self.call("EquipmentReviewObserver", "Snapshot"))
        if label:
            self.save(label, value)
        return value

    def fixture(self, label, changes=None, legacy=False):
        if getattr(self, "fixture_started", False):
            previous_errors = self.cli("console", "--type", "error", "--count", "80")
            self.save(label + "-prior-business-console", previous_errors)
            assert previous_errors["totalCount"] == 0, "Prior business errors must not be cleared as a new setup baseline."
        if self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true":
            self.call("MiniwowSessionProbe", "Return")
            self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true", "Login")
        original = read_json(self.arguments.fixture)
        prepared = copy.deepcopy(original)
        village = json.loads(prepared["home.homeentity.village"])
        tasks = json.loads(prepared["task.taskcollectionentity.chapterid"])
        requirement = rows("BlacksmithSetting")[0]["RequiredTaskID"]
        receipt = next(row for row in tasks["tasks"] if row["id"] == requirement)
        receipt["status"] = 2
        receipt["progress"] = 1
        village["buildings"]["60002"] = 1
        village["heroGold"] = 113
        village["heroGoldById"] = {"129": 226, "133": 17, "139": 19}
        village["blacksmith"] = {"nextId": 1, "shelf": [], "equipped": {}, "forged": {}, "sold": {}, "revenue": 0}
        village["items"]["76001"] = 36
        village["items"]["76002"] = 15
        village["items"]["70001"] = 201
        if changes:
            changes(village)
        if legacy:
            village.pop("heroGoldById", None)
        prepared["home.homeentity.village"] = json.dumps(village, ensure_ascii=False)
        prepared["task.taskcollectionentity.chapterid"] = json.dumps(tasks, ensure_ascii=False)
        target = self.output / (label + "-input.json")
        target.write_text(json.dumps(prepared, ensure_ascii=False, indent=2), encoding="utf8")
        self.save(label + "-origin", {"source": str(self.arguments.fixture),
            "sourceSha256": hashlib.sha256(self.arguments.fixture.read_bytes()).hexdigest(),
            "syntheticGate": requirement, "syntheticBuildingLevel": 1, "boundaryMaterialAndWalletInputs": True,
            "scope": "S2 isolated forge capability only; never final natural I01 or parent-chapter evidence"})
        self.call("MiniwowPrebattleProbe", "RestoreUser", str(target))
        self.full_restart()
        self.call("System.Reflection.Assembly", "LoadFrom", str(self.arguments.observer.resolve()))
        observed = self.state(label + "-actual-installed")
        assert observed["save"]["items"] == village["items"], "Input was not installed; do not test cached Home state."
        assert observed["save"]["blacksmith"] == village["blacksmith"]
        assert observed["available"]
        if not legacy:
            assert observed["save"]["heroGoldById"] == village["heroGoldById"]
        setup_errors = self.cli("console", "--type", "error", "--count", "80")
        self.save(label + "-setup-console-before-baseline", setup_errors)
        if setup_errors["totalCount"]:
            known = "Release of invalid GC handle. The handle is from a previous domain. The release operation is skipped."
            assert setup_errors["totalCount"] == setup_errors["returnedCount"]
            assert all(row["message"].strip() == known and not row.get("stackTrace")
                for row in setup_errors["entries"]), "Unexpected setup error requires investigation before business."
            self.save(label + "-setup-baseline-explanation", {
                "scope": "Only preserved native previous-domain messages before first forge opening are cleared to establish a business baseline.",
                "causeProven": False, "businessErrorsNeverCleared": True})
            self.call("MiniwowUiAdaptationProbe", "ClearConsole")
        baseline = self.cli("console", "--type", "error", "--count", "80")
        self.save(label + "-business-console-baseline", baseline)
        assert baseline["totalCount"] == 0
        self.fixture_started = True
        # Explicit fixture opening, no claim that this is a natural-world pointer.
        self.save(label + "-open-boundary", json.loads(self.call("EquipmentReviewObserver", "OpenAtBoundary")))
        self.wait(lambda: self.state()["pages"] == 1, "actual forge page", 30)
        return self.state(label + "-page-open")

    def capture_attributes(self, label):
        result = {hero: json.loads(self.call("MiniwowEquipmentProbe", "CaptureAttributes", hero))
                  for hero in [125, 129, 133]}
        for hero, value in result.items():
            definition = next(row for row in rows("BlacksmithHero") if row["ID"] == hero)
            attributes = value["attributes"]
            assert attributes["heroId"] == hero
            for output, field in [("baseAttack", "BaseAttack"), ("baseHealth", "BaseHealth"), ("baseArmor", "BaseArmor")]:
                assert attributes[output] == definition[field]
        self.save(label, result)
        return result

    def select_recipe(self, recipe):
        self.click("RecipesClick")
        assert self.call("MiniwowBlacksmithProbe", "ClickEntry", recipe, False).lower() == "true"
        self.wait(lambda: self.state()["confirmations"] == 1, "actual material confirmation", 20)

    def forge(self, recipe, label):
        self.select_recipe(recipe)
        before = self.state(label + "-before")
        self.click("ConfirmClick")
        after = self.state(label + "-after")
        verify(before["save"], after["save"], "forge", recipe, 125, 1)
        new = {item["id"] for item in after["save"]["blacksmith"]["shelf"]}
        old = {item["id"] for item in before["save"]["blacksmith"]["shelf"]}
        return next(iter(new - old))

    def buyer(self, hero):
        self.click("HeroClick")
        self.wait(lambda: any(row["heroId"] == hero for row in self.state()["rows"]), "real buyer row", 20)
        self.save("buyer-row-" + str(hero) + "-" + str(time.monotonic_ns()), self.state())
        assert self.call("MiniwowEquipmentProbe", "ClickHeroEntry", hero).lower() == "true"
        assert self.state()["selectedHero"] == hero

    def trade(self, hero, identity, recipe, label):
        self.buyer(hero)
        assert self.call("MiniwowBlacksmithProbe", "ClickEntry", identity, True).lower() == "true"
        self.wait(lambda: self.state()["confirmations"] == 1, "real trade confirmation", 20)
        before = self.state(label + "-before")
        self.click("ConfirmClick")
        after = self.state(label + "-after")
        verify(before["save"], after["save"], "trade", recipe, hero, 1)
        return after

    def economy(self):
        self.fixture("two-buyers")
        empty = self.capture_attributes("before-equipment-attributes")
        self.select_recipe(110001)
        before_cancel = self.state("before-material-cancel")
        self.click("CancelClick")
        assert transaction_ledger(before_cancel) == transaction_ledger(self.state("after-material-cancel"))
        tank = self.forge(110001, "forge-tank")
        first = self.forge(110002, "forge-captain-first")
        replacement = self.forge(110002, "forge-captain-replacement")
        forged = self.state("after-all-forges")
        self.call("EquipmentReviewObserver", "RetryAction", "Forge")
        assert transaction_ledger(forged) == transaction_ledger(self.state("duplicate-forge"))
        self.trade(125, tank, 110001, "trade-tank")
        captain = self.trade(129, first, 110002, "trade-captain")
        self.call("EquipmentReviewObserver", "RetryAction", "Sell")
        assert transaction_ledger(captain) == transaction_ledger(self.state("duplicate-sale"))
        before_replacement = self.capture_attributes("two-equipped-attributes")
        replaced = self.trade(129, replacement, 110002, "replace-captain")
        output = self.capture_attributes("after-replacement-attributes")
        assert output[125]["attributes"]["equipmentIds"] == [tank]
        assert output[129]["attributes"]["equipmentIds"] == [replacement]
        assert before_replacement[129]["attributes"]["equipmentIds"] == [first]
        assert output[133]["attributes"] == empty[133]["attributes"]
        for hero, recipe in [(125, 110001), (129, 110002)]:
            definition = next(row for row in rows("BlacksmithRecipe") if row["ID"] == recipe)
            assert output[hero]["equippedHeroes"] == 2
            assert output[hero]["equippedPieces"] == 1
            assert output[hero]["equippedSlots"] == [definition["Slot"]] == [1]
            for field in ["Attack", "Health", "Armor"]:
                assert output[hero]["attributes"]["equipment" + field] == definition[field]
        assert replaced["save"]["heroGold"] == 0 and replaced["save"]["heroGoldById"]["129"] == 0
        assert replaced["save"]["blacksmith"]["revenue"] == 339
        self.click("HeroClick")
        buyers = self.state("two-buyers-post-trade-equipment-presentation")
        for row in buyers["rows"]:
            if row["heroId"] in [125, 129]:
                assert row["equipmentTier"]["text"] == "10级"
        self.capture("two-buyers-actual-result")
        self.click("CloseClick")
        self.full_restart()
        self.call("System.Reflection.Assembly", "LoadFrom", str(self.arguments.observer.resolve()))
        restored = self.state("post-trade-full-restart")
        assert transaction_ledger(restored) == transaction_ledger(replaced)
        self.save("economy-result", {"passed": True, "equipmentIds": [tank, first, replacement],
            "differentOwnersSameWeaponSlot": True, "sameHeroMultipleParts": "not-applicable: source first five recipes all Weapon",
            "scope": "actual UI transactions and attribute-provider contract; final battle consumption separately required"})

    def boundaries(self):
        def material_short(saved):
            saved["items"]["76001"] = 11
        self.fixture("missing-one-material", material_short)
        self.select_recipe(110001)
        before = self.state("missing-one-material-before")
        self.click("ConfirmClick")
        assert transaction_ledger(before) == transaction_ledger(self.state("missing-one-material-after"))
        self.capture("missing-one-material-feedback")
        self.click("CancelClick")

        def stock(saved, recipe, gold):
            saved["heroGold"] = gold
            saved["blacksmith"]["shelf"] = [{"id": 101, "recipeId": recipe}]
            saved["blacksmith"]["nextId"] = 102
        for label, recipe, gold in [("poor-buyer", 110001, 112), ("wrong-profession", 110002, 113)]:
            self.fixture(label, lambda saved: stock(saved, recipe, gold))
            self.buyer(125)
            assert self.call("MiniwowBlacksmithProbe", "ClickEntry", 101, True).lower() == "true"
            self.wait(lambda: self.state()["confirmations"] == 1, "actual rejected trade confirmation", 20)
            before = self.state(label + "-before")
            self.click("ConfirmClick")
            assert transaction_ledger(before) == transaction_ledger(self.state(label + "-after"))
            self.capture(label + "-feedback")
            self.click("CancelClick")
            before = self.state(label + "-before-invalid-buyer")
            self.call("EquipmentReviewObserver", "SelectUnownedBuyer", 999999)
            rejected = self.state(label + "-after-invalid-buyer")
            assert rejected["selectedHero"] == before["selectedHero"]
            assert transaction_ledger(before) == transaction_ledger(rejected)

        self.fixture("cancel-trade", lambda saved: stock(saved, 110001, 113))
        self.buyer(125)
        assert self.call("MiniwowBlacksmithProbe", "ClickEntry", 101, True).lower() == "true"
        self.wait(lambda: self.state()["confirmations"] == 1, "trade cancellation input", 20)
        before = self.state("before-trade-cancel")
        self.click("CancelClick")
        after = self.state("after-trade-cancel")
        assert transaction_ledger(before) == transaction_ledger(after)
        self.click("CloseClick")
        assert self.observe()["input"]
        self.save("boundary-result", {"passed": True, "branches": ["material", "currency", "profession", "ownership", "cancel"]})

    def legacy(self):
        def old_equipment(saved):
            saved["blacksmith"]["equipped"] = {"125": {"id": 991, "recipeId": 110001}}
            saved["blacksmith"]["nextId"] = 992
        initial = self.fixture("legacy-missing-wallet-map", old_equipment, legacy=True)
        assert initial["save"]["blacksmith"]["equipped"]["125"] == {"id": 991, "recipeId": 110001}
        assert initial["save"]["heroGold"] == 113
        for hero in [129, 133, 139]:
            definition = next(row for row in rows("RecruitHero") if row["ID"] == hero)
            assert initial["save"]["heroGoldById"][str(hero)] == definition["InitialGold"]
        self.capture_attributes("legacy-owned-equipment-attributes")
        self.click("CloseClick")
        self.full_restart()
        self.call("System.Reflection.Assembly", "LoadFrom", str(self.arguments.observer.resolve()))
        restored = self.state("legacy-second-start")
        assert transaction_ledger(restored) == transaction_ledger(initial)
        assert {row["ID"] for row in rows("BlacksmithRecipe")} >= {110001, 110002, 110003, 110004, 110005}
        self.save("legacy-result", {"passed": True, "oldInstancePreserved": 991, "walletMigrationRepeated": False})

    def ui(self):
        def equipped_input(saved):
            saved["blacksmith"]["equipped"] = {"125": {"id": 991, "recipeId": 110001},
                "129": {"id": 992, "recipeId": 110002}}
            saved["blacksmith"]["nextId"] = 993
        self.fixture("ui-source", equipped_input if self.arguments.equipped_ui else None)
        baseline = transaction_ledger(self.state())
        checks = []
        for height, safe in [(1920, False), (1920, True), (2160, False), (2340, False), (2400, False), (2400, True)]:
            label = str(height) + ("-safe" if safe else "-full")
            self.call("MiniwowHomeProbe", "SetResolution", 1080, height)
            self.call("EquipmentReviewObserver", "ApplySafeArea", safe)
            self.click("HeroClick")
            def ready():
                value = self.state()
                if value["width"] != 1080 or value["height"] != height:
                    return None
                wanted = [row for row in value["rows"] if row["heroId"] in [125, 129]]
                if len(wanted) == 2 and all(any(button["hitOwnsCenter"] for button in row["buttons"]) for row in wanted):
                    return value
                return None
            value = self.wait(ready, "real buyer geometry " + label, 25)
            self.save(label + "-buyer-geometry", value)
            for row in value["rows"]:
                if row["heroId"] not in [125, 129]:
                    continue
                button = next(button for button in row["buttons"] if button["hitOwnsCenter"])
                assert button["minimum"][0] >= -1 and button["maximum"][0] <= 1081
                assert button["minimum"][1] >= (64 if safe else 0) - 1
                assert button["maximum"][1] <= height - (96 if safe else 0) + 1
                if self.arguments.equipped_ui:
                    tier = row["equipmentTier"]
                    assert tier and tier["text"] == "10级"
                    assert tier["backgroundGuid"] == "ab3395ea95ec16c4caaa93983f889482"
                    assert tier["backgroundIsFirstSibling"]
                    assert tier["fontSize"] == 22 and tier["fontStyle"] == "Bold"
                    assert tier["alignment"] == "MiddleCenter" and tier["charactersVisible"] == 3
                    assert tier["groupScale"] == [.75, .75]
                    assert tier["group"]["size"] == [69, 42] and tier["label"]["size"] == [69, 37]
                    assert tier["preferredWidth"] <= 69 and tier["preferredHeight"] <= 37
                    assert tier["minimum"][0] >= 0 and tier["maximum"][0] <= 1080
                    assert tier["minimum"][1] >= (64 if safe else 0)
                    assert tier["maximum"][1] <= height - (96 if safe else 0)
            if height in [1920, 2400]:
                self.capture(label + "-buyers")
                assert self.call("MiniwowEquipmentProbe", "ClickHeroEntry", 129).lower() == "true"
                assert self.state()["selectedHero"] == 129
                self.click("CloseClick")
                assert self.observe()["input"]
                self.call("EquipmentReviewObserver", "OpenAtBoundary")
                self.wait(lambda: self.state()["pages"] == 1, "reopened actual forge", 25)
            assert transaction_ledger(self.state()) == baseline
            checks.append({"height": height, "safe": safe, "geometry": True,
                           "actualBuyerClickAndReturn": height in [1920, 2400]})
        self.call("EquipmentReviewObserver", "ApplySafeArea", False)
        self.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
        self.click("CloseClick")
        closed = self.state("after-ui-close")
        assert closed["pages"] == 0 and closed["confirmations"] == 0 and not closed["rows"]
        assert self.observe()["input"]
        self.save("ui-result", {"passed": True, "checks": checks, "visualReviewRequired": True})

    def lifecycle(self):
        def equipped_input(saved):
            saved["blacksmith"]["equipped"] = {"125": {"id": 991, "recipeId": 110001},
                "129": {"id": 992, "recipeId": 110002}}
            saved["blacksmith"]["nextId"] = 993
        self.fixture("lifecycle-source", equipped_input)
        self.click("HeroClick")
        initial = self.state("lifecycle-initial-buyers")
        self.capture("lifecycle-actual-equipped-buyers")
        identities = {row["heroId"]: row["instance"] for row in initial["rows"]}
        assert len(identities) == len(initial["rows"]) == 4
        for index in range(3):
            self.click("ShelfClick")
            self.click("RecipesClick")
            self.click("HeroClick")
            current = self.state("lifecycle-refreshed-buyers-" + str(index))
            assert {row["heroId"]: row["instance"] for row in current["rows"]} == identities
        self.select_recipe(110001)
        before = self.state("lifecycle-modal-before")
        # A real foreground raycast must reject the covered underlying tab.
        result = self.call("MiniwowChapterProbe", "ClickButton", "HeroClick")
        assert result.lower() == "false"
        assert transaction_ledger(self.state("lifecycle-modal-after")) == transaction_ledger(before)
        self.click("ConfirmClick")
        committed = self.state("lifecycle-committed-during-presentation")
        verify(before["save"], committed["save"], "forge", 110001, 125, 1)
        presentation = json.loads(self.call("MiniwowBlacksmithProbe", "Snapshot"))
        self.save("lifecycle-post-commit-presentation", presentation)
        assert any(row["text"] == "打造中…" for row in presentation["texts"]), presentation["texts"]
        self.wait(lambda: any(row["text"] == "打造完成，装备已放入货架"
            for row in json.loads(self.call("MiniwowBlacksmithProbe", "Snapshot"))["texts"]),
            "natural one-second forge presentation", 5)
        after = self.state("lifecycle-after-natural-duration")
        assert transaction_ledger(after) == transaction_ledger(committed)
        self.capture("lifecycle-natural-production-ended")
        # Close a second production in flight; its presentation owns no equipment award.
        self.select_recipe(110001)
        before_second = self.state("lifecycle-second-before")
        self.click("ConfirmClick")
        second = self.state("lifecycle-second-committed")
        verify(before_second["save"], second["save"], "forge", 110001, 125, 1)
        self.click("CloseClick")
        closed = self.state("lifecycle-production-closed")
        assert closed["pages"] == 0 and closed["confirmations"] == 0 and not closed["rows"]
        time.sleep(1.2)
        assert transaction_ledger(self.state()) == transaction_ledger(second)
        self.call("EquipmentReviewObserver", "OpenAtBoundary")
        self.wait(lambda: self.state()["pages"] == 1, "forge reopen after production cancellation", 20)
        self.click("HeroClick")
        reopened = self.state("lifecycle-reopened-buyers")
        assert len(reopened["rows"]) == 4
        assert all(row["instance"] not in identities.values() for row in reopened["rows"])
        assert transaction_ledger(reopened) == transaction_ledger(second)
        self.capture("lifecycle-reopened-buyers")
        self.click("CloseClick")
        assert self.observe()["input"]
        self.save("lifecycle-result", {"passed": True, "stableRowsAcrossRefresh": True,
            "modalDidNotPassThrough": True, "postCommitNaturalDuration": True,
            "closeDuringProductionNoAward": True, "reopenedSingleOwnedRows": True})


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for key in ["manifest", "fixture", "protection", "observer"]:
        parser.add_argument("--" + key, type=Path, required=True)
    parser.add_argument("--mode", choices=["economy", "boundaries", "legacy", "ui", "lifecycle", "all"], default="economy")
    parser.add_argument("--run", action="store_true")
    parser.add_argument("--equipped-ui", action="store_true")
    arguments = parser.parse_args()
    if not arguments.run:
        print(json.dumps({"prepared": True, "unityOperated": False, "scope": "offline; no case passed"}))
        raise SystemExit(0)
    candidate = check_manifest(arguments.manifest)
    session = EquipmentReview(arguments)
    print(session.output, flush=True)
    try:
        session.save("candidate-before", candidate)
        session.save("console-prior-session", session.cli("console", "--type", "error", "--count", "80"))
        session.start()
        session.save("console-new-play-before-fixture", session.cli("console", "--type", "error", "--count", "80"))
        for mode in (["economy", "boundaries", "legacy", "ui", "lifecycle"] if arguments.mode == "all" else [arguments.mode]):
            getattr(session, mode)()
        errors = session.cli("console", "--type", "error", "--count", "80")
        session.save("console", errors)
        assert errors["totalCount"] == 0
    except Exception:
        session.save("failure", {"traceback": traceback.format_exc()})
        try:
            session.state("failure-state")
            session.capture("failure")
        except Exception:
            pass
        raise
    finally:
        session.finish()
        session.save("console-after-stop", session.cli("console", "--type", "error", "--count", "80"))
        session.save("candidate-after", check_manifest(arguments.manifest))
        session.save("s0-user-restored", __import__("protect").verify(session.original_protection))
    session.save("scoped-result", {"passed": True,
        "scope": "economy/provider checks only; full E01-E06 and U1-U6 require boundary and visual review"})
