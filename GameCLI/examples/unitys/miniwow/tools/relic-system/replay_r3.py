"""Check the corrected two-source exchange on the same isolated checkpoint."""
import json
from replay import state, same, recording

if not __debug__:
    raise RuntimeError("Assertions required")
same(state(131211, 15), state(131843, 2))
assert state(131913, 6)["items"]["190009"] == 285
short = state(131913, 12)
assert short["items"]["180006"] == 30 and short["items"]["190006"] == 0
assert short["relicDraw"]["owned"]["20001"]["star"] == 4
before = state(132020, 8)
same(state(131946, 16), before)
assert before["items"]["190009"] == 0 and before["relicDraw"]["owned"]["30005"]["star"] == 5
expected = before["items"].copy()
expected.update({"180005":0, "180006":21, "190006":200})
for i in (1,5):
    settled = state(132045, i)
    assert settled["items"] == expected
    assert settled["relicDraw"]["progressRevision"] == before["relicDraw"]["progressRevision"] + 1
    assert settled["daily"] == before["daily"] and settled["growthTrial"] == before["growthTrial"]
for time in [131843,131913,131946,132020,132045]:
    print(json.dumps(recording(time), ensure_ascii=False))
