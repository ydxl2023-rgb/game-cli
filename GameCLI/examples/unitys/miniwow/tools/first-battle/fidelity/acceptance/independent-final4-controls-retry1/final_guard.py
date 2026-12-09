"""Preserve the exact pre-test native bytes after normal Editor exit, then verify independently."""
from pathlib import Path
import hashlib
import importlib.util
import json
import subprocess
import sys
import time

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[4]
CLIENT = ROOT / "client"
GUARD = ROOT / "tools/first-battle/fidelity/exact/native_prefs_guard.py"
spec = importlib.util.spec_from_file_location("native_guard", GUARD)
guard = importlib.util.module_from_spec(spec)
spec.loader.exec_module(guard)
before = json.loads((HERE / "native-observation-before.json").read_text(encoding="utf8"))


def save(name, value):
    (HERE / (name + ".json")).write_text(json.dumps(value, indent=2), encoding="utf8")


def invoke(action, archive, mirror, digest=None):
    command = [sys.executable, str(GUARD), action, str(archive), str(mirror)]
    if digest:
        command += ["--expected-sha", digest]
    result = subprocess.run(command, capture_output=True, text=True, check=False)
    save("external-" + action, {"command": command, "exitCode": result.returncode,
                               "stdout": result.stdout, "stderr": result.stderr})
    result.check_returncode()
    return json.loads(result.stdout)


save("native-observation-before-exit", {"sid": guard.current_sid(), "registryPath": guard.REGISTRY_PATH,
                                       "values": guard.values(), "unityProcesses": guard.unity_processes()})
(CLIENT / "Library/MW024/rebuild.request").write_text("exit-for-prefs-guard", encoding="utf8")
deadline = time.monotonic() + 40
while guard.unity_processes():
    if time.monotonic() > deadline:
        raise TimeoutError("Editor did not exit normally")
    time.sleep(.2)
current = guard.values()
save("native-observation-after-exit", {"sid": guard.current_sid(), "registryPath": guard.REGISTRY_PATH,
                                      "values": current, "unityProcesses": []})
equal = current == before["values"]
save("native-exit-comparison", {"matchesExactPreTestBytes": equal,
                                "source": "native-observation-before.json"})
if not equal:
    intent = dict(before)
    intent["purpose"] = "restore-exact-state-observed-before-final4-controls-retry1"
    intent["originalAccountRecovered"] = False
    raw = (json.dumps(intent, indent=2) + "\n").encode("utf8")
    first = HERE / "restore-d4b-intent.json"
    second = ROOT / "tools/first-battle/fidelity/exact/guard/restore-d4b-intent-final4.json"
    first.write_bytes(raw)
    with second.open("xb") as stream:
        stream.write(raw)
    invoke("restore", first, second, hashlib.sha256(raw).hexdigest())
if guard.values() != before["values"]:
    raise RuntimeError("Exact pre-test native bytes were not restored")
archive = CLIENT / "Library/MW024Guard/native-d4b-final4-20261201.json"
mirror = ROOT / "tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json"
snapshot = invoke("snapshot", archive, mirror)
digest = hashlib.sha256(archive.read_bytes()).hexdigest()
if guard.unity_processes():
    raise RuntimeError("Editor restarted before external verification")
verified = invoke("verify", archive, mirror, digest)
old = CLIENT / "Library/MW024Guard/native-candidate-1.json"
old_mirror = ROOT / "tools/first-battle/fidelity/exact/guard/native-candidate-1.json"
old_digest = hashlib.sha256(old.read_bytes()).hexdigest()
assert old.read_bytes() == old_mirror.read_bytes()
assert old_digest == "5d700305bd13e3997ed89dc9b6c630613267e325d0ac7412b2e908b841580e05"
save("final-external-guard", {"verified": verified["verified"], "originalAccountRecovered": False,
                              "source": "exact pre-test d4b native observation; cause of prior extra receipt unknown",
                              "restorationNeededAfterExit": not equal,
                              "archive": str(archive), "mirror": str(mirror), "archiveSha256": digest,
                              "oldArchivePreservedSha256": old_digest, "unityProcesses": []})
print(json.dumps({"verified": True, "archiveSha256": digest, "restorationNeededAfterExit": not equal}))
