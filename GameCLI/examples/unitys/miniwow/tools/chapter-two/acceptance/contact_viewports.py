"""Compose retained actual screenshots for human review; never draw or modify product visuals."""
from pathlib import Path
import argparse
import hashlib
import json
from PIL import Image, ImageDraw


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, required=True)
    args = parser.parse_args()
    pages = ("income-entrance", "income", "whistle", "call", "calling", "result", "hud-restored", "stage", "assembly", "assembly-edit")
    rows = json.loads((args.root / "matrix-results.json").read_text(encoding="utf-8"))
    for row in rows:
        if row["exit"]:
            continue
        folder = args.root / row["label"]
        target = folder / "actual-screens-contact.png"
        if target.exists():
            continue
        images = [(page, Image.open(folder / (page+".png")).convert("RGB")) for page in pages]
        cell_height = max(round(image.height / 4) for _, image in images) + 24
        canvas = Image.new("RGB", (1080, cell_height * 3), "#242424")
        draw = ImageDraw.Draw(canvas)
        manifest = []
        for index, (page, image) in enumerate(images):
            position = ((index % 4) * 270, (index // 4) * cell_height)
            draw.text((position[0]+5, position[1]+5), row["label"]+" / "+page, fill="white")
            image.thumbnail((270, cell_height-24), Image.Resampling.LANCZOS)
            canvas.paste(image, (position[0], position[1]+24))
            source = folder / (page+".png")
            manifest.append({"page": page, "path": str(source), "sha256": hashlib.sha256(source.read_bytes()).hexdigest()})
        canvas.save(target)
        (folder / "actual-screens-contact-manifest.json").write_text(json.dumps(manifest, indent=2)+"\n", encoding="utf-8")
        print(str(target))


if __name__ == "__main__":
    main()
