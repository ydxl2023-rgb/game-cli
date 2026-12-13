"""Only remaining boundaries; uses the existing protected runner and original video context."""
import json
from pathlib import Path
import time
import struct
import traceback

from routes import ROOT, sha, EvidenceIncomplete
from remaining_routes import SubcaseFailures


INPUTS = json.loads((Path(__file__).parent / "signed-inputs.json").read_bytes())


def retained(key):
    row = INPUTS[key]
    formal = ROOT / row.get("formalRelativePath", "__no_formal_input__")
    path = formal if formal.is_file() else Path(row["path"])
    assert sha(path) == row["sha256"], (key, "retained input changed")
    return path


class ClosingCases:
    def B03(self):
        jobs = [("inn-visible", self.inn_visible145), ("inn-restart", self.inn_restart145),
                ("forge-independent", self.forge_remaining145)]
        results = []
        for name, action in jobs:
            self.r.check_control()
            try:
                action()
                results.append({"subcase": name, "functionStatus": "passed", "mediaStatus": "pending"})
            except Exception as error:
                results.append({"subcase": name,
                    "functionStatus": "incomplete" if isinstance(error, EvidenceIncomplete) else "failed",
                    "category": "evidence-gap" if isinstance(error, EvidenceIncomplete) else "actual-contract-or-tool-review",
                    "reason": str(error), "traceback": traceback.format_exc()})
            finally:
                self.r.call("CompletionReviewObserver", "EndTrace")
        self.note("remaining-three-service-subcases", {"results": results,
            "hospitalReuse": INPUTS["hospitalReuse"], "hospitalRerun": False})
        if any(row["functionStatus"] != "passed" for row in results):
            raise SubcaseFailures(results)

    def B09(self):
        target = retained("deathReport")
        value = json.loads(target.read_bytes())
        assert value.get("actualResolver") is True
        assert value.get("progressCommitted") is False
        assert value.get("seedChosenOrRetried") is False
        audit = audit_death(value["report"], 152)
        self.note("retained-first-real-low-health152-frozen-report", {
            "path": str(target), "sha256": sha(target), "audit": audit,
            "resolveCalled": False, "hiddenCloseReused": True, "rawFailurePreserved": True})
        assert audit["hideActions"] and audit["lethalTargets"], audit
        assert any(row["earlierHideCompletedByActionBoundary"] for row in audit["lethalTargets"]), audit
        self.isolated_playback(target, "retained-real-hide-restore-then-original-death", speeds=(1,),
            boundary={"mode": "observe", "hero": 152})

    def B10(self):
        self.isolated_playback(retained("lightningReport"), "actual161-lightning-root-and-inflight-close",
            speeds=(1,), boundary={"mode": "lightning-close", "hero": 161})

    def B11(self):
        for key in ("curve", "scattered"):
            self.r.check_control()
            contract = retained(key)
            self.r.return_login("original frozen projectile consumer")
            self.r.cli("run", "stop")
            self.r.wait_read(lambda: not self.r.cli("run", "status")["isPlaying"], "cold projectile stop", 35)
            self.r.cli("run", "play")
            self.r.wait_read(lambda: self.r.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true",
                "cold projectile Login", 60)
            self.r.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
            self.r.load_observer()
            before = json.loads(self.r.call("MiniwowChapterProbe", "CapturePreferences"))
            trace = self.r.output / ("retained-" + key + "-native.jsonl")
            with self.video("current-native-retained-" + key):
                try:
                    opened = json.loads(self.r.call("FrozenProjectileReplay", "Begin", str(contract), sha(contract), 1, str(trace)))
                    self.note(key + "-exact-frozen-queue-restored", opened)
                    expected = json.loads(contract.read_bytes())["effects"]["frozenProjectiles"]
                    actual = opened["effects"]["queued"]
                    assert len(expected) == len(actual)
                    raw_comparisons = []
                    for old, new in zip(expected, actual):
                        assert old["fired"] is new["fired"] and old["direction"] == new["direction"]
                        assert old["prefab"]["asset"] == new["prefabAsset"]
                        for field in ("start", "end", "control", "delay", "elapsed"):
                            equal = single_equal(old[field], new[field])
                            raw_comparisons.append({"field": field, "oldRaw": old[field], "newRaw": new[field],
                                "rawEqual": old[field] == new[field], "singleBitsEqual": equal})
                            assert equal, (key, field, old[field], new[field])
                        for field, old_value in old["definition"].items():
                            current = new["definition"][field]
                            equal = old_value == current if isinstance(old_value, (bool, int)) \
                                else single_equal(old_value, current)
                            assert equal, (key, "definition", field, old_value, current)
                    self.note(key + "-raw-and-single-bit-identity", raw_comparisons)
                    self.note(key + "-actual-current-queue-complete", self.r.wait(lambda:
                        value if not (value := json.loads(self.r.call("FrozenProjectileReplay", "State")))["effects"]["queued"]
                        else None, "original frozen queue completes under current native consumer", 20))
                    time.sleep(.2)
                finally:
                    self.r.call("FrozenProjectileReplay", "End")
                    self.r.wait_read(lambda: not self.call("NativeObjects")["rooms"], "old declared native cleanup", 20)
            after = json.loads(self.r.call("MiniwowChapterProbe", "CapturePreferences"))
            assert before == after
            self.files.append(trace.name)
            self.note(key + "-unchanged-progress", {"typedEqual": True, "traceSha256": sha(trace)})
            self.r.call("MiniwowSessionProbe", "ClickStart")
            self.r.wait_read(lambda: self.r.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true",
                "Home after old declared consumer", 45)
            self.r.load_observer()
        self.isolated_playback(retained("audioReport"), "actual-bound-sound-output-and-owner-lifetime", speeds=(1,),
            boundary={"mode": "observe", "hero": 0})

    def B12(self):
        path = retained("delegateReport")
        frozen = path.read_bytes()
        self.note("delegate-unchanged-evidence-reused", INPUTS["delegateReuse"])
        self.isolated_playback(path, "157-original-terminal-return-pointer", speeds=(1,), terminal=True)
        self.isolated_playback(path, "157-same-frozen-terminal-reopen-and-return", speeds=(1,), terminal=True)
        assert path.read_bytes() == frozen


def audit_death(report, hero_id):
    """Evaluate actual returned targets and ordering, without inventing overlapping actions."""
    hides, deaths = [], []
    for lane in report["formation"]:
        member = next((row for row in (lane.get("members") or []) if row["ownedHeroId"] == hero_id), None)
        if not member:
            continue
        actions = [action for encounter in (lane.get("encounters") or [])
                   for turn in (encounter.get("rounds") or []) for action in (turn.get("actions") or [])]
        for index, action in enumerate(actions):
            play = action.get("playback") or {}
            if action["casterId"] == member["instanceId"] and play.get("HideDuration", 0) > 0:
                hides.append({"index": index, "playId": action["playId"], "hideEnd": play.get("HideDelay", 0) + play.get("HideDuration", 0)})
            for effect in (action.get("effects") or []):
                for target in (effect.get("targets") or []):
                    if target["instanceId"] == member["instanceId"] and target["health"] == 0 and target["delta"] < 0:
                        deaths.append({"index": index, "caster": action["casterId"], "kind": action.get("kind"),
                            "target": target, "earlierHideCompletedByActionBoundary": any(row["index"] < index for row in hides)})
    return {"hideActions": hides, "lethalTargets": deaths, "naturalAcquisitionClaimed": False,
        "sameHideWindowRequired": False, "presentationalDeathInjected": False}


def single_equal(before, after):
    """Exact Single bit identity; raw JSON comparison is retained separately, with no tolerance."""
    if isinstance(before, list):
        return isinstance(after, list) and len(before) == len(after) and all(
            single_equal(left, right) for left, right in zip(before, after))
    return struct.pack("<f", float(before)) == struct.pack("<f", float(after))
