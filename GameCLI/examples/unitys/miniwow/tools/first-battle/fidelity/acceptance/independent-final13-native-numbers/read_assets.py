"""Read real prefab bindings in the CLI-required Play context without login or fixture preparation."""
from pathlib import Path
import importlib.util
import json
import subprocess
import sys

HERE = Path(__file__).resolve().parent
sys.argv = [__file__, "assets"]
spec = importlib.util.spec_from_file_location("protected", HERE.parent / "independent-final2/run.py")
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE


def guard(label):
    command = [sys.executable, str(r.ROOT / "tools/first-battle/fidelity/exact/native_prefs_guard.py"), "verify", str(r.CLIENT / "Library/MW024Guard/native-d4b-final4-20261201.json"), str(r.ROOT / "tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json"), "--expected-sha", "53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635"]
    result = subprocess.run(command, capture_output=True, encoding="utf8")
    r.save(label, {"exit": result.returncode, "stdout": result.stdout, "stderr": result.stderr})
    assert result.returncode == 0


guard("native-before")
r.start_play()
r.call("MiniwowHomeProbe", "SetResolution", 1080, 2400)
checkpoint = json.loads(r.probe("Backup"))
r.save("backup", checkpoint)
try:
    r.call("System.Reflection.Assembly", "LoadFrom", str(HERE / "IndependentNumberAssets.dll"))
    result = json.loads(r.call("IndependentNumberAssets", "Inspect"))
    r.save("actual-prefab-bindings", result)
    errors = r.cli("console", "--type", "error", "--count", "12")
    r.save("console", errors)
    assert errors["totalCount"] == 0
    print(json.dumps([{"style": item["style"], "graphics": [(g["type"], g["rectSize"], g["textureSize"], g["canvasRenderer"]) for g in item["graphics"]]} for item in result]))
finally:
    r.restore(checkpoint)
    assert r.cli("run", "status")["isPlaying"] is False
    guard("native-after")
