"""Replay supplemental R1 captures from the isolated 113 conversion checkpoint."""
import json
from replay import state, run, same, read, recording

if not __debug__:
    raise RuntimeError("Assertions required")
base = state(130515, 2)
assert base["relicDraw"]["owned"]["30006"]["star"] == 5
assert base["items"]["180006"] == 33
assert state(130652, 2)["items"]["190009"] == 165
star = state(130713, 5)
assert star["relicDraw"]["owned"]["20001"]["star"] == 3
same(star, state(130739, 1))
for i in range(7):
    v = state(130855, i)
    assert v["items"]["190004"] == 61 - 10*i
    assert v["relicDraw"]["totalDraws"] == 161 + 10*i
    assert not v["relicDraw"]["pending"]


def transaction(time, initial, final, changes):
    a, b = state(time, initial), state(time, final)
    expected = a["items"].copy()
    for key, delta in changes.items():
        expected[str(key)] += delta
    assert expected == b["items"]
    assert a["relicDraw"]["progressRevision"] + 1 == b["relicDraw"]["progressRevision"]
    assert a["relicDraw"]["owned"] == b["relicDraw"]["owned"]


transaction(130951, 7, 9, {180006:-97, 190006:97})
transaction(131156, 0, 3, {70001:-200, 190003:-10, 190002:2})
same(state(131156, 3), state(131211, 15))
panel = {"subBtn","addBtn","craftBtn","closeBtn","material0","material1"} | {"NumButton"+str(n) for n in range(4)}
for i, height in zip([2,5,8,11],[1920,2160,2340,2400]):
    d = run(131211)
    assert read(d / f"geometry-page-{i}.json")["renderSize"] == [1080,height]
    bounds = [x for x in read(d / f"bounds-page-{i}.json") if x["name"] in panel]
    assert len(bounds) == 10 and {x["name"] for x in bounds} == panel
    assert all(-1 <= x["x0"] < x["x1"] <= 1081 and 71 <= x["y0"] < x["y1"] <= height-95 for x in bounds)
print("star, shortage, 7 batches, conversion, craft, cancel, 40 popup controls OK")
for time in [130411,130506,130515,130526,130557,130625,130652,130713,130730,130739,130808,130836,130855,130951,131013,131110,131128,131140,131156,131211]:
    print(json.dumps(recording(time), ensure_ascii=False))
