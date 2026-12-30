"""Re-index archived MW-079 window captures against their original per-frame timestamps."""
import csv
import json
from pathlib import Path
from hashlib import sha256

here = Path(__file__).resolve().parent
project = here.parents[3]
root = project / "client/Library/GameCLI/RelicSystem"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def table(name, labels, data):
    with (here / name).open("w", encoding="utf-8", newline="") as output:
        writer = csv.writer(output)
        writer.writerow(labels.split())
        writer.writerows(data)


def motion():
    videos = []
    events = []
    for scan in sorted(here.glob("??????/index.json")):
        slug = scan.parent.name
        folder, = root.glob("window-20261230-" + slug + "-*")
        manifest = read(folder / "manifest.json")
        capture = manifest["capture"]
        assert capture["status"] == "closed" and capture["exit"] == 0
        target = folder / "capture" / "capture.mp4"
        master, = (file for file in manifest["files"] if file["name"] == target.name)
        digest = sha256(target.read_bytes()).hexdigest()
        assert digest == master["sha256"]
        stamps = (folder / "capture" / "video-timestamps.tsv").read_text().splitlines()
        assert len(stamps) == len((folder / "capture" / "capture-timestamps.tsv").read_text().splitlines())
        assert Path(read(scan)["video"]).name == target.name
        videos.append((slug, target.relative_to(project).as_posix(), len(stamps), stamps[-1].strip(), digest))
        for file in sorted(list(folder.glob("click-*.json")) + list(folder.glob("input-*.json"))):
            record = read(file)
            for row in ([record] if file.name.startswith("click-") else record["events"]):
                if "stamp" not in row:
                    continue
                seconds = round((row["stamp"] - 621355968000000000) / 1e7 - capture["inputStartUnix"], 3)
                events.append((slug, seconds, row.get("frame"), row.get("target", row.get("name", "drag")), row.get("hit"),
                               row.get("accepted", row.get("moved")), file.name))
    table("recordings.csv", "clip source frames finalPts sha256", videos)
    table("events.csv", "clip estimatedSeconds gameFrame target hit accepted source", sorted(events, key=lambda row: row[:2]))
    print(len(videos), sum(v[2] for v in videos), len(events))
    art = read(project / "tools/relic-system/art/source.json")
    tracks = []
    for key, comp in art["components"].items():
        for transition in comp["transitions"]:
            for part in transition["items"]:
                tracks.append((key,transition["name"],part["name"],part["kind"],round(part["time"],5),
                              round(part.get("duration",0),5),part.get("ease"),part.get("repeat"),
                              part.get("value",part.get("from")),part.get("to")))
    table("keys.csv", "component transition child type startSeconds durationSeconds ease repeats valueOrFrom to", tracks)
    print(len(tracks))


if __name__ == "__main__":
    if not __debug__:
        raise RuntimeError("Requires assertions")
    motion()
