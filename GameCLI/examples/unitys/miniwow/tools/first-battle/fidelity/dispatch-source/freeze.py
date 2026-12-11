"""Freeze the actual-dispatch candidate without changing Unity or any game state."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
EXACT = HERE.parent / "exact"
baseline = json.loads((EXACT / "CANDIDATE-native-final10.json").read_text(encoding="utf8"))
paths = {ROOT / row["path"] for row in baseline["files"]}
for folder in ("client/Assets/Scripts", "client/Assets/Editor", "client/Assets/Data/Jsons/Excels"):
    paths.update(path for path in (ROOT / folder).rglob("*") if path.is_file())
paths.update(path for path in HERE.rglob("*") if path.is_file() and "__pycache__" not in path.parts)
paths.update(ROOT / name for name in ("config/propExploreDispatch.xlsx", "tools/town/export-scene-config.ps1",
    "tools/first-battle/fidelity/acceptance/dev-map-dispatch-1/run.py",
    "tools/first-battle/fidelity/acceptance/dev-map-dispatch-rules-final/run.py"))
candidate = {
    "label": "native-final11-actual-multi-hero-dispatch-native-power-and-route-isolation",
    "originalAccountRecovered": False,
    "partialPresentation": [
        "Local gathering-event subset and one-point power cost are explicit offline policy, not recovered server code",
        "Direct quadratic interpolation is not proven identical to the unavailable external CurveSampler",
        "Native map recommended-item tier labels/backing remain a newly confirmed visible difference",
        "Exact portal/iris event-aligned phase acceptance remains incomplete",
        "Complete attack/hit/VFX frame equivalence remains incomplete",
        "Non-reference aspect close-button layout limitation remains"
    ],
    "files": [{"path": path.relative_to(ROOT).as_posix(),
               "sha256": hashlib.sha256(path.read_bytes()).hexdigest()} for path in sorted(paths)]
}
target = EXACT / "CANDIDATE-native-final11.json"
target.write_text(json.dumps(candidate, indent=2), encoding="utf8")
print(json.dumps({"files": len(candidate["files"]), "sha256": hashlib.sha256(target.read_bytes()).hexdigest()}))
