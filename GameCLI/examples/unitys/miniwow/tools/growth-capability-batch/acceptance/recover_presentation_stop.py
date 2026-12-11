"""Safety-only recovery of the interrupted 195318 session. No desktop or gameplay intentions."""
import argparse
import base64
import hashlib
import json
from pathlib import Path
from types import SimpleNamespace
from run_growth import GrowthReview, ROOT, purchase_module


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--execute-safety-recovery", action="store_true")
args = parser.parse_args()
assert args.execute_safety_recovery
run = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-195318-party-growth-current-presentation-boundaries-hero139"
protection = ROOT / "client/Library/GameCLI/GrowthCapability/20261207-1930-candidate03-current-user-protected/protection.json"
manifest = ROOT / "client/Library/GameCLI/GrowthCapability/candidate03/manifest.json"
output = ROOT / "client/Library/GameCLI/GrowthCapability/escape-safety/r01"
output.mkdir(exist_ok=False)
review = object.__new__(GrowthReview)
review.output = output
review.serial = 0
review.recording = None
review.protection = json.loads((run / "protection.json").read_text(encoding="utf-8"))
review.original_protection = json.loads(protection.read_text(encoding="utf-8"))
review.backup = json.loads((run / "typed-backup.json").read_text(encoding="utf-8"))
review.arguments = SimpleNamespace(protection=protection)
review.save("scope", {"safetyRecoveryOnly": True, "desktopInput": False, "gameplayIntentions": False,
    "sourceRun": str(run), "soleRestorationSource": str(protection), "newUserProtectionCreated": False})
review.save("forensic-native-before-any-recovery", purchase_module.module.namespace())
review.save("candidate-before", purchase_module.module.check_manifest(manifest))
target = json.loads((protection.parent / "full-native-namespace-stopped.json").read_text(encoding="utf-8"))
for name, record in [("1930", review.original_protection), ("run-start", review.protection)]:
    archive = Path(record["archive"])
    assert archive.read_bytes() == Path(record["mirror"]).read_bytes()
    assert digest(archive) == record["sha256"]
    review.save("verified-dual-archive-" + name, {"sha256": record["sha256"], "archive": str(archive)})
assert json.loads(Path(review.protection["archive"]).read_text())["values"] == json.loads(
    Path(review.original_protection["archive"]).read_text())["values"]
active = ROOT / "client/Library/MW024-player-backup.json"
typed_archive = ROOT / "client" / review.backup["archive"]
assert json.loads(active.read_text(encoding="utf-8-sig")) == json.loads(typed_archive.read_text(encoding="utf-8-sig"))
typed = json.loads(typed_archive.read_text(encoding="utf-8-sig"))
for name, row in target.items():
    key = name.rsplit("_h", 1)[0]
    if key in typed:
        expected = base64.b64decode(row["value"]).rstrip(b"\0").decode("utf-8") if row["type"] == 3 else row["value"]
        assert typed[key] == expected
review.save("verified-active-original-backup", {"path": str(active), "sha256": digest(active),
    "typedArchive": str(typed_archive), "equalsOriginalProtectedGameplay": True})
status = review.wait_read(lambda: value if (value := review.cli("run", "status"))["isPlaying"]
    == value["isPlayingOrWillChangePlaymode"] else None, "stable Editor for safety-only recovery", 180)
review.save("forensic-editor-status", status)
assert status["isPlaying"], "Do not start a new Play session without a separately reviewed cache recovery."
current = json.loads(review.call("MiniwowChapterProbe", "CapturePreferences"))
review.save("forensic-typed-current-test-state-not-a-restoration-source", current)
fixture = json.loads((run / "declared-resource-zero-boundary-input.json").read_text(encoding="utf-8"))
assert current == fixture, "Current progress differs from the installed test fixture: preserve and ask M before restoring."
runtime = json.loads(review.call("MiniwowRuntimeProbe", "Snapshot"))
login = review.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true"
review.save("forensic-login-runtime", {"loginReady": login, "runtime": runtime,
    "currentEqualsInstalledDeclaredFixture": True})
if not login:
    review.return_login("safety-only restoration following the user's Computer Use stop")
assert not json.loads(review.call("MiniwowRuntimeProbe", "Snapshot"))["instances"]
review.save("stopped-writes-runtime-before-cache-restore", json.loads(review.call("MiniwowRuntimeProbe", "Snapshot")))
# Directly use the existing parent restoration sequence; skip DungeonReview's native-window screenshot.
purchase_module.module.EarlyReview.restore_latest(review)
review.save("final-editor-status", review.cli("run", "status"))
review.save("candidate-after", purchase_module.module.check_manifest(manifest))
actual = purchase_module.module.namespace()
review.save("final-full-native-namespace", actual)
assert actual == target and not active.exists()
final = review.cli("run", "status")
assert not final["isPlaying"] and not final["isPlayingOrWillChangePlaymode"]
if final["isPaused"]:
    review.cli("run", "resume")
final = review.cli("run", "status")
review.save("safety-recovery-result", {"exact1930NamespaceRestored": actual == target,
    "namespaceSha256": digest(protection.parent / "full-native-namespace-stopped.json"),
    "values": len(actual), "activeBackup": active.exists(), "editor": final,
    "desktopOperations": False, "businessTestsResumed": False})
print(json.dumps({"output": str(output), "exactNamespaceRestored": True, "values": len(actual), "editor": final}))
