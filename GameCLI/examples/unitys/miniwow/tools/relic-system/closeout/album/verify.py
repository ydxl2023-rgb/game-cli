"""Check every shared album cell against the production grayscale GUID after prefab generation."""
from pathlib import Path
import re
import sys

assets = Path(__file__).resolve().parents[4] / "client/Assets"
widgets = assets / "Data/Widgets"
slot = assets / "Scripts/Systems/Manor/UI/UIRelicAlbumSlot.cs.meta"
guid = re.search(r"(?m)^guid: (\w+)$", slot.read_text()).group(1)
material = "ae66293bfe69df54ca0498c4b52ba5ca"
expected = {"AlbumCard": 1, "AlbumSet": 3, "Album": 3, "Draw": 23}
if material not in (widgets / "Explore/ExploreLevelGrayscale.mat.meta").read_text():
    raise ValueError("Explore material identity changed")
passed = True
for name, count in expected.items():
    path = widgets / "Relic" / ("UIRelic" + name + ".prefab")
    cells = [item for item in path.read_text(encoding="utf-8").split("\n--- !u!") if guid in item]
    bound = sum(bool(re.search(r"(?m)^  unownedMaterial: \{fileID: 2100000, guid: " + material
                                + r", type: 2\}$", cell)) for cell in cells)
    print(path.name, "bound", bound, "total", len(cells), "expected", count)
    passed &= len(cells) == bound == count
sys.exit(0 if passed else 1)
