"""Convert isolated parent-local source geometry for the global visual-ui service input."""
from pathlib import Path
import json
ROOT = Path(__file__).resolve().parent
layout = json.loads((ROOT / "UIHomeSettlementUpgrade.local.json").read_text(encoding="utf8"))
def convert(node, parent_x=0, parent_y=0):
    node["rect"]["x"] += parent_x
    node["rect"]["y"] += parent_y
    for child in node.get("children", []):
        convert(child, node["rect"]["x"], node["rect"]["y"])
for node in layout["nodes"]:
    convert(node)
(ROOT.parent / "UIHomeSettlementUpgrade.json").write_text(json.dumps(layout, ensure_ascii=False, indent=2), encoding="utf8")
print("Prepared global visual document coordinates; actual prefab generation belongs to M.")
