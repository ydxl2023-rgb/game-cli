"""Protect the current user's live typed state and full native namespace before hospital work.

Run only under the shared Unity lease. No replay, key deletion, fixture, or business
write is performed. The only lifecycle mutation is normal Return followed by Stop.
"""
import argparse
import base64
import datetime
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import subprocess
import time
import winreg

ROOT = Path(__file__).resolve().parents[3]
SPEC = importlib.util.spec_from_file_location("inn_existing_protection", ROOT / "tools/chapter-one-closeout/protect.py")
PROTECT = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(PROTECT)
REGISTRY = r"Software\Unity\UnityEditor\GameCLI\Miniwow"


def namespace():
    result = {}
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER, REGISTRY) as key:
        for index in range(winreg.QueryInfoKey(key)[1]):
            name, value, kind = winreg.EnumValue(key, index)
            result[name] = {"type": kind,
                "value": base64.b64encode(value).decode("ascii") if isinstance(value, bytes) else value}
    return result


def canonical(value):
    return json.dumps(value, ensure_ascii=False, sort_keys=True, separators=(",", ":")).encode("utf-8")


def digest(raw):
    return hashlib.sha256(raw).hexdigest()


def typed_native(native):
    result = {}
    expected = {"home.homeentity.village", "home.homeentity.opening", "task.taskcollectionentity.chapterid"}
    for name, row in native.items():
        key = name.rsplit("_h", 1)[0]
        if key not in expected:
            continue
        result[key] = base64.b64decode(row["value"]).rstrip(b"\0").decode("utf-8") \
            if row["type"] == winreg.REG_BINARY else row["value"]
    return result


def protect_current_user():
    token = datetime.datetime.now(datetime.timezone.utc).strftime("%Y%m%d-%H%M%SZ")
    output = ROOT / "client/Library/GameCLI/HospitalSystem" / (token + "-current-user-protected")
    mirror = ROOT / "client/Library/GameCLI/HospitalSystem/protection-mirror" / output.name
    output.mkdir(parents=True, exist_ok=False)
    mirror.mkdir(parents=True, exist_ok=False)
    written = {}

    def save(name, value):
        raw = (json.dumps(value, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
        for directory in [output, mirror]:
            with (directory / name).open("xb") as stream:
                stream.write(raw)
        assert (output / name).read_bytes() == (mirror / name).read_bytes()
        written[name] = {"bytes": len(raw), "sha256": digest(raw)}
        return value

    def cli(*args):
        environment = dict(os.environ)
        environment["UNITYCLI_REQUEST_TIMEOUT_SECONDS"] = "180"
        process = subprocess.run([str(ROOT / "client/Library/UnityCLI/UnityCLI.exe"), "--project",
            str(ROOT / "client"), "--format", "json", *args], capture_output=True, text=True,
            encoding="utf-8", timeout=220, env=environment)
        raw = {"utc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "args": args,
            "exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr}
        for directory in [output, mirror]:
            with (directory / "unity.jsonl").open("a", encoding="utf-8") as stream:
                stream.write(json.dumps(raw, ensure_ascii=False) + "\n")
        value = json.loads(process.stdout) if process.stdout.strip() else None
        assert process.returncode == 0 and value and value.get("ok"), raw
        return value["data"]

    def call(owner, member):
        return cli("call", "--invoke-type", owner, "--invoke-member", member,
            "--args-json", "[]")["returnSummary"]

    def wait(predicate, reason, timeout=55):
        end = time.monotonic() + timeout
        while time.monotonic() < end:
            result = predicate()
            if result:
                return result
            time.sleep(.4)
        raise RuntimeError(reason)

    status = save("editor-before.json", cli("run", "status"))
    save("full-native-namespace-live-before.json", namespace())
    if status["isPlaying"]:
        typed_before = json.loads(call("MiniwowChapterProbe", "CapturePreferences"))
        runtime = json.loads(call("MiniwowRuntimeProbe", "Snapshot"))
    else:
        typed_before = json.loads(call("MiniwowChapterProbe", "CapturePreferences"))
        runtime = {"source": "Editor already stopped; no runtime call or Play was performed."}
    save("typed-live-before-normal-return.json", typed_before)
    save("runtime-before-normal-return.json", runtime)
    session_absent = False
    if status["isPlaying"]:
        if call("MiniwowPrebattleProbe", "IsLoginReady").lower() != "true":
            try:
                assert call("MiniwowSessionProbe", "Return").lower() == "true"
            except AssertionError as error:
                failure = error.args[0] if error.args and isinstance(error.args[0], dict) else {}
                response = json.loads(failure.get("stdout", "{}"))
                if response.get("error", {}).get("message") != \
                        "The given key 'GamePlugin' was not present in the dictionary.":
                    raise
                assert runtime == {"registered": 0, "instances": []}
                assert json.loads(call("MiniwowRuntimeProbe", "Snapshot")) == runtime
                session_absent = True
                save("no-installed-session-normal-return-unavailable.json", {
                    "reason": "GamePlugin dictionary has no installed GamePlugin; no Home runtime exists.",
                    "normalReturnError": str(error), "runtime": runtime,
                    "action": "Stop the already inactive business session without starting or changing gameplay."})
        if not session_absent:
            wait(lambda: call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true", "normal Login did not finish")
        wait(lambda: not json.loads(call("MiniwowRuntimeProbe", "Snapshot"))["instances"],
            "normal runtime shutdown did not finish")
    save("runtime-after-normal-return.json",
         json.loads(call("MiniwowRuntimeProbe", "Snapshot")) if status["isPlaying"] else runtime)
    typed = save("typed-after-normal-return.json",
                 json.loads(call("MiniwowChapterProbe", "CapturePreferences"))
                 if status["isPlaying"] else typed_before)
    save("full-native-namespace-after-normal-return.json", namespace())
    if status["isPlaying"] or status["isPlayingOrWillChangePlaymode"]:
        cli("run", "stop")
    stopped = wait(lambda: value if not (value := cli("run", "status"))["isPlaying"]
        and not value["isPlayingOrWillChangePlaymode"] else None, "Editor did not stop")
    if stopped["isPaused"]:
        cli("run", "resume")
        stopped = cli("run", "status")
    save("editor-stopped.json", stopped)
    native = save("full-native-namespace-stopped.json", namespace())
    assert namespace() == native, "Native preferences changed during stopped capture."
    stopped_typed = json.loads(call("MiniwowChapterProbe", "CapturePreferences"))
    save("typed-user-stopped.json", stopped_typed)
    assert typed == stopped_typed, "SQLite checkpoint changed across Stop."
    identity = json.loads((ROOT / "client/ProjectSettings/GameCLIProject.json").read_text(encoding="utf-8-sig"))
    archive = save("native-original.json", {"purpose": "current-user-before-complete-hospital-system",
        "identity": identity, "companyName": PROTECT.COMPANY, "productName": PROTECT.PRODUCT,
        "sid": PROTECT.GUARD.current_sid(), "registryPath": REGISTRY,
        "capturedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "values": PROTECT.GUARD.values()})
    record = save("protection.json", {"store": "isolated-sqlite", "archive": str(output / "native-original.json"),
        "mirror": str(mirror / "native-original.json"), "sha256": written["native-original.json"]["sha256"],
        "capturedUtc": archive["capturedUtc"], "nativeValuesStable": namespace() == native,
        "completeNamespace": str(output / "full-native-namespace-stopped.json"),
        "completeNamespaceMirror": str(mirror / "full-native-namespace-stopped.json"),
        "completeNamespaceSha256": written["full-native-namespace-stopped.json"]["sha256"],
        "completeNamespaceCanonicalSha256": digest(canonical(native)),
        "typed": str(output / "typed-user-stopped.json"), "typedMirror": str(mirror / "typed-user-stopped.json"),
        "typedSha256": written["typed-user-stopped.json"]["sha256"]})
    live = json.loads((output / "full-native-namespace-live-before.json").read_text(encoding="utf-8"))
    changed = [name for name in set(live) | set(native) if live.get(name) != native.get(name)]
    save("capture-summary.json", {"source": str(output), "mirror": str(mirror), "soleProtection": record,
        "completeNamespaceValues": len(native), "liveToStoppedChangedNames": sorted(changed),
        "normalShutdownOnly": True, "businessOrFixtureWrites": False, "sessionWasNotInstalled": session_absent,
        "typedAfterReturnMatchesStoppedSqlite": True, "exactThreeKeyProtection": PROTECT.verify(record),
        "activeBackup": (ROOT / "client/Library/MW024-player-backup.json").exists(),
        "editor": stopped, "filesBeforeSummary": written})
    return {"output": str(output), "mirror": str(mirror), "values": len(native),
        "liveToStoppedChangedNames": sorted(changed), "protection": str(output / "protection.json"),
        "stopped": stopped, "namespaceCanonicalSha256": digest(canonical(native))}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--execute-protection-under-unity-lease", action="store_true")
    args = parser.parse_args()
    assert args.execute_protection_under_unity_lease, "M must transfer the Unity lease before protection."
    print(json.dumps(protect_current_user(), ensure_ascii=False))
