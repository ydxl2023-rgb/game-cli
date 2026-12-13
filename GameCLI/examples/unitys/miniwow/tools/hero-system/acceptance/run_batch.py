"""One integrated independent hero round, over the existing protected Session and MP4 tool."""
import argparse
import json
from pathlib import Path
import time
import traceback

from compile_observer import digest
from reconcile_pending import reconcile
from preflight import HeroReview, ROOT, run
from hero_audit import heroes, cost, learned, verify_upgrade, verify_member, verify_tables, explore_income

from s2_runner import assert_draw, open_recruit, reveal_and_acknowledge, check_manifest

LIB = ROOT / "client/Library/GameCLI"
INPUT = LIB / "RecruitStarterFix/acceptance/current-native-derived-input-135844.json"
SHA = "10f409aefde2df54f94918a77538315bac224f043cc507e42caf4007076746fe"
PENDING = LIB / "MultiPartyBattle/acceptance/20261207-142515-party-recruit-starter-current-old-save/pending127-after-full-stop-play.json"
VILLAGE = "home.homeentity.village"
TASKS = "task.taskcollectionentity.chapterid"
POST_UPGRADE = LIB / "MultiPartyBattle/acceptance/20261213-093821-party-hero-batch/natural-3keys-post-upgrade.json"


def fixture(kind):
    if kind == "replay":
        assert digest(POST_UPGRADE) == "9b5b9518a8c6d139e294543b1cdeeb02217feaf548dee651e72a75f9e404a002"
        return json.loads(POST_UPGRADE.read_bytes())
    assert digest(INPUT) == SHA
    data = json.loads(INPUT.read_bytes())
    if kind == "natural":
        return data
    if kind == "pending":
        village = json.loads(PENDING.read_bytes())["save"]
        assert village["recruit"]["pendingCallRuleVersion"] == 2
        data[VILLAGE] = json.dumps(village)
        return data
    village = json.loads(data[VILLAGE])
    tasks = json.loads(data[TASKS])
    if kind == "tasks":
        for identity in (64225, 60753, 60646):
            assert not any(row["id"] == identity for row in tasks["tasks"])
            tasks["tasks"].append({"id": identity, "progress": 0, "status": 0})
        data[TASKS] = json.dumps(tasks)
        village["items"]["31125"] = cost(125, 1)
    elif kind == "replacement":
        village["growth"] = {"139": {"star": 3, "level": 1, "exp": 0}}
        village["items"].update({"31139": cost(139, 3) + 1, "70019": 100})
    elif kind == "boundary":
        village["growth"] = {str(h): {"star": s, "level": 1, "exp": 0}
                             for h, s in [(125, 1), (129, 4), (133, 1), (139, 3), (143, 24)]}
        village["items"].update({"31125": 4, "70018": 16, "31129": cost(129, 4),
                                  "31139": cost(139, 3) + 1, "70019": 100, "31143": 300,
                                  "31128": 10 + cost(128, 2), "31145": 10, "70021": 300,
                                  "31133": 1, "31146": 1, "70072": 99})
        village["healthPoints"] = {"125": 470, "129": 0}
    else:
        raise ValueError(kind)
    data[VILLAGE] = json.dumps(village)
    return data


def task(observation, identity):
    return next(row for row in observation["tasks"] if row["id"] == identity)


class Batch(HeroReview):
    serial = 0

    def note(self, label, data):
        self.serial += 1
        self.save(f"{self.serial:03}-{label}", data)
        return data

    def ready(self, button):
        return self.call("MiniwowIncomeRecruitProbe", "IsButtonReady", button).lower() == "true"

    def click(self, button):
        self.wait(lambda: self.ready(button), "actual raycast available " + button, 15)
        accepted = self.call("MiniwowChapterProbe", "ClickButton", button).lower() == "true"
        self.note("pointer-" + button, {"accepted": accepted})
        assert accepted, button

    def snapshot(self, label):
        return self.note(label, self.observe())

    def install(self, kind):
        if self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() != "true":
            self.return_login("before " + kind)
        data = fixture(kind)
        path = POST_UPGRADE if kind == "replay" else INPUT
        natural = kind in ("natural", "replay")
        if not natural:
            name = "isolated-" + kind + "-input"
            self.save(name, data)
            path = self.output / (name + ".json")
        self.note(kind + "-input-provenance", {"path": str(path), "sha256": digest(path),
            "source": str(path if natural else INPUT),
            "natural": natural, "archivedVillage": str(PENDING) if kind == "pending" else None,
            "archiveSha": digest(PENDING) if kind == "pending" else None,
            "declaredChanges": {"natural": [], "replay": [], "pending": ["archived-v2-village"],
                                "tasks": ["active-task-ids", "31125"],
                                "replacement": ["growth.139", "items"], "boundary": ["growth", "items", "healthPoints"]}[kind]})
        self.call("MiniwowPrebattleProbe", "RestoreUser", str(path.resolve()))
        self.full_restart()
        self.load_observer()
        result = self.snapshot(kind + "-actual")
        self.note(kind + "-geometry", json.loads(self.call("MiniwowHomeProbe", "GameViewGeometry")))
        assert result["save"]["heroId"] == 125
        return result

    def page(self, label):
        page = self.note(label, self.parsed("HeroPage"))["pages"][0]
        if not label.startswith("insufficient-") and any("碎片不足" in t["text"] for t in page["texts"]):
            self.issues.append("stale feedback on " + label)
        return page

    def pointer(self, control, index=0, outside=False):
        hit = self.note("hit-" + control, self.parsed("HeroPointer", control, index, outside))
        if not hit["accepted"]:
            self.issues.append(f"unavailable {control} at {hit}")
        return hit["accepted"]

    def bubble(self, control):
        if not self.ready(control):
            self.issues.append("missing " + control)
            return
        self.click(control)
        view = self.page("bubble-" + control)
        if not any(b["name"] == "BubbleDismissClick" for b in view["controls"]):
            self.issues.append("no bubble after " + control)
            return
        self.pointer("BubbleDismissClick", outside=True)

    def home(self):
        self.wait(lambda: self.observe()["input"], "actual Home scene input", 35)

    def open(self):
        self.home()
        self.note("entry402", json.loads(self.call("MiniwowHomeProbe", "ClickEntry", 402)))
        self.wait(lambda: self.ready("Filter0Click"), "original hero roster", 25)

    def choose(self, hero, activate=False):
        self.click("Filter" + str(heroes[hero]["TradeType"]["value"] + 1) + "Click")
        def visible():
            pages = self.parsed("HeroPage")["pages"]
            return next((c for c in pages[0]["cards"] if c["id"] == hero and c["button"]["hitOwnsCenter"]), None)
        self.note("card-" + str(hero), self.wait(visible, "stable visible hero " + str(hero), 8))
        assert self.note("choose-" + str(hero), self.parsed("SelectHero", hero))["accepted"]
        if activate:
            return
        self.wait(lambda: self.ready("BackClick"), "actual detail", 10)
        self.page("detail-" + str(hero))

    def no_repeat(self, hero, old):
        outcome = self.note(f"duplicate-{hero}-{old}", self.parsed("RepeatHeroIntent", hero, old))
        assert not outcome["accepted"] and outcome["before"] == outcome["after"]

    def upgrade(self, hero, general=False, cancel=False):
        before = self.snapshot(f"before-{hero}")["save"]
        old = before["growth"][str(hero)]["star"]
        changed = learned[hero][str(old)] != learned[hero][str(old + 1)]
        if general:
            self.click("GeneralClick")
            self.page("opted-in")
        if changed:
            self.bubble("ChangeClick")
        self.click("UpgradeClick")
        if changed:
            self.wait(lambda: self.ready("ConfirmClick"), "source skill difference confirmation", 12)
            self.page(f"confirm-{hero}-{old}")
            self.bubble("ModalSkillClick")
            if hero == 139 and old == 3:
                self.bubble("ModalNewClick")
                self.pointer("BlurClick", outside=True)
                if self.ready("UpgradeClick"):
                    check = self.snapshot("cancelled-outside")["save"]
                    for key in ("growth", "heroReceipts", "items", "healthPoints"):
                        assert check[key] == before[key]
                    self.click("UpgradeClick")
            if cancel:
                self.click("DismissClick")
                cancelled = self.snapshot("cancelled")["save"]
                for field in ("items", "heroReceipts", "growth", "healthPoints"):
                    assert cancelled[field] == before[field]
                self.click("UpgradeClick")
            self.click("ConfirmClick")
        self.wait(lambda: self.ready("ResultClick"), "actual star result", 15)
        after = self.snapshot(f"after-{hero}")["save"]
        self.note("receipt-" + str(hero), verify_upgrade(before, after, hero, old, general))
        self.no_repeat(hero, old)
        time.sleep(.9)
        self.page("result-" + str(hero))
        if changed:
            if hero == 139 and old == 3:
                self.bubble("LastSkillClick")
            self.bubble("NextSkillClick")
        self.click("ResultClick")
        return after

    def recruit(self, count, observe_tasks=False):
        self.home()
        self.walk_to(60004)
        open_recruit(self, ["HornClick"])
        target = None
        for i in range(1, count + 1):
            before = self.snapshot("before-draw-" + str(i))
            self.click("DrawClick")
            after = self.snapshot("draw-" + str(i))
            outcome = self.note("draw-ledger", assert_draw(before, after))
            assert after["save"]["recruit"]["pendingCallRuleVersion"] == 2
            assert after["save"]["recruit"]["randomState"] != before["save"]["recruit"]["randomState"]
            if observe_tasks:
                assert task(after, 64225)["progress"] == i
                assert task(after, 60753)["progress"] == min(6, i + 3)
            reveal_and_acknowledge(self, f"{self.arguments.mode}-{i}")
            hero = outcome["resultHero"]
            if not outcome["newHero"] and after["save"]["items"][str(heroes[hero]["ChipID"])] >= cost(hero, 1):
                target = hero
                if not observe_tasks:
                    break
        self.click("CloseClick")
        self.home()
        return target

    def natural(self):
        current = self.install("natural")
        original = json.loads(fixture("natural")[VILLAGE])
        saved = current["save"]
        assert set(saved["growth"]) == {"125", "129", "133", "139", "143"}
        assert all(row["star"] == heroes[int(key)]["InitStar"] for key, row in saved["growth"].items())
        for key in ("heroGold", "heroGoldById", "blacksmith", "recruit"):
            assert original[key] == saved[key], key
        for key in ("stageId", "attemptId", "formatVersion", "ruleVersion"):
            assert saved["lastFight"][key] == original["lastFight"][key]
        for identity in (60004, 60113, 60114, 60219, 60327):
            assert task(current, identity)["status"] == "Claimed"
        self.note("legacy-before-star", self.parsed("LegacyPlayback"))
        with self.video("natural-recruit"):
            hero = self.recruit(5)
            assert hero
        with self.video("natural-upgrade"):
            self.open()
            self.choose(hero)
            self.note("before-attributes", self.parsed("OpeningInputs"))
            upgraded = self.upgrade(hero, cancel=True)
            self.note("after-attributes", self.parsed("OpeningInputs"))
            archived = self.note("legacy-after-star", self.parsed("LegacyPlayback"))
            assert archived == json.loads(next(self.output.glob("*-legacy-before-star.json")).read_bytes())
            hunt = self.note("detached-hunt", self.parsed("HuntingInput", hero))
            assert hunt["report"]["formation"][0]["members"][0]["skillIds"] == learned[hero]["2"]
            self.click("BackClick")
            self.click("DeployClick")
            self.wait(lambda: self.ready("FastClick"), "deployment page")
            self.note("prior-formation", self.deployment())
            self.click("FastClick")
            actual = self.note("actual-formation", self.deployment())
            assert actual["capacity"] == 6
            assert hero in [r["ownedHeroId"] for r in actual["projectedDeployment"]["slots"]]
            self.click("CloseClick")
            self.wait(lambda: self.ready("Filter0Click") or self.observe()["input"], "formation closes")
            if self.ready("Filter0Click"):
                self.click("CloseClick")
            self.home()
        with self.video("natural-battle"):
            self.battle(hero)
        self.full_restart()
        self.load_observer()
        restart = self.snapshot("natural-full-restart")["save"]
        for field in ("growth", "heroReceipts", "recruit"):
            assert restart[field] == upgraded[field]
        for item in [heroes[hero]["ChipID"], heroes[hero]["GeneralFragment"]]:
            assert restart["items"].get(str(item), 0) == upgraded["items"].get(str(item), 0)
        assert restart["lastFight"]["attemptId"] == self.attempt

    def replay(self):
        saved = self.install("replay")["save"]
        assert saved["heroReceipts"]["127:1"] == {"star": 2, "dedicated": 15, "general": 0}
        with self.video("return-deploy"):
            self.open()
            self.choose(127)
            self.bubble("Skill1Click")
            self.click("BackClick")
            self.click("DeployClick")
            self.wait(lambda: self.ready("FastClick"), "deployment open")
            data = self.note("deployment", self.deployment())
            assert data["capacity"] == 6
            assert any(s["ownedHeroId"] == 127 for s in data["projectedDeployment"]["slots"])
            self.click("CloseClick")
            self.wait(lambda: self.ready("Filter0Click") or self.observe()["input"], "back from deployment")
            if self.ready("Filter0Click"):
                self.issues.append("hero roster stayed open after deployment")
                self.click("CloseClick")
            self.home()
        with self.video("replay-127"):
            self.battle(127)
        self.console("replay-before-restart")
        self.full_restart()
        self.load_observer()
        restart = self.snapshot("replay-full-restart")["save"]
        assert restart["lastFight"]["attemptId"] == self.attempt
        for field in ("recruit", "growth", "heroReceipts", "healthPoints", "deployment"):
            assert saved[field] == restart[field], field
        for item in ("31127", str(heroes[127]["GeneralFragment"])):
            assert saved["items"].get(item) == restart["items"].get(item)

    def battle(self, hero):
        before = self.snapshot("prebattle")["save"]
        self.note("entry401", json.loads(self.call("MiniwowHomeProbe", "ClickEntry", 401)))
        self.click("StageClick")
        self.wait(lambda: self.ready("GatherClick"), "actual default stage", 18)
        self.click("GatherClick")
        ready = self.wait(lambda: g if (g := self.parsed("Gathering")) and g["ready"]
                          and g["depart"]["hitOwnsCenter"] else None, "whole party arrival", 90)
        self.note("gathered", ready)
        self.note("frozen-attributes", self.parsed("FrozenInputs"))
        report = ready["report"]
        self.attempt = report["attemptId"]
        member = self.note("member-identity", verify_member(before, report, hero))
        actions = [action for lane in report["formation"] for encounter in lane["encounters"]
                   for turn in encounter["rounds"] for action in turn["actions"]]
        frozen = [a for a in actions if a.get("projectile")]
        missing = [a for a in frozen if not a.get("selectorIds")]
        effects = [effect["sourceEffectId"] for action in actions if action["casterId"] == member["instanceId"]
                   for effect in action.get("effects", [])
                   if effect.get("sourceEffectId", 0) // 100 == member["skillIds"][1]]
        self.note("projectile-integrity", {"frozen": len(frozen), "missingSelectors": len(missing),
                                         "ownedHero": hero, "sourceEffects": effects})
        if missing or not effects:
            self.issues.append(f"missing selectors ({len(missing)}) or upgraded effect {effects}")
        assert self.note("real-departure", self.parsed("ClickDeparture"))["accepted"]
        self.wait(lambda: self.ready("ContinueClick"), "playback started", 55)
        self.click("ContinueClick")
        self.wait(lambda: b if (b := self.parsed("HeroBattleReturn", False)) and b["active"]
                  and b["interactable"] and b["hitOwnsCenter"] else None, "actual return action", 200)
        self.note("settled-report", self.parsed("Report"))
        time.sleep(1)
        assert self.note("result-return", self.parsed("HeroBattleReturn", True))["accepted"]
        self.home()
        after = self.snapshot("after-town")["save"]
        assert after["lastFight"]["attemptId"] == self.attempt
        assert self.attempt in after["fightReceipts"] and self.attempt not in before["fightReceipts"]
        assert before["healthPoints"] == after["healthPoints"]
        assert before["heroReceipts"] == after["heroReceipts"]

    def pending(self):
        current = self.install("pending")["save"]
        old = json.loads(PENDING.read_bytes())["save"]
        assert current["recruit"] == old["recruit"] and current["items"] == old["items"]
        with self.video("legacy-pending"):
            reveal_and_acknowledge(self, "old-payment")
            final = self.snapshot("legacy-acknowledged")["save"]
            assert not final["recruit"]["pendingCall"]
            for key in ("regularCount", "heroes", "callReceipts", "randomState"):
                assert final["recruit"][key] == old["recruit"][key]
            self.note("pending-ledger", reconcile(current, final))
            self.click("CloseClick")

    def paid(self):
        self.load_observer()
        path = LIB / ("MultiPartyBattle/acceptance/20261210-172615-party-explore-early/actual-paid-checkpoints/"
                      "hospital-125-cbe83f5d43304523823153b74a4f5a97/preferences.json")
        assert digest(path) == "3ae518f3ef144f1fa20d807d347c8a4627a07463b3516e743aa810c354cfd8e8"
        previous = json.loads(json.loads(path.read_bytes())[VILLAGE])
        actual = self.note("detached-paid", self.parsed("PaidService", str(path)))
        assert actual["first"] and not actual["second"] and not actual["eligible"]
        for field in ("startTicks", "endTicks", "paidGold", "visitId", "productId"):
            assert previous["hospital"]["visits"]["125"][field] == actual["data"]["hospital"]["visits"]["125"][field]
        assert previous["healthPoints"]["125"] == actual["health"]
        for field in ("heroGold", "heroGoldById", "items", "healthPoints"):
            assert previous[field] == actual["data"][field], field

    def tasks(self):
        current = self.install("tasks")
        with self.video("isolated-activation"):
            assert task(current, 64225)["progress"] == 0
            assert task(current, 60753)["progress"] == 3
            assert task(current, 60646)["progress"] == 0
            self.recruit(3, observe_tasks=True)
            self.open()
            self.choose(125)
            self.upgrade(125)
            actual = self.snapshot("after-task-upgrade")
            assert task(actual, 60646)["progress"] == 1
            assert task(actual, 64225)["status"] == "Completed"
            assert task(actual, 60753)["status"] == "Completed"

    def boundary(self):
        self.install("boundary")
        with self.video("isolated-boundaries"):
            self.open()
            self.choose(125)
            self.refuse(125)
            self.upgrade(125, general=True)
            self.click("BackClick")
            self.choose(133)
            self.click("GeneralClick")
            self.refuse(133)
            self.click("BackClick")
            self.choose(143)
            assert not self.ready("UpgradeClick")
            self.no_repeat(143, 24)
            self.click("BackClick")
            self.complete_boundary()

    def remaining_boundary(self):
        self.install("boundary")
        with self.video("isolated-composition"):
            self.open()
            self.complete_boundary()

    def complete_boundary(self):
        self.choose(129)
        assert self.upgrade(129)["healthPoints"]["129"] == 0
        self.click("BackClick")
        for hero in (128, 145):
            before = self.snapshot("before-compose")["save"]
            self.choose(hero, activate=True)
            self.wait(lambda: self.ready("AcquiredClick"), "composition result", 20)
            after = self.snapshot("after-compose")["save"]
            self.note("activation", verify_upgrade(before, after, hero, 0))
            self.no_repeat(hero, 0)
            self.page("acquired-" + str(hero))
            for i in range(3):
                self.bubble(f"AcquiredSkill{i}Click")
            self.page("acquired-end-" + str(hero))
            self.click("AcquiredClick")
            if self.ready("BackClick"):
                self.click("BackClick")
            if hero == 128:
                self.choose(hero)
                self.upgrade(hero)
                self.click("BackClick")

    def refuse(self, hero):
        before = self.snapshot("before-shortage")["save"]
        self.click("UpgradeClick")
        self.click("ConfirmClick")
        self.page("insufficient-" + str(hero))
        self.click("DismissClick")
        after = self.snapshot("after-shortage")["save"]
        for field in ("items", "growth", "heroReceipts"):
            assert before[field] == after[field]

    def replace(self):
        self.install("replacement")
        with self.video("isolated-skill-replacement"):
            self.open()
            self.choose(139)
            self.upgrade(139, general=True)
            self.click("BackClick")
            self.click("CloseClick")
            self.home()
            self.battle(139)

    def scroll(self, name):
        if self.call("EquipmentReviewObserver", "ScrollList", name).lower() != "true":
            self.issues.append("drag did not reach " + name)
            return
        drag = self.wait(lambda: json.loads(self.call("EquipmentReviewObserver", "BuyerDragResult")),
                         "real scroll " + name, 10)
        self.note("drag-" + name, drag)
        if drag["before"] == drag["after"]:
            self.issues.append("no motion on " + name)

    def attributes(self, control):
        self.click(control)
        page = self.page(control)
        if self.ready("DismissClick"):
            self.click("DismissClick")
            self.issues.append("generic detail still open on " + control)
            return
        for side in ("StatClick", "StatRightClick"):
            rows = [b for b in page["controls"] if b["name"] == side]
            for index, row in enumerate(rows):
                if row["hitOwnsCenter"] and row["interactable"] and self.pointer(side, index):
                    details = self.page("attribute-description-" + side)
                    if any(b["name"] == "BubbleDismissClick" for b in details["controls"]):
                        self.pointer("BubbleDismissClick", outside=True)
                        break
            else:
                self.issues.append("no description bubble on " + control + " / " + side)
        self.scroll("StatList")
        self.page("attributes-scrolled")
        self.click("StatsDismissClick")

    def unowned(self):
        self.click("Filter0Click")
        roster = self.page("available")
        missing = [r for r in roster["cards"] if r["id"] and r["list"] == "Undeployed"
                   and r["id"] not in (125, 129, 133, 139, 143) and r["button"]["hitOwnsCenter"]]
        if not missing:
            self.issues.append("no visible unowned cards")
            return
        hero = missing[0]["id"]
        before = self.snapshot("before-unowned")["save"]
        assert self.note("inspect-missing", self.parsed("SelectHero", hero))["accepted"]
        self.page("missing-" + str(hero))
        for control in ("PieceClick", "ComposeClick"):
            self.click(control)
            self.page("locked-" + control)
            self.click("DismissClick")
        self.attributes("PreviewClick")
        self.click("BackClick")
        after = self.snapshot("after-unowned")["save"]
        gained = self.note("unowned-explore", explore_income(before, after))
        for item in set(before["items"]) | set(after["items"]) | set(gained):
            assert before["items"].get(item, 0) + gained.get(item, 0) == after["items"].get(item, 0)
        for field in ("recruit", "growth", "heroReceipts"):
            assert before[field] == after[field], field

    def forge(self, expected):
        def read():
            value = json.loads(self.call("EquipmentReviewObserver", "Snapshot"))
            return value if value["pages"] == 1 else None
        actual = self.note("forge-" + str(expected), self.wait(read, "actual forge page", 18))
        if actual["selectedHero"] != expected:
            self.issues.append(f"forge expected {expected}, observed {actual['selectedHero']}")
        self.click("CloseClick")
        self.home()

    def viewport(self):
        self.install("natural")
        with self.video("viewports", resize=True):
            self.open()
            roster = self.page("all")
            assert {r["id"] for r in roster["cards"] if r["id"]} == set(heroes)
            self.scroll("Undeployed")
            for index in (1, 2, 3, 4, 5, 0):
                self.click(f"Filter{index}Click")
                roster = self.page("filter-" + str(index))
                assert {r["id"] for r in roster["cards"] if r["id"]} == {
                    h for h, cfg in heroes.items() if not index or cfg["TradeType"]["value"] == index - 1}
            for height in (1920, 2160, 2340, 2400):
                self.call("MiniwowHomeProbe", "SetResolution", 1080, height)
                self.wait(lambda: self.parsed("HeroPage")["height"] == height, "actual viewport")
                self.note("inset-" + str(height), json.loads(self.call("EquipmentReviewObserver", "ApplySafeArea",
                                                                     height == 2400)))
                self.page("roster-" + str(height))
                if height in (1920, 2400):
                    self.choose(125)
                    self.attributes("AttributeClick")
                    for control in ["Skill0Click", "Skill1Click", "Skill2Click", "SkillsClick"]:
                        self.bubble(control)
                    self.click("EquipmentClick")
                    self.page("equipment")
                    self.click("DismissClick")
                    self.click("NextClick")
                    self.page("next")
                    self.click("PreviousClick")
                    self.click("BackClick")
                    self.click("CloseClick")
                    self.open()
            self.call("EquipmentReviewObserver", "ApplySafeArea", False)
            self.click("CloseClick")
            self.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
            self.wait(lambda: self.parsed("HeroPage")["height"] == 1920, "return viewport")
            self.open()
            self.page("reopened-after-2400")
            self.unowned()
            self.click("CloseClick")
            self.home()
            self.check_forge()

    def remaining_forge(self):
        self.install("natural")
        with self.video("forge-navigation"):
            self.check_forge()

    def village_forge(self):
        self.install("natural")
        with self.video("village-forge"):
            self.home()
            self.walk_to(60002)
            self.click("ForgeClick")
            self.forge(125)
            self.check_hero_forge()

    def check_forge(self):
        self.check_hero_forge()
        self.walk_to(60002)
        self.click("ForgeClick")
        self.forge(125)

    def check_hero_forge(self):
        self.open()
        self.choose(139)
        self.click("EquipmentClick")
        self.page("equipped")
        self.click("EquipmentGo")
        self.forge(139)

    def forge_cycle(self):
        self.install("natural")
        with self.video("forge-cycle"):
            self.check_forge()
            self.check_hero_forge()

    def version_review(self):
        self.install("replacement")
        with self.video("version-review"):
            self.open()
            self.choose(139)
            self.upgrade(139, general=True)
            self.click("BackClick")
            self.click("CloseClick")
            self.home()

    def screen_review(self):
        self.install("natural")
        with self.video("stat-and-skill", resize=True):
            for height in (1920, 2400):
                self.call("MiniwowHomeProbe", "SetResolution", 1080, height)
                self.wait(lambda: self.parsed("HeroPage")["height"] == height, "actual viewport")
                self.open()
                self.note("inset-" + str(height), json.loads(self.call("EquipmentReviewObserver", "ApplySafeArea",
                                                                      height == 2400)))
                self.page("roster-" + str(height))
                self.choose(125)
                self.attributes("AttributeClick")
                for control in ("Skill0Click", "Skill1Click", "Skill2Click", "ChangeClick"):
                    self.bubble(control)
                self.click("UpgradeClick")
                self.page("unlock-confirm-" + str(height))
                self.bubble("ModalSkillClick")
                self.click("DismissClick")
                self.click("BackClick")
                self.click("CloseClick")
                self.home()
            self.call("EquipmentReviewObserver", "ApplySafeArea", False)
            self.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
            self.wait(lambda: self.parsed("HeroPage")["height"] == 1920, "return viewport")
            self.open()
            self.page("short-again")
            self.click("CloseClick")
            self.home()

    def execute(self):
        self.save("candidate-before", check_manifest(self.arguments.manifest))
        self.save("configuration", verify_tables())
        results = {}
        for name in self.arguments.cases:
            print(name, flush=True)
            self.issues = []
            try:
                getattr(self, name)()
                self.console(name + "-console")
                assert not self.issues, self.issues
                results[name] = {"businessAssertions": True, "mediaPending": True}
            except Exception:
                results[name] = {"businessAssertions": False, "failure": traceback.format_exc()}
                self.save(name + "-errors", self.cli("console", "--type", "error", "--count", "100"))
                print(results[name]["failure"], flush=True)
            self.save("group-results", results)
        self.save("candidate-after", check_manifest(self.arguments.manifest))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    cases = ["paid", "natural", "pending", "tasks", "boundary", "replace", "viewport", "replay",
             "remaining_boundary", "remaining_forge", "village_forge",
             "forge_cycle", "version_review", "screen_review"]
    parser.add_argument("--cases", nargs="+", choices=cases, default=cases[:7])
    parser.add_argument("--manifest", type=Path)
    parser.add_argument("--observer", type=Path)
    parser.add_argument("--protection", type=Path)
    parser.add_argument("--execute", action="store_true")
    args = parser.parse_args()
    if args.execute:
        args.mode = "hero-batch"
        record = json.loads((args.observer.parent / "compile.json").read_bytes())
        assert digest(args.observer) == record["sha256"]
        for name, sha in record["references"].items():
            assert digest(ROOT / name) == sha, name
        run(args, Batch, Batch.execute)
    else:
        print(verify_tables())
        for kind in ("natural", "pending", "tasks", "boundary", "replacement", "replay"):
            print(kind, list(fixture(kind)))

