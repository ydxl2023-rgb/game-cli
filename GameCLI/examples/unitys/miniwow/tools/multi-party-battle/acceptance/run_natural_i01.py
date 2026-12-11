"""Natural current-candidate route without position/progress/ownership fixtures.

This first slice executes ordinary pointer navigation, real normal recruitment,
real immediate139 deployment and101002 full victory/return/restart/60329 claim.
No material grant or claimed flag is injected. A partial slice is never I01 pass.
"""
import argparse
import hashlib
import json
import math
from pathlib import Path
import time
import traceback
from run_party_review import PartySession
from s2_runner import ROOT, check_manifest, open_recruit, assert_draw, reveal_and_acknowledge
from check_s2_transactions import rows, verify


class NaturalSession(PartySession):
    def checkpoint(self, label):
        preferences = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        self.save(label + "-natural-preferences", preferences)
        path = self.output / (label + "-natural-preferences.json")
        self.save(label + "-checkpoint-origin", {
            "kind": "unmodified preferences captured from this candidate's real player operations",
            "sha256": hashlib.sha256(path.read_bytes()).hexdigest(), "sourceRun": str(self.output),
            "syntheticGameplayFields": [], "finalI01Claimed": False})
        self.state(label + "-state")

    def walk_to(self, resident):
        stuck = 0
        for step in range(100):
            value = self.parsed("Navigation", resident)
            self.save("walk-" + str(resident) + "-" + str(step), value)
            player, target = value["player"], value["target"]
            distance = math.hypot(target[0] - player[0], target[2] - player[2])
            if distance < .65:
                self.capture("natural-arrival-" + str(resident))
                return
            assert value["input"] and value["freePointers"] and value["route"]
            corner = next((point for point in value["route"]
                if math.hypot(point[0] - player[0], point[2] - player[2]) > .6), target)
            dx, dz = corner[0] - player[0], corner[2] - player[2]
            length = math.hypot(dx, dz)
            right, forward = value["right"], value["forward"]
            ix = (dx * right[0] + dz * right[2]) / value["horizontalScale"]
            iy = dx * forward[0] + dz * forward[2]
            intensity = math.hypot(ix, iy)
            origin = value["freePointers"][0]
            seconds = min(.7, max(.1, length / value["moveSpeed"] * .7))
            assert self.call("PartyReviewObserver", "BeginWalkPointer", origin[0], origin[1],
                ix / intensity * 150, iy / intensity * 150, seconds).lower() == "true"
            result = self.wait(lambda: self.parsed("WalkPointerResult"), "finite ordinary pointer release", 15)
            self.save("walk-" + str(resident) + "-" + str(step) + "-pointer", result)
            movement = math.hypot(result["after"][0] - result["before"][0], result["after"][2] - result["before"][2])
            stuck = stuck + 1 if movement < .02 else 0
            assert stuck < 4, "Actual normal pointer navigation stopped; do not teleport or fake arrival."
        raise RuntimeError("Native pointer walk did not reach the original resident.")

    def recruit_naturally(self):
        self.walk_to(60004)
        self.save("natural-horn-raycast", json.loads(self.call("MiniwowFacilityProbe", "InspectButton", "HornClick")))
        open_recruit(self, ["HornClick"])
        before = self.state("natural-before-normal-draw")
        self.capture("natural-normal-draw-input")
        self.click("DrawClick")
        after = self.state("natural-normal-draw-committed")
        self.save("natural-normal-draw-independent-economy", assert_draw(before, after))
        reveal_and_acknowledge(self, "natural-I01")
        self.click("CloseClick")
        self.wait(lambda: self.state()["input"], "natural recruitment return", 20)
        self.checkpoint("after-real-normal-recruitment")

    def deploy_naturally(self):
        self.open_deployment()
        value = self.deployment("natural-before139-membership")
        ids = {row["ownedHeroId"] for row in value["projectedDeployment"]["slots"]}
        assert 139 not in ids and any(row["heroId"] == 139 and row["eligible"] for row in value["owned"])
        # The actual draw can add a fifth owned card, putting139 below the fold.
        # Use its real profession filter, then prove the visible cell owns139.
        self.click("MageClick")
        self.wait(lambda: any(row["heroId"] == 139 and row["indexOwnsIdentity"]
            and row["button"]["hitOwnsCenter"] for row in self.deployment()["visibleCards"]),
            "actual filtered139 card owns its raycast", 20)
        delivery = self.parsed("ClickDeploymentHero", 139)
        self.save("natural139-real-pointer", delivery)
        assert delivery["pointer"]["accepted"]
        value = self.deployment("natural139-immediate-membership")
        assert len(value["savedDeployment"]["slots"]) == 4
        assert [sum(row["lane"] == lane for row in value["savedDeployment"]["slots"]) for lane in [1, 2, 3]] == [2, 1, 1]
        self.capture("natural-four-deployed")
        self.click("CloseClick")
        self.checkpoint("after-real139-deployment")

    def first_victory_and_claim(self):
        self.arguments.stage = 101002
        self.arguments.speed = 2
        self.arguments.expected_win = "yes"
        self.battle()
        before = self.state("natural-before60329-claim")
        task = next(row for row in before["tasks"] if row["id"] == 60329)
        assert task["status"] == "Completed", task
        self.click("TaskClick")
        def claimed():
            value = self.state()
            return value if any(row["id"] == 60329 and row["status"] == "Claimed"
                for row in value["tasks"]) else None
        after = self.wait(claimed, "real completed60329 reward claim", 20)
        self.save("natural-after60329-real-claim", after)
        assert after["save"]["items"]["70001"] == before["save"]["items"]["70001"] + 800
        assert after["save"]["items"].get("83008", 0) == before["save"]["items"].get("83008", 0) + 3
        assert all(row["status"] != "Claimed" for row in after["tasks"] if row["id"] in [60321, 60325])
        self.observe_task_rewards("60329", {70001, 83008})
        self.checkpoint("after-first-victory-and-real60329-claim")
        self.save("natural-prefix-result", {"passedPrefix": True, "syntheticGameplayFields": [],
            "finalNaturalI01Passed": False,
            "scope": "real normal recruitment -> real1392/1/1 -> actual101002 first victory -> return/full restart -> real60329 claim; legal material/equipment/final repeat battle still required"})

    def observe_task_rewards(self, label, expected_ids):
        samples = []
        for index in range(6):
            value = self.parsed("TaskRewardPresentation")
            self.save(label + "-natural-reward-presentation-" + str(index), value)
            samples.extend(value)
            if index == 0:
                self.capture(label + "-real-reward-presentation")
            time.sleep(.15)
        bindings = {row["id"]: row for page in samples for row in page["bindings"]}
        assert all(item in bindings and bindings[item]["source"] and bindings[item]["guid"]
                   for item in expected_ids), (expected_ids, bindings)
        actual_sources = {image["source"] for page in samples for instance in page["instances"]
                          for image in instance["images"]}
        assert all(bindings[item]["source"] in actual_sources for item in expected_ids)
        assert all(instance["ownedByRoot"] for page in samples for instance in page["instances"])
        def naturally_empty():
            value = self.parsed("TaskRewardPresentation")
            return value if all(not page["playing"] and not page["pending"]
                                and not page["instances"] for page in value) else None
        self.save(label + "-natural-reward-cleaned", self.wait(naturally_empty,
            "owned reward animation naturally completes", 15))
        errors = self.cli("console", "--type", "error", "--count", "80")
        self.save(label + "-console-after-real-claim", errors)
        assert errors["totalCount"] == 0

    def equipment_state(self, label=None):
        value = json.loads(self.call("EquipmentReviewObserver", "Snapshot"))
        if label:
            self.save(label, value)
        return value

    def buy_copper_naturally(self):
        self.walk_to(60019)
        self.save("natural-merchant-raycast", json.loads(self.call("MiniwowFacilityProbe", "InspectButton", "MerchantClick")))
        self.click("MerchantClick")
        self.wait(lambda: self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", "MaterialClick").lower() == "true",
                  "actual merchant page", 25)
        before = self.state("natural-before-copper-purchase")
        assert self.call("MiniwowShopProbe", "ClickOffer", 6011).lower() == "true"
        for _ in range(23):
            self.click("PlusClick")
        pending = json.loads(self.call("MiniwowShopProbe", "Snapshot"))
        self.save("natural-copper-quantity", pending)
        assert pending["selected"] == 6011 and pending["quantity"] == 24
        self.click("ConfirmClick")
        after = self.state("natural-after-copper-purchase")
        offer = next(row for row in rows("ShopGoods") if row["ID"] == 6011)
        for item in set(before["save"]["items"]) | set(after["save"]["items"]):
            expected = 24 * offer["Amount"] if item == str(offer["ItemID"]) else -24 * offer["Price"] if item == str(offer["CurrencyID"]) else 0
            assert after["save"]["items"].get(item, 0) == before["save"]["items"].get(item, 0) + expected
        for field in ["heroGold", "heroGoldById", "blacksmith", "deployment"]:
            assert before["save"].get(field) == after["save"].get(field), field
        self.click("CloseClick")
        self.wait(lambda: self.state()["input"], "natural merchant return", 20)

    def repair_and_claim_materials(self):
        self.walk_to(60002)
        self.save("natural-forge-raycast", json.loads(self.call("MiniwowFacilityProbe", "InspectButton", "ForgeClick")))
        self.click("ForgeClick")
        self.wait(lambda: self.equipment_state()["pages"] == 1, "actual legal forge page", 25)
        before = self.state("natural-before-forge-repair")
        assert before["save"]["buildings"].get("60002", 0) == 0
        assert not any(row["id"] == 10010 for row in before["tasks"])
        self.click("RepairClick")
        after = self.wait(lambda: value if (value := self.state())["save"]["buildings"].get("60002", 0) == 1
            and any(row["id"] == 10010 and row["status"] == "Completed" for row in value["tasks"]) else None,
            "real forge construction and issued completed10010", 20)
        self.save("natural-after-real-forge-repair", after)
        setting = rows("BlacksmithSetting")[0]
        assert after["save"]["items"][str(setting["RepairCurrencyID"])] == before["save"]["items"][str(setting["RepairCurrencyID"])] - setting["RepairCost"]
        assert after["save"]["items"].get("76002", 0) == before["save"]["items"].get("76002", 0)
        assert after["save"]["items"].get("81005", 0) == before["save"]["items"].get("81005", 0)
        self.checkpoint("after-real-repair-before10010-claim")
        self.click("CloseClick")
        self.wait(lambda: self.state()["input"], "real forge return before manual claim", 20)
        self.click("TaskClick")
        def material_claimed():
            value = self.state()
            return value if any(row["id"] == 10010 and row["status"] == "Claimed"
                                for row in value["tasks"]) else None
        claimed = self.wait(material_claimed, "real HUD10010 manual claim", 20)
        self.save("natural-after10010-real-claim", claimed)
        assert claimed["save"]["items"].get("76002", 0) == after["save"]["items"].get("76002", 0) + 10
        assert claimed["save"]["items"].get("81005", 0) == after["save"]["items"].get("81005", 0) + 100
        assert all(row["status"] != "Claimed" for row in claimed["tasks"] if row["id"] in [60321, 60325])
        self.observe_task_rewards("10010", {76002, 81005})
        self.checkpoint("after-real-forge-repair-and10010-claim")

    def forge_trade_two_owners(self):
        self.click("ForgeClick")
        self.wait(lambda: self.equipment_state()["pages"] == 1, "actual repaired forge reopen", 25)
        instances = {}
        for hero, recipe in [(125, 110001), (139, 110004)]:
            self.click("RecipesClick")
            assert self.call("MiniwowBlacksmithProbe", "ClickEntry", recipe, False).lower() == "true"
            self.wait(lambda: self.equipment_state()["confirmations"] == 1, "real recipe confirmation", 20)
            before = self.equipment_state("natural-forge-" + str(hero) + "-before")
            self.click("ConfirmClick")
            after = self.equipment_state("natural-forge-" + str(hero) + "-after")
            verify(before["save"], after["save"], "forge", recipe, hero, 1)
            new_ids = {row["id"] for row in after["save"]["blacksmith"]["shelf"]} - {row["id"] for row in before["save"]["blacksmith"]["shelf"]}
            assert len(new_ids) == 1
            identity = next(iter(new_ids))
            self.click("HeroClick")
            self.wait(lambda: any(row["heroId"] == hero for row in self.equipment_state()["rows"]), "actual owned buyer", 20)
            for scroll_index in range(5):
                visible = next(row for row in self.equipment_state()["rows"] if row["heroId"] == hero)
                if any(button["hitOwnsCenter"] for button in visible["buttons"]):
                    break
                assert self.call("EquipmentReviewObserver", "ScrollBuyers").lower() == "true"
                gesture = self.wait(lambda: json.loads(self.call("EquipmentReviewObserver", "BuyerDragResult")),
                    "finite ordinary buyer-list drag release", 15)
                self.save("natural-buyer-" + str(hero) + "-drag-" + str(scroll_index), gesture)
            else:
                raise RuntimeError("Real buyer did not become visible after bounded ordinary scrolling.")
            assert self.call("MiniwowEquipmentProbe", "ClickHeroEntry", hero).lower() == "true"
            assert self.call("MiniwowBlacksmithProbe", "ClickEntry", identity, True).lower() == "true"
            self.wait(lambda: self.equipment_state()["confirmations"] == 1, "real owned trade confirmation", 20)
            before = self.equipment_state("natural-trade-" + str(hero) + "-before")
            self.click("ConfirmClick")
            after = self.equipment_state("natural-trade-" + str(hero) + "-after")
            verify(before["save"], after["save"], "trade", recipe, hero, 1)
            instances[hero] = identity
        self.save("natural-two-owner-attributes", {str(hero): json.loads(self.call("MiniwowEquipmentProbe", "CaptureAttributes", hero)) for hero in instances})
        self.capture("natural-two-real-equipped-owners")
        self.click("CloseClick")
        self.checkpoint("after-real-two-owner-equipment")
        return instances

    def complete_natural_chain(self):
        self.buy_copper_naturally()
        self.repair_and_claim_materials()
        instances = self.forge_trade_two_owners()
        before = self.state("natural-final-repeat-battle-before")
        slots = before["save"]["deployment"]["slots"]
        assert any(row["ownedHeroId"] == 125 for row in slots) and any(row["ownedHeroId"] == 139 for row in slots)
        assert next(row["lane"] for row in slots if row["ownedHeroId"] == 125) == next(row["lane"] for row in slots if row["ownedHeroId"] == 139)
        self.arguments.expected_win = "yes"
        self.battle()
        final = self.state("natural-final-chain-after-restart")
        assert final["save"]["lastFight"]["grantedRewards"] == []
        assert final["save"]["lastFight"]["attemptId"] != before["save"]["lastFight"]["attemptId"]
        for hero, identity in instances.items():
            assert final["save"]["blacksmith"]["equipped"][str(hero)]["id"] == identity
        self.checkpoint("final-natural-I01")
        self.save("natural-I01-result", {"passed": True, "finalNaturalI01Passed": True,
            "syntheticGameplayFields": [], "sameFinalFrozenCandidate": True,
            "scope": "real normal recruitment,101002 first victory and60329 claim, legal copper purchase/forge repair/10010 manual claim/two owned weapons, same-lane125+139 actual repeat101002 victory, return/full restart; full33 and all UI gates separately required"})


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ["manifest", "observer", "protection", "input"]:
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--input-origin", required=True)
    parser.add_argument("--run", action="store_true")
    parser.add_argument("--resume-real-checkpoint", action="store_true")
    parser.add_argument("--complete", action="store_true")
    args = parser.parse_args()
    args.mode = "natural-I01-prefix"
    args.input_kind = "natural-checkpoint"
    if not args.run:
        print(json.dumps({"prepared": True, "unityOperated": False, "finalI01Passed": False}))
        raise SystemExit(0)
    candidate = check_manifest(args.manifest)
    if args.complete:
        assert not args.resume_real_checkpoint, "Final I01 restarts the whole chain; no prior candidate/checkpoint splice."
        assert hashlib.sha256(args.input.read_bytes()).hexdigest() == "636ce654f95e19e3d3ee5ac0c0f942cdfbbc80bf45fcb6e6fec76f92e73a6ba1"
    s = NaturalSession(args)
    print(s.output, flush=True)
    try:
        s.save("candidate-before", candidate)
        s.save("console-prior-session", s.cli("console", "--type", "error", "--count", "80"))
        s.start()
        s.install_exact_input()
        if not args.resume_real_checkpoint:
            s.recruit_naturally()
        else:
            s.save("resume-real-checkpoint-scope", {"source": str(args.input),
                "origin": args.input_origin, "syntheticFields": [],
                "scope": "Continues exact real recruitment checkpoint from same frozen candidate; raw preceding pointer/draw/result evidence remains in its source run."})
        s.deploy_naturally()
        s.first_victory_and_claim()
        if args.complete:
            s.complete_natural_chain()
        s.save("console-after-natural-prefix", s.cli("console", "--type", "error", "--count", "80"))
    except Exception:
        s.save("failure", {"traceback": traceback.format_exc()})
        try:
            s.checkpoint("failure-real-progress")
            s.capture("failure")
        except Exception as error:
            s.save("failure-observer", {"error": str(error)})
        raise
    finally:
        s.finish()
        s.save("console-after-stop", s.cli("console", "--type", "error", "--count", "80"))
        s.save("candidate-after", check_manifest(args.manifest))
        s.save("s0-user-restored", __import__("protect").verify(s.original_protection))
