"""Independent protected current-version battle regression; run only after explicit reviewer handoff."""
from pathlib import Path
import argparse
import base64
import contextlib
import datetime
import hashlib
import importlib.util
import json
import os
import subprocess
import sys
import time
import traceback


ROOT = Path(__file__).resolve().parents[3]
CLIENT = ROOT / "client"
CLI = CLIENT / "Library/UnityCLI/UnityCLI.exe"
sys.path.insert(0, str(ROOT / "tools/editor-background"))
from window_recording import start_capture


class Review:
    def __init__(self, args):
        self.args = args
        self.output = args.output.resolve()
        self.output.mkdir(parents=True, exist_ok=False)
        execution = self.output / "runner-source-at-start"
        execution.mkdir()
        for source in Path(__file__).resolve().parent.glob("*.py"):
            (execution / source.name).write_bytes(source.read_bytes())
        self.protection = json.loads(args.protection.read_text(encoding="utf-8"))
        raw = Path(self.protection["archive"]).read_bytes()
        assert raw == Path(self.protection["mirror"]).read_bytes()
        assert hashlib.sha256(raw).hexdigest() == self.protection["sha256"]
        self.native_archive = json.loads(raw)
        identity = json.loads((CLIENT / "ProjectSettings/GameCLIProject.json").read_text(encoding="utf-8-sig"))
        assert self.native_archive["identity"] == identity
        assert identity == {"schemaVersion": 1, "projectId": "p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3",
                            "unityProjectId": "83c29c9f-21c1-4597-9691-6707ca146fa7"}
        assert self.native_archive["companyName"] == "GameCLI" and self.native_archive["productName"] == "Miniwow"
        assert self.native_archive["registryPath"] == r"Software\Unity\UnityEditor\GameCLI\Miniwow"
        spec = importlib.util.spec_from_file_location("closeout_protection", ROOT / "tools/chapter-one-closeout/protect.py")
        self.protect = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(self.protect)
        self.manifest = json.loads(args.manifest.read_text(encoding="utf-8"))
        assert hashlib.sha256(args.manifest.read_bytes()).hexdigest() == args.manifest_sha

    def save(self, label, value):
        (self.output / (label + ".json")).write_text(
            json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    def check_frozen(self, label):
        changed = []
        for row in self.manifest["files"]:
            path = ROOT / row["path"]
            if not path.is_file() or hashlib.sha256(path.read_bytes()).hexdigest() != row["sha256"]:
                changed.append(row["path"])
        self.save(label, {"manifestSha256": self.args.manifest_sha,
                          "files": len(self.manifest["files"]), "changed": changed})
        assert not changed, changed

    def native_guard(self, label):
        value = self.protect.verify(self.protection)
        self.save(label, value)

    def restore_visible_editor(self, label):
        # The installed native screenshot service restores an iconic Editor via its existing RestoreWindow path.
        # Application.isFocused alone does not prove that VideoPlayer can advance in the native window.
        destination = self.output / (label + "-editor-before-play.png")
        if not destination.is_relative_to(CLIENT):
            destination = CLIENT / "Library/GameCLI/ChapterOneCloseout/AcceptanceScreens" / (self.output.name + "-" + label + ".png")
            destination.parent.mkdir(parents=True, exist_ok=True)
        response = self.cli("screenshot", "--dst", str(destination))
        if destination != self.output / (label + "-editor-before-play.png"):
            (self.output / (label + "-editor-before-play.png")).write_bytes(destination.read_bytes())
        self.save(label + "-editor-visibility", response)

    def begin_recording(self, label, resolution_changes=False):
        assert not getattr(self, "recording", None), "A raw recording is already active."
        backend = os.environ.get("MINIWOW_RECORDING_BACKEND", "window")
        if backend == "window":
            recorder = start_capture(self.cli, self.output / (label + "-window-video"), resolution_changes)
            self.window_recording = recorder
            self.recording = (label, recorder.folder)
            self.save(label + "-raw-source", {"path": str(recorder.folder), "captureKind": "window-video",
                                              "kind": "direct Game View game-area video; not a JPG sequence",
                                              "regionSelection": recorder.selection})
            return
        if backend != "jpg":
            raise ValueError("MINIWOW_RECORDING_BACKEND must be window or jpg; no silent fallback.")
        folder = CLIENT / self.call("MiniwowBattleVisualCapture", "Begin")
        self.recording = (label, folder)
        self.save(label + "-raw-source", {"path": str(folder), "kind": "actual rendered Game View frames"})

    def prepare_game_view(self):
        self.wait_read(lambda: json.loads(self.probe("Diagnose"))["playing"], "Play bridge available")
        self.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)

    def wait_visible_home(self):
        def read():
            value = json.loads(self.call("MiniwowHomeProbe", "Snapshot"))
            return value if value["homeActive"] and value["campVisible"] and not value["launchVisible"] and value["animationAlpha"] >= .99 else None
        return self.wait_read(read, "actual visible Home widget", timeout=30)

    def end_recording(self):
        active = getattr(self, "recording", None)
        if not active:
            return
        label, folder = active
        recorder = getattr(self, "window_recording", None)
        if recorder is not None:
            try:
                self.save(label + "-raw-manifest", recorder.stop())
            finally:
                if recorder.process.poll() is not None:
                    self.window_recording = None
                    self.recording = None
            return
        self.call("MiniwowBattleVisualCapture", "End")
        self.wait(lambda: self.call("MiniwowBattleVisualCapture", "Ready").lower() == "true", "raw frame writer closed")
        files = [{"name": path.name, "size": path.stat().st_size,
                  "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}
                 for path in sorted(folder.iterdir()) if path.is_file()]
        self.save(label + "-raw-manifest", {"source": str(folder), "files": files,
                                          "frames": len(list(folder.glob("*.jpg")))})
        self.recording = None

    @contextlib.contextmanager
    def protected_case(self, label):
        self.check_frozen(label + "-frozen-before")
        self.native_guard(label + "-native-before")
        assert self.stopped()
        backup = None
        cache_verified = False
        try:
            self.restore_visible_editor(label)
            self.cli("run", "play")
            self.prepare_game_view()
            self.wait_read(lambda: self.reliability("LoginReady").lower() == "true", "normal Login")
            self.native_guard(label + "-native-before-fixture")
            backup = json.loads(self.probe("Backup"))
            self.save(label + "-backup-reference", backup)
            self.verify_typed_backup(label, backup)
            cache_verified = True
            yield
            console = self.cli("console", "--type", "error", "--count", "100")
            self.save(label + "-normal-console", console)
            assert console["totalCount"] == 0, "A production error remains after this case."
        except BaseException:
            (self.output / (label + "-FAILURE.txt")).write_text(traceback.format_exc(), encoding="utf-8")
            try:
                self.save(label + "-failure-console", self.cli("console", "--type", "error", "--count", "100"))
                self.save(label + "-failure-runtime", json.loads(self.probe("Diagnose")))
            except BaseException:
                (self.output / (label + "-diagnostic-failure.txt")).write_text(traceback.format_exc(), encoding="utf-8")
            raise
        finally:
            if not cache_verified:
                self.cli("run", "pause")
                raise RuntimeError("Pre-fixture guard incomplete; keep paused Editor and archives.")
            self.save(label + "-fixture-preferences", json.loads(self.call("MiniwowChapterProbe", "CapturePreferences")))
            self.probe("Restore")
            fingerprint = json.loads(self.call("MiniwowBattleSessionProbe", "Fingerprint"))
            self.save(label + "-restored-logical", fingerprint)
            assert fingerprint == json.loads(backup["fingerprint"]), "Keep paused Editor: restoration mismatch."
            self.cli("run", "stop")
            self.save(label + "-stopped", self.wait(self.stopped, "both Play flags false", timeout=20))
            self.native_guard(label + "-native-after")
            self.check_frozen(label + "-frozen-after")

    def verify_typed_backup(self, label, backup):
        logical = json.loads((CLIENT / backup["archive"]).read_text(encoding="utf-8-sig"))
        expected = {}
        for name, item in self.native_archive["values"].items():
            key = name.rsplit("_h", 1)[0]
            if not item["present"]:
                continue
            if item["type"] == 4:
                expected[key] = item["value"]
            else:
                assert item["type"] == 3
                value = base64.b64decode(item["value"], validate=True)
                assert value.endswith(b"\0"), "Unexpected native string termination."
                expected[key] = value[:-1].decode("utf-8")
        self.save(label + "-native-cache-comparison", {"passed": logical == expected,
                  "archiveSha256": self.protection["sha256"], "logicalKeys": sorted(logical),
                  "expectedKeys": sorted(expected)})
        assert logical == expected, "Native/cache mismatch before fixture; do not write or stop the Editor."

    def cli(self, *arguments):
        for attempt in range(2):
            result = subprocess.run([str(CLI), "--project", str(CLIENT), "--format", "json", *arguments],
                                    capture_output=True, encoding="utf-8", timeout=120)
            event = {"atUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
                     "arguments": arguments, "exit": result.returncode,
                     "stdout": result.stdout, "stderr": result.stderr}
            with (self.output / "unity.jsonl").open("a", encoding="utf-8") as log:
                log.write(json.dumps(event, ensure_ascii=False) + "\n")
            value = json.loads(result.stdout) if result.stdout.strip() else None
            if value and value.get("error", {}).get("code") == "unauthorized" and attempt == 0:
                # Explicit authorization rejection precedes action execution. No timeout/empty output retry.
                continue
            if not value or not value.get("ok"):
                raise RuntimeError(value or event)
            return value["data"]
        raise AssertionError("Unreachable CLI loop exit")

    def call(self, owner, method, *arguments):
        return self.cli("call", "--invoke-type", owner, "--invoke-member", method,
                        "--args-json", json.dumps(arguments))["returnSummary"]

    def probe(self, method, *arguments):
        return self.call("MiniwowFirstBattleProbe", method, *arguments)

    def reliability(self, method, *arguments):
        return self.call("MiniwowBattleReliabilityProbe", method, *arguments)

    def observe(self):
        return json.loads(self.call("MiniwowBattleSessionProbe", "Observe"))

    def wait(self, predicate, description, timeout=60):
        until = time.monotonic() + timeout
        while time.monotonic() < until:
            value = predicate()
            if value:
                return value
            time.sleep(.3)
        raise RuntimeError("Timed out: " + description)

    def wait_read(self, predicate, description, timeout=60):
        def read():
            try:
                return predicate()
            except RuntimeError:
                # Read-only bridge requests may cross the initial domain reload. Raw attempts remain logged.
                return None
        return self.wait(read, description, timeout)

    def stopped(self):
        state = self.cli("run", "status")
        return state if not state["isPlaying"] and not state.get("isPlayingOrWillChangePlaymode", False) else None

    def click(self, name):
        def try_click():
            try:
                return self.call("MiniwowHospitalProbe", "Click", name).lower() == "true"
            except RuntimeError as error:
                # These diagnostics are raised before pointer dispatch, so waiting and retrying is safe.
                if any(token in str(error) for token in ("Sequence contains no matching element", "is obscured")):
                    return False
                raise
        self.wait(try_click, "real hit-tested " + name)

    def select(self):
        self.call("MiniwowRecruitProbe", "RepeatOpen")
        for button in ("StageClick", "SelectClick", "GatherClick"):
            self.click(button)

    def settle(self, previous=None):
        def read():
            value = self.observe()
            return value if value["attempt"] and value["attempt"] != previous else None
        return self.wait(read, "actual final persisted settlement", timeout=240)

    def town(self, baseline):
        self.click("ContinueClick")
        def read():
            value = self.observe()
            return value if not value["active"] and value["rooms"] == 0 else None
        state = self.wait(read, "real return to town")
        assert state["cameras"] == baseline["cameras"], state
        assert json.loads(state["town"])["homeReady"], state
        self.wait_visible_home()
        return state

    def scenario(self, healthy):
        label = "healthy" if healthy else "weak"
        self.check_frozen(label + "-frozen-before")
        self.native_guard(label + "-native-before")
        assert self.stopped(), "Another process owns or runs Unity."
        backup = None
        cache_verified = False
        try:
            self.restore_visible_editor(label)
            self.cli("run", "play")
            self.prepare_game_view()
            self.wait_read(lambda: self.reliability("LoginReady").lower() == "true", "normal Login Ready")
            self.native_guard(label + "-native-before-fixture")
            backup = json.loads(self.probe("Backup"))
            self.save(label + "-backup-reference", backup)
            self.verify_typed_backup(label, backup)
            cache_verified = True
            self.begin_recording(label + "-actual-battle")
            self.probe("Prepare", healthy)
            self.call("MiniwowSessionProbe", "ClickStart")
            self.wait(lambda: self.reliability("HomeReady").lower() == "true", "normal Home Ready")
            self.wait_visible_home()
            baseline = self.observe()
            self.save(label + "-town-baseline", baseline)
            self.select()
            before = self.observe()
            self.save(label + "-gather-uncommitted", before)
            assert not before["attempt"] and not before["passed"] and before["gold"] == 19000, before
            self.click("DepartClick")
            first = self.settle()
            self.save(label + "-first-settlement", first)
            assert first["wins"] == (3 if healthy else 1) and first["gold"] == 19000, first
            assert bool(first["passed"]) == healthy and first["whistles"] == (3 if healthy else 0), first
            report = json.loads(self.probe("Report"))["battle"]
            self.save(label + "-first-report", report)
            assert report["formatVersion"] == 4, report
            final_health = [lane["encounters"][-1]["rounds"][-1]["actions"][-1]["heroHp"] for lane in report["formation"]]
            assert final_health == ([65, 58, 44] if healthy else [0, 0, 44]), final_health
            self.call("MiniwowBattleSessionProbe", "KeepFirst")
            self.town(baseline)
            if healthy:
                self.select()
                self.click("DepartClick")
                self.wait(lambda: self.observe()["current"], "second battle rooms ready")
                self.click("ContinueClick")
                second = self.settle(first["attempt"])
                second_report = json.loads(self.probe("Report"))["battle"]
                self.save("healthy-second-report", second_report)
                self.save("healthy-second-settlement", second)
                assert second_report["formation"] == report["formation"], "Speed changed deterministic battle data."
                assert second_report["rewardCount"] == 0 and second["whistles"] == 3, second
                late = json.loads(self.call("MiniwowBattleSessionProbe", "LateFirst"))
                self.save("late-A-after-B", late)
                assert not late["accepted"] and json.loads(late["observed"])["attempt"] == second["attempt"], late
                self.town(baseline)
                self.call("MiniwowTaskProbe", "Return")
                self.wait(lambda: self.reliability("LoginReady").lower() == "true", "actual return Login")
                self.call("MiniwowSessionProbe", "ClickStart")
                self.wait(lambda: self.reliability("HomeReady").lower() == "true", "actual re-login Home")
                reloaded = self.observe()
                self.save("actual-relogin-B", reloaded)
                assert reloaded["attempt"] == second["attempt"] and reloaded["gold"] == 19000, reloaded
                self.click("TaskClick")
                self.wait(lambda: self.observe()["gold"] == 19400, "manual400")
                self.probe("RepeatClaim")
                claimed = self.observe()
                self.save("manual400-repeat", claimed)
                assert claimed["gold"] == 19400 and claimed["whistles"] == 3, claimed
                chapter = json.loads(self.call("MiniwowChapterProbe", "Observe"))
                self.save("manual400-chapter-transition", chapter)
                assert chapter["chapter"] == 2 and chapter["tracked"] == 60212, chapter
            else:
                self.select()
                self.click("DepartClick")
                repeated = self.settle(first["attempt"])
                self.save("weak-actual-retry", repeated)
                assert repeated["wins"] == 1 and repeated["gold"] == 19000 and repeated["whistles"] == 0
                assert not repeated["passed"] and not repeated["claimed"]
                self.town(baseline)
                self.probe("RepeatClaim")
                assert self.observe()["gold"] == 19000
            console = self.cli("console", "--type", "error", "--count", "80")
            self.save(label + "-console", console)
            assert console["totalCount"] == 0, console
        except BaseException:
            (self.output / (label + "-FAILURE.txt")).write_text(traceback.format_exc(), encoding="utf-8")
            raise
        finally:
            if not cache_verified:
                self.cli("run", "pause")
                raise RuntimeError("Pre-fixture guard did not complete; keep paused Editor and all archives for root investigation.")
            # Restore failure deliberately prevents Stop and all later cases; retained paused state protects recovery.
            if backup is not None:
                try:
                    self.end_recording()
                finally:
                    self.probe("Restore")
                actual = json.loads(self.call("MiniwowBattleSessionProbe", "Fingerprint"))
                self.save(label + "-restored-logical", actual)
                assert actual == json.loads(backup["fingerprint"]), "Restore mismatch: retain paused Editor and backups."
            self.cli("run", "stop")
            self.save(label + "-stopped", self.wait(self.stopped, "both Play flags false", timeout=20))
            self.native_guard(label + "-native-after")
            self.check_frozen(label + "-frozen-after")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--protection", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--execute", action="store_true", help="Requires explicit Unity ownership handoff in the chat.")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Preparation only. Supply --execute only after explicit reviewer ownership handoff.")
    review = Review(args)
    review.scenario(True)
    review.scenario(False)
    review.save("scoped-result", {"passed": True, "scope": "current battle strong/repeat/lateA/relogin/manual400/weak",
                                   "wholeAcceptanceComplete": False})


if __name__ == "__main__":
    main()
