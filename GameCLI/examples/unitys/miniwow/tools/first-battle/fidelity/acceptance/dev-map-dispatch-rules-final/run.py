"""Verify the final accepted pending-power response against config changes without logging into a fixture."""
from pathlib import Path
import importlib.util
import json
import sys

HERE = Path(__file__).resolve().parent
sys.argv = [__file__, "pending-power"]
spec = importlib.util.spec_from_file_location("helpers", HERE.parent / "independent-final2/run.py")
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE
r.start_play()
checkpoint = json.loads(r.probe("Backup"))
r.save("backup", checkpoint)
try:
    result = json.loads(r.call("MiniwowExploreDispatchProbe", "VerifyRules"))
    assert result["passed"] and not result["persistentWrites"]
    assert "accepted pending power survives current configuration mutation" in result["checks"]
    r.save("rules", result)
    r.save("console", r.cli("console", "--type", "error", "--count", "12"))
finally:
    r.restore(checkpoint)
print("final accepted event-power, legacy, arrival identity, return and recovery rules passed")
