"""M-only scoped native buyer-row installation, preserving the existing page authoring."""
import argparse
import json
from pathlib import Path
import time
from configure import ROOT, cli

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("input", type=Path)
parser.add_argument("--log", type=Path, required=True)
arguments = parser.parse_args()
assert not cli("run", "status")["isPlaying"]
results = [cli("compile", "--wait")]
errors = cli("console", "--type", "error", "--count", "40")
assert errors["totalCount"] == 0, errors
folder = arguments.input.resolve()
prefab = "Assets/Data/Widgets/Common/Micros/UIBlacksmithHero.prefab"
command = ["ugui", "UIBlacksmithHero", "--json", str(folder / "UIBlacksmithHero.json"),
           "--manifest", str(folder / "UIBlacksmithHero.materials.json"), "--prefab", prefab,
           "--no-scene-replace"]
results.append(cli(*command, "--dry-run"))
assert not results[-1].get("issues"), results[-1]
results.append(cli(*command))
request = ROOT / "tools/multi-party-battle"
result = request / "setup-result.json"
result.unlink(missing_ok=True)
(request / "setup.request").write_text('{"operation":"equipment"}', encoding="utf8")
deadline = time.monotonic() + 50
while not result.exists():
    assert time.monotonic() < deadline, "Native setup timed out"
    time.sleep(.2)
results.append(json.loads(result.read_text(encoding="utf8")))
assert results[-1]["ok"], results[-1]
command = ["widget-metadata", "UIBlacksmithHero", "--vm", "VMBlacksmithHero", "--prefab", prefab]
results.append(cli(*command, "--dry-run"))
assert not results[-1].get("issues"), results[-1]
results.append(cli(*command))
results.append(cli("console", "--type", "error", "--count", "40"))
assert results[-1]["totalCount"] == 0, results[-1]
results.append(cli("save"))
arguments.log.write_text(json.dumps(results, ensure_ascii=False, indent=2), encoding="utf8")
print(json.dumps({"installed": True, "log": str(arguments.log)}))
