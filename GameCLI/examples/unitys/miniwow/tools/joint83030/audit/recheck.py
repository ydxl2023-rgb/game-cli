"""Recheck local, sealed evidence. Compare regenerated reports in memory."""
import csv
import io
import json
import os
import runpy
import sys
from pathlib import Path
from contextlib import redirect_stdout
from unittest.mock import patch

if not __debug__:
    raise RuntimeError("Enable assertions")
sys.dont_write_bytecode = True
os.chdir(Path(__file__).resolve().parents[3])
original_open = Path.open
reports = {}

def compare_only(self, mode="r", *args, **kwargs):
    if mode == "w":
        assert self.suffix in (".csv", ".json") and self.is_file()
        assert self not in reports
        reports[self] = NonClosing()
        return reports[self]
    assert mode in ("r", "rb")
    return original_open(self, mode, *args, **kwargs)

class NonClosing(io.StringIO):
    def close(self):
        pass

for script in ("relic-system/closeout/replay_time.py", "mw080/replay.py",
               "joint3740/check.py", "joint3740/daily/verify.py",
               "joint3740/growth/verify.py", "joint4282/check.py"):
    path = Path("tools", script).resolve()
    reports.clear()
    sys.path.insert(0, str(path.parent))
    log = io.StringIO()
    with patch.object(Path, "open", compare_only), redirect_stdout(log):
        runpy.run_path(str(path), run_name="__main__")
    for report, f in reports.items():
        actual = f.getvalue()
        expected = report.read_text(encoding="utf-8-sig")
        if report.suffix == ".json":
            assert json.loads(actual) == json.loads(expected), report
        else:
            assert list(csv.reader(io.StringIO(actual))) == list(csv.reader(io.StringIO(expected))), report
    print(script, "PASS", ",".join(r.name for r in reports), log.getvalue().splitlines()[-1:] or "all assertions")
