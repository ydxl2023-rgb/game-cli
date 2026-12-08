"""Prepare raw native portraits and original appearance controller identities."""
from pathlib import Path
import hashlib
import json
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
OUTPUT = HERE / "map-explorer-assets"


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    source = ROOT / "research/config-study/tables/tbhero.json"
    heroes = {row["ID"]: row for row in json.loads(source.read_text(encoding="utf8"))}
    rows = []
    footerPaths = {
        125: "Assets/Data/Widgets/BattleEntry/Images/hero_head_20025_native.png",
        129: "Assets/Data/Widgets/BattleEntry/Images/hero_head_20029_native.png",
        133: "Assets/Data/Widgets/BattleEntry/Images/hero_head_20033_native.png",
        138: "Assets/Data/Widgets/Common/Icons/hero_head_20038_native.png"
    }
    qualityFrames = {
        1: "Assets/Data/Widgets/BattleEntry/Images/hero_head_frame_native.png",
        2: "Assets/Data/Widgets/BattleEntry/Images/hero_head_epic_frame_native.png"
    }
    for identity, footer in footerPaths.items():
        hero = heroes[identity]
        name = hero["HeadIcon"].split("/")[-1]
        path = ROOT / "extracted-resources/fairygui/CharacterIcon/HeroHead" / (name + ".png")
        meta = json.loads(path.with_suffix(".json").read_text(encoding="utf8"))
        if meta["crop_orientation"] != "upright":
            raise ValueError("Unverified raw portrait orientation")
        native = Image.new("RGBA", tuple(meta["sprite"]["original_size"]))
        with Image.open(path) as packed:
            native.alpha_composite(packed.convert("RGBA"), tuple(meta["sprite"]["offset"]))
        output = OUTPUT / ("RawHead" + str(identity) + ".png")
        native.save(output)
        rows.append({"heroId": identity, "quality": hero["HeroQuality"]["value"],
                     "source": path.relative_to(ROOT).as_posix(), "sourceSha256": digest(path),
                     "output": output.name, "size": list(native.size), "outputSha256": digest(output),
                     "footerPath": footer, "qualityFramePath": qualityFrames[hero["HeroQuality"]["value"]]})

    record = {"source": source.relative_to(ROOT).as_posix(), "sourceSha256": digest(source),
              "portraits": rows, "workbookModified": False,
              "purpose": "Original visual controller pages, paired with the serialized native sprite mapping"}
    (OUTPUT / "binding.json").write_text(json.dumps(record, indent=2), encoding="utf8")
    print(json.dumps(record))


if __name__ == "__main__":
    main()
