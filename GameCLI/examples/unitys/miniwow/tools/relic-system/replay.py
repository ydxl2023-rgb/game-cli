"""Read-only replay of MW-079 development evidence. Run from miniwow with python -B."""
from pathlib import Path
import hashlib
import json

ROOT = Path("client/Library/GameCLI/RelicSystem")


def read(path):
    return json.loads(path.read_bytes())


def run(time):
    directory, = ROOT.glob(f"window-20261230-{time}-*")
    return directory


def state(time, index):
    return json.loads(read(run(time) / f"ledger-{index}.json")["home.homeentity.village"])


def same(left, right):
    for key in ("items", "daily", "relicDraw", "receipts", "growthTrial"):
        assert left[key] == right[key], key


def transactions():
    for time, index, total, cost in [
        (123942, 0, 1, 0), (124012, 2, 11, 10), (124312, 4, 12, 11), (124614, 6, 22, 21)
    ]:
        v = state(time, index)
        assert v["relicDraw"]["totalDraws"] == total
        assert v["items"].get("190004", 0) == 21 - cost
        assert v["daily"]["progress"]["80010"] == 1
    before = state(124012, 2)
    assert len(before["relicDraw"]["pending"]["results"]) == 10
    for i in (0, 4):
        same(before, state(124230, i))
    assert not state(124258, 1)["relicDraw"]["pending"]
    for i, balance in enumerate([90, 85, 75, 65, 45], 1):
        v = state(124500, 2*i-1)
        assert v["relicDraw"]["owned"]["30003"]["level"] == i
        assert v["items"]["190003"] == balance
    same(state(124500, 9), state(124524, 1))
    reset = state(124524, 4)
    assert reset["items"]["70008"] == 19933 and reset["items"]["190003"] == 95
    assert reset["relicDraw"]["owned"]["30003"]["level"] == 0
    assert 80010 in state(124524, 10)["daily"]["tasks"]
    for i in (3, 5):
        same(state(124639, 1), state(124639, i))
    for time, i, balance, stars in [(124753, 0, 220, [0,0,0]), (124753, 4, 200, [0,0,1]), (124817, 5, 130, [1,1,2])]:
        v = state(time, i)
        assert v["items"]["190009"] == balance
        assert sorted(x["star"] for x in v["relicDraw"]["owned"].values()) == stars


def layout():
    d = run(125007)
    checked = 0
    for i, height in zip(range(2,24,3), [1920,2160,2340,2400,2400,2340,2160,1920]):
        a = read(d / f"inset-{i}.json")
        assert read(d / f"geometry-page-{i}.json")["renderSize"] == [1080, height]
        assert a["y"] == 72 and a["height"] == height - 168
        for rect in read(d / f"bounds-page-{i}.json"):
            assert -1 <= rect["x0"] < rect["x1"] <= 1081, rect
            assert 71 <= rect["y0"] < rect["y1"] <= height - 95, rect
            checked += 1
    assert checked == 168
    return checked


def recording(time):
    d = run(time)
    manifest = read(d / "manifest.json")
    capture = manifest["capture"]
    assert capture["status"] == "closed" and capture["exit"] == 0
    assert capture["captureKind"] == "window-video"
    for row in manifest["files"]:
        path = d / "capture" / row["name"]
        with path.open("rb") as stream:
            assert hashlib.file_digest(stream, "sha256").hexdigest() == row["sha256"], path
    pts = [float(s.split()[0]) for s in (d / "capture/video-timestamps.tsv").read_text().splitlines() if s.strip()]
    clicks = []
    for f in d.glob("click-*.json"):
        c = read(f)
        if c.get("accepted") and c.get("dispatched") and c.get("hit"):
            relative = (c["stamp"] - 621355968000000000) / 1e7 - capture["inputStartUnix"]
            assert -0.1 <= relative <= pts[-1] + 0.1, f
            clicks.append((min(pts, key=lambda p: abs(p-relative)), c["name"], c["hit"], f.name))
    return dict(directory=d.name, frames=len(pts), hits=sorted(clicks))


if __name__ == "__main__":
    if not __debug__:
        raise RuntimeError("Assertions required")
    transactions()
    print("transactions OK, bounds", layout())
    for time in (123747,123829,123850,123942,123959,124012,124230,124258,124312,
                 124413,124500,124524,124614,124639,124753,124817,125007):
        print(json.dumps(recording(time), ensure_ascii=False))
