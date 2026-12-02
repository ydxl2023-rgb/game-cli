"""Restore source atlas padding for the map's native dispatch decorations."""
from pathlib import Path
import hashlib
import json
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
SOURCE = ROOT / "extracted-resources/fairygui"
OUTPUT = HERE / "map-native-assets"
OUTPUT.mkdir(exist_ok=True)
ASSETS = {
    "MapLevelShield.png": "CommonIcon/yxpz_icon_1.png",
    "MapEmptyDispatch.png": "Level/images/expl_bg_38.png",
    "MapSelectedDispatch.png": "Common/images/common_bg_4_5.png",
    "MapTrade0.png": "CommonIcon/zhiye_01.png",
    "MapTrade1.png": "CommonIcon/zhiye_06.png",
    "MapTrade2.png": "CommonIcon/zhiye_03.png",
    "MapTrade3.png": "CommonIcon/zhiye_04.png",
    "MapTrade4.png": "CommonIcon/zhiye_05.png",
    "MapBossShadow.png": "Level/images/common_bg_27.png",
    "MapBossBeam.png": "Level/images/expl_icon_42_6.png",
    "MapBossIcon.png": "Level/icons/expl_icon_41_1.png",
    "MapBossNameBacking.png": "Common/images/common_bg_6_8.png",
    "MapBossStageBacking.png": "Level/images/n42.png",
}
evidence = []
for name, relative in ASSETS.items():
    source = SOURCE / relative
    metadata = json.loads(source.with_suffix(".json").read_text(encoding="utf8"))["sprite"]
    with Image.open(source) as image:
        native = Image.new("RGBA", tuple(metadata["original_size"]))
        native.alpha_composite(image.convert("RGBA"), tuple(metadata["offset"]))
        native.save(OUTPUT / name)
    evidence.append(dict(source=relative, sourceSha256=hashlib.sha256(source.read_bytes()).hexdigest(),
                         size=metadata["original_size"], offset=metadata["offset"], output=name,
                         outputSha256=hashlib.sha256((OUTPUT / name).read_bytes()).hexdigest()))
(OUTPUT / "sources.json").write_text(json.dumps(evidence, indent=2), encoding="utf8")
print(json.dumps(dict(assets=len(evidence), output=str(OUTPUT))))
