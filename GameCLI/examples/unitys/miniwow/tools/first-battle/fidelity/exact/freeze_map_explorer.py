"""Verify repeated native explorer authoring and freeze the intermediate independent-review candidate."""
from pathlib import Path
import hashlib
import json

from editor_request import request

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


baseline = json.loads((HERE / "CANDIDATE-native-final9.json").read_text(encoding="utf8"))
paths = {ROOT / item["path"] for item in baseline["files"]}
for folder in ("client/Assets/Scripts/Systems/Explore", "client/Assets/Scripts/Systems/BattleEntry",
               "client/Assets/Editor", "client/Assets/Data/Widgets/BattleEntry/MapExplorer"):
    paths.update(path for path in (ROOT / folder).rglob("*") if path.is_file())
    meta = ROOT / (folder + ".meta")
    if meta.exists():
        paths.add(meta)
for path in (ROOT / "client/Assets/Data/Widgets/Common/Icons").glob("*"):
    if path.is_file():
        paths.add(path)
paths.update(path for path in (HERE / "map-explorer-assets").rglob("*") if path.is_file())
for name in ("prepare_map_explorer_assets.py", "prepare_map_explorer_binding.py",
             "MAP-EXPLORER-IMPLEMENTATION.md", "map-profile-source.json"):
    paths.add(HERE / name)
before = {path.relative_to(ROOT).as_posix(): digest(path) for path in sorted(paths)}
request("map-explorer", HERE / "map-explorer-repeat-review.json")
after = {path.relative_to(ROOT).as_posix(): digest(path) for path in sorted(paths)}
changed = [path for path in before if before[path] != after[path]]
(HERE / "map-explorer-repeat-check.json").write_text(json.dumps({"changed": changed,
    "fileCount": len(paths), "beforePrefabSha256": before["client/Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab"],
    "afterPrefabSha256": after["client/Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab"]}, indent=2), encoding="utf8")
if changed:
    raise RuntimeError("Repeated explorer authoring is not stable: " + str(changed))
candidate = {"label": "native-final10-intermediate-actual-intro-map-projection-native-explorer-ui",
             "originalAccountRecovered": False,
             "partialPresentation": [
                 "Actual multi-hero dispatch and durable state/stamina owners remain unfinished",
                 "Only actual introductory excursion is projected; three-marker samples are synthetic UI evidence",
                 "Complete original active-event-detail and return presentation remain unfinished",
                 "CurveSampler unavailable; introductory path projection is explicitly a local adapter",
                 "Portal/iris exact phase comparison remains incomplete",
                 "Complete combat VFX frame equivalence remains incomplete",
                 "Non-reference aspect close-button layout limitation remains"],
             "files": [{"path": path, "sha256": value} for path, value in after.items()]}
destination = HERE / "CANDIDATE-native-final10.json"
destination.write_text(json.dumps(candidate, indent=2), encoding="utf8")
print(json.dumps({"files": len(paths), "sha256": digest(destination), "repeatChanged": changed}))
