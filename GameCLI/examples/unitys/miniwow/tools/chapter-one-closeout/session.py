"""CLI and protected-session primitives shared by development runs; no implicit gameplay staging."""
import datetime
import hashlib
import json
import importlib.util
from pathlib import Path
import subprocess
import time
import protect

ROOT = protect.ROOT
CLIENT = ROOT / "client"


class Session:
    def __init__(self, label):
        self.output = CLIENT / "Library/GameCLI/ChapterOneCloseout" / (datetime.datetime.now().strftime("%Y%m%d-%H%M%S") + "-" + label)
        self.output.mkdir(parents=True, exist_ok=False)
        self.protection = json.loads((CLIENT / "Library/GameCLI/ChapterOneCloseout/active-protection.json").read_text())
        self.backup = None

    def cli(self, *args):
        for attempt in range(2):
            result = subprocess.run([str(CLIENT / "Library/UnityCLI/UnityCLI.exe"), "--project", str(CLIENT),
                                     "--format", "json", *args], capture_output=True, text=True, encoding="utf-8", timeout=120)
            with (self.output / "unity.jsonl").open("a", encoding="utf-8") as output:
                output.write(json.dumps({"utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
                                         "args": args, "stdout": result.stdout, "stderr": result.stderr}, ensure_ascii=False) + "\n")
            value = json.loads(result.stdout) if result.stdout.strip() else None
            if value and value.get("error", {}).get("code") == "unauthorized" and not attempt:
                time.sleep(.2)
                continue
            if not value or not value.get("ok"):
                raise RuntimeError(value or result.stderr)
            return value["data"]

    def call(self, owner, member, *args):
        summary = self.cli("call", "--invoke-type", owner, "--invoke-member", member,
                           "--args-json", json.dumps(args))["returnSummary"]
        if owner == "MiniwowChapterProbe" and member == "ObserveMovies":
            if not hasattr(self, "video_startup_guard"):
                specification = importlib.util.spec_from_file_location(
                    "editor_video_startup", ROOT / "tools/editor-background/video_startup.py")
                module = importlib.util.module_from_spec(specification)
                specification.loader.exec_module(module)
                self.video_startup_guard = module.VideoStartupGuard()
            summary = self.video_startup_guard.observe(self, summary)
        return summary

    def save(self, name, data):
        (self.output / (name + ".json")).write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")

    def wait(self, predicate, description, timeout=60):
        deadline = time.monotonic() + timeout
        while time.monotonic() < deadline:
            value = predicate()
            if value:
                return value
            time.sleep(.3)
        raise RuntimeError("Timed out: " + description)

    def observe(self):
        state = json.loads(self.call("MiniwowChapterProbe", "Observe"))
        if state.get("save", {}).get("recruit", {}).get("pendingHorn", 0):
            self.call("MiniwowChapterProbe", "ObserveMovies")
        with (self.output / "observations.jsonl").open("a", encoding="utf-8") as output:
            output.write(json.dumps(state, ensure_ascii=False) + "\n")
        return state

    def wait_read(self, predicate, description, timeout=60):
        # Domain reload can cancel read-only bridge requests; never apply this to mutation calls.
        def read():
            try:
                return predicate()
            except RuntimeError:
                return None
        return self.wait(read, description, timeout)

    def click(self, name):
        self.wait(lambda: self.call("MiniwowChapterProbe", "ClickButton", name).lower() == "true", "click " + name, 30)
        time.sleep(.25)

    def start(self):
        self.save("native-before", protect.verify(self.protection))
        assert not (CLIENT / "Library/MW024-player-backup.json").exists(), "Unresolved prior backup; preserve it."
        state = self.cli("run", "status")
        assert not state["isPlaying"] and not state["isPlayingOrWillChangePlaymode"]
        # The installed screenshot service restores a minimized native Editor window.
        # VideoPlayer can stay paused in a minimized Editor even while game/audio clocks run.
        self.cli("screenshot", "--dst", str(self.output / "visible-editor-before-play.png"))
        self.cli("run", "play")
        time.sleep(3)
        self.wait_read(lambda: self.cli("run", "status")["isPlaying"], "Play Mode entered")
        self.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
        self.wait_read(lambda: self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true", "normal Login readiness")
        self.backup = json.loads(self.call("MiniwowFirstBattleProbe", "Backup"))
        self.save("typed-backup", self.backup)
        # Native protection guards the untouched legacy namespace independently.
        logical = json.loads((CLIENT / self.backup["archive"]).read_text(encoding="utf-8-sig"))
        live = json.loads(self.call("MiniwowChapterProbe", "CapturePreferences"))
        if logical != live:
            raise RuntimeError("SQLite changed while staging the isolated checkpoint")
        if "typed" in self.protection:
            guarded = json.loads(Path(self.protection["typed"]).read_bytes())
            if self.protection.get("store") != "isolated-sqlite" or guarded != live:
                raise RuntimeError("The retained SQLite checkpoint does not match the current session")
        self.save("sqlite-checkpoint-match", {"passed": True, "native": protect.verify(self.protection)})
        self.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)

    def finish(self):
        if self.backup is not None:
            self.save("fixture-preferences", json.loads(self.call("MiniwowChapterProbe", "CapturePreferences")))
            self.call("MiniwowFirstBattleProbe", "Restore")
            restored = json.loads(self.call("MiniwowBattleSessionProbe", "Fingerprint"))
            assert restored == json.loads(self.backup["fingerprint"]), "Keep paused failure scene; restoration did not match."
            self.save("typed-restored", restored)
        self.cli("run", "stop")
        self.wait(lambda: not (value := self.cli("run", "status"))["isPlaying"]
                  and not value["isPlayingOrWillChangePlaymode"], "Editor fully stopped")
        self.save("native-after", protect.verify(self.protection))
        print("User preferences restored: " + str(self.output), flush=True)

    def capture(self, name):
        target = CLIENT / "Library/MW024" / (name + ".png")
        old = target.stat().st_mtime_ns if target.exists() else 0
        self.call("MiniwowBattleSessionProbe", "Capture", name)
        self.wait(lambda: target.exists() and target.stat().st_mtime_ns != old, "GPU capture " + name)
        data = target.read_bytes()
        (self.output / (name + ".png")).write_bytes(data)
        self.save(name + "-image", {"sha256": hashlib.sha256(data).hexdigest(), "bytes": len(data)})
