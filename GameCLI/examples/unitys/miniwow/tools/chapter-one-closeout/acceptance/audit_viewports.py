"""Check recorded native marker states and assemble current unique screenshots for review."""
from pathlib import Path
import argparse
import hashlib
import json
from PIL import Image, ImageDraw


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--suite", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    args.output.mkdir(exist_ok=False)
    cases = []
    failures = []
    sources = []
    for height in (1920, 2160, 2340, 2400):
        for safe in (False, True):
            name = "viewport-" + str(height) + ("-safe" if safe else "-full")
            folder = args.suite / name
            verdict = json.loads((folder / "scoped-result.json").read_text(encoding="utf-8"))
            assert verdict["passed"] and verdict["height"] == height and verdict["simulatedSafeArea"] == safe
            row = {"case": name, "height": height, "simulatedSafeArea": safe, "markers": []}
            for phase, covered in (("map", True), ("gathering", False), ("returned", False)):
                path = folder / (phase + "-markers.json")
                data = json.loads(path.read_text(encoding="utf-8"))
                markers = {marker["name"]: marker for marker in data["markers"] or []}
                expected = {"buildingTitle": not covered, "hospitalPeople": not covered,
                            "hospitalRevenue": not covered and data["save"]["hospitalRevenue"] > 0}
                if set(markers) != set(expected):
                    failures.append({"case": name, "phase": phase, "check": "all three marker roots bound", "actual": list(markers)})
                    continue
                for marker, visible in expected.items():
                    if markers[marker]["active"] != visible:
                        failures.append({"case": name, "phase": phase, "marker": marker, "check": "actual cover visibility"})
                    if any(graphic["raycastTarget"] for graphic in markers[marker]["graphics"]):
                        failures.append({"case": name, "phase": phase, "marker": marker, "check": "passive marker must not intercept pointer"})
                if phase == "gathering" and data["input"]:
                    failures.append({"case": name, "phase": phase, "check": "actual scene input disabled"})
                row["markers"].append({"phase": phase, "visibility": {key: value["active"] for key, value in markers.items()},
                                       "hospitalRevenue": data["save"]["hospitalRevenue"]})
                sources.append({"path": str(path.resolve()), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
            cases.append(row)
    for phase in ("map", "gathering", "result", "returned-town"):
        atlas = Image.new("RGB", (1056, 1000), "#17191c")
        draw = ImageDraw.Draw(atlas)
        for index, case in enumerate(cases):
            path = args.suite / case["case"] / (phase + ".png")
            picture = Image.open(path).convert("RGB")
            if picture.size != (1080, case["height"]):
                failures.append({"case": case["case"], "phase": phase,
                                 "check": "actual native PNG dimensions", "actual": list(picture.size)})
            picture.thumbnail((244, 462))
            x = (index % 4) * 264
            y = (index // 4) * 500
            draw.text((x + 8, y + 8), case["case"], fill="white")
            atlas.paste(picture, (x + (264 - picture.width) // 2, y + 30))
            sources.append({"path": str(path.resolve()), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
        atlas.save(args.output / (phase + "-atlas.jpg"), quality=92)
    result = {"passed": not failures, "cases": cases, "failures": failures, "inputs": sources,
              "scope": "Eight actual Editor portrait cases and simulated insets. Contact sheets are viewing-only resizes of unique current native screenshots. Visual review is separate; no Android device claim."}
    (args.output / "marker-and-source-audit.json").write_text(json.dumps(result, indent=2), encoding="utf-8")
    print(json.dumps({"passed": result["passed"], "cases": len(cases), "failures": len(failures)}))


if __name__ == "__main__":
    main()
