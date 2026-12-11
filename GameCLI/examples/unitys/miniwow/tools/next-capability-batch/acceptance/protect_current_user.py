"""Capture this run's current user before tests, using the existing safe Return/Stop path.

Default is an offline description. --capture requires M's exclusive Unity lease.
This utility never starts Play, loads a test input, restores data, or writes registry values.
"""
import argparse
import base64
import datetime
import hashlib
import importlib.util
import json
from pathlib import Path
import subprocess
import time

ROOT = Path(__file__).resolve().parents[3]
CLIENT = ROOT / "client"
CLI = CLIENT / "Library/UnityCLI/UnityCLI.exe"


def namespace():
    import winreg

    result = {}
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\Unity\UnityEditor\GameCLI\Miniwow") as key:
        for index in range(winreg.QueryInfoKey(key)[1]):
            name, value, kind = winreg.EnumValue(key, index)
            result[name] = {"type": kind, "value": base64.b64encode(value).decode() if isinstance(value, bytes) else value}
    return result


class Protection:
    def __init__(self, output):
        self.output = output.resolve()
        self.mirror = Path(__file__).resolve().parent / "local-backups" / self.output.name
        if self.output == self.mirror.resolve():
            raise ValueError("Use distinct archive and mirror directories.")
        self.output.mkdir(parents=True, exist_ok=False)
        self.mirror.mkdir(parents=True, exist_ok=False)
        self.files = []

    def save(self, name, data):
        raw = (json.dumps(data, indent=2, ensure_ascii=False) + "\n").encode("utf-8")
        paths = [directory / name for directory in [self.output, self.mirror]]
        for path in paths:
            with path.open("xb") as stream:
                stream.write(raw)
        assert paths[0].read_bytes() == paths[1].read_bytes()
        self.files.append({"archive": str(paths[0]), "mirror": str(paths[1]),
                           "sha256": hashlib.sha256(raw).hexdigest()})
        return data

    def cli(self, *args):
        process = subprocess.run([str(CLI), "--project", str(CLIENT), "--format", "json", *args],
                                 capture_output=True, encoding="utf-8", timeout=60)
        with (self.output / "unity.jsonl").open("a", encoding="utf-8") as stream:
            stream.write(json.dumps({"args": args, "exitCode": process.returncode,
                                     "stdout": process.stdout, "stderr": process.stderr}) + "\n")
        response = json.loads(process.stdout)
        if process.returncode != 0 or not response.get("ok"):
            raise RuntimeError(response)
        return response["data"]

    def call(self, owner, member):
        return self.cli("call", "--invoke-type", owner, "--invoke-member", member,
                        "--args-json", "[]")["returnSummary"]

    def wait_login(self):
        deadline = time.monotonic() + 45
        while time.monotonic() < deadline:
            if self.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true":
                runtime = json.loads(self.call("MiniwowRuntimeProbe", "Snapshot"))
                if runtime["registered"] == 0 and not runtime["instances"]:
                    return runtime
            time.sleep(.25)
        raise RuntimeError("Normal Return did not release Home and reach Login; preserve captures and stop tests.")

    def capture(self):
        status = self.save("play-status-before.json", self.cli("run", "status"))
        if status["isPlayingOrWillChangePlaymode"] != status["isPlaying"]:
            raise RuntimeError("Editor is changing Play mode; wait for stability before capture.")
        self.save("full-native-namespace-before.json", namespace())
        if status["isPlaying"]:
            self.save("typed-before.json", json.loads(self.call("MiniwowChapterProbe", "CapturePreferences")))
            session = self.save("live-session-before.json", json.loads(self.call("MiniwowSessionProbe", "Snapshot")))
            self.save("live-runtime-before.json", json.loads(self.call("MiniwowRuntimeProbe", "Snapshot")))
            if self.call("MiniwowPrebattleProbe", "IsOpeningReady").lower() == "true":
                self.save("live-business-before.json", json.loads(self.call("MiniwowChapterProbe", "Observe")))
            else:
                self.save("live-business-before.json", {"status": "not-applicable", "reason": "No ready Home opening widget; session/runtime and typed preferences captured."})
            if session["phase"] != "Login":
                assert self.call("MiniwowSessionProbe", "Return").lower() == "true"
            self.save("runtime-after-normal-return.json", self.wait_login())
            self.save("typed-after-normal-return.json", json.loads(self.call("MiniwowChapterProbe", "CapturePreferences")))
            self.cli("run", "stop")
            deadline = time.monotonic() + 30
            while time.monotonic() < deadline:
                stopped = self.cli("run", "status")
                if not stopped["isPlaying"] and not stopped["isPlayingOrWillChangePlaymode"]:
                    break
                time.sleep(.25)
            else:
                raise RuntimeError("Stop did not complete; preserve captures and do not test.")
        else:
            self.save("typed-before.json", {"status": "not-applicable", "reason": "Already stopped; do not start Play or initialize PlayerPrefs merely to capture live typed data."})
            self.save("live-session-before.json", {"status": "not-applicable", "reason": "Already stopped; no live player session."})
        self.save("play-status-stopped.json", self.cli("run", "status"))
        stopped_native = self.save("full-native-namespace-stopped.json", namespace())
        spec = importlib.util.spec_from_file_location("existing_user_protection", ROOT / "tools/chapter-one-closeout/protect.py")
        protect = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(protect)
        record = protect.capture()
        self.save("protection.json", record)
        assert namespace() == stopped_native, "Native preferences changed during capture; do not test."
        verified = protect.verify(record)
        result = {"capturedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
                  "initiallyPlaying": status["isPlaying"], "existingProtectionVerified": verified,
                  "nativeNamespaceValues": len(stopped_native), "files": self.files.copy(),
                  "restorationTarget": str(self.output / "full-native-namespace-stopped.json"),
                  "testInputLoaded": False, "registryValuesWritten": False}
        self.save("capture-summary.json", result)
        return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--capture", action="store_true")
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    if args.capture:
        if args.output is None:
            parser.error("--capture requires a fresh --output directory under client/Library.")
        if not args.output.resolve().is_relative_to((CLIENT / "Library").resolve()):
            parser.error("Protection output must stay under this client's ignored Library directory.")
        print(json.dumps(Protection(args.output).capture(), indent=2))
    else:
        print(json.dumps({"offlineOnly": True, "unityAccessed": False,
                          "sequence": ["read status", "capture native", "if Play: typed/live, normal Return, typed, Stop", "full stopped namespace", "existing protect.capture", "verify dual backups and native stability"]}))
