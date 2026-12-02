"""Verify native map control geometry through real open/close/reopen with immutable save restoration."""
from pathlib import Path
import importlib.util
import json
import shutil
import sys
import time

path = Path(__file__).with_name("record.py")
spec = importlib.util.spec_from_file_location("battle_record", path)
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


def run(label):
    recording = module.Recording(label)
    recording.cli("run", "play")
    time.sleep(2)
    recording.call("MiniwowHomeProbe", "SetResolution", 720, 1600)
    for _ in range(20):
        if json.loads(recording.call("MiniwowFirstBattleProbe", "Diagnose"))["chapters"]:
            break
        time.sleep(.5)
    backup = json.loads(recording.call("MiniwowFirstBattleProbe", "Backup"))
    (recording.out / "player-backup.json").write_text(json.dumps(backup, indent=2), encoding="utf8")
    capture = None
    try:
        recording.call("MiniwowFirstBattleProbe", "Prepare", True)
        recording.call("MiniwowTaskProbe", "EnterGame")
        time.sleep(5)
        recording.started = time.monotonic()
        capture = module.CLIENT / recording.call("MiniwowBattleVisualCapture", "Begin")
        recording.click("TaskClick")
        time.sleep(.4)
        for _ in range(2):
            if recording.call("MiniwowTaskGuideProbe", "ClickGuide", "Main/MainPage/ExploreBtn").lower() != "true":
                raise RuntimeError("Explore button was not actually clickable")
            time.sleep(2)
            recording.click("CloseClick")
            time.sleep(.6)
    finally:
        try:
            if capture:
                recording.call("MiniwowBattleVisualCapture", "End")
                for _ in range(30):
                    if recording.call("MiniwowBattleVisualCapture", "Ready").lower() == "true":
                        break
                    time.sleep(.2)
                shutil.copyfile(capture / "frames.tsv", recording.out / "frames.tsv")
                (recording.out / "source.txt").write_text(str(capture), encoding="utf8")
        finally:
            recording.call("MiniwowFirstBattleProbe", "Restore")
            restored = recording.call("MiniwowBattleSessionProbe", "Fingerprint")
            recording.cli("run", "stop")
            recording.cli("run", "status")
            if restored != backup["fingerprint"]:
                raise RuntimeError("PlayerPrefs fingerprint changed")
    module.encode(capture, recording.out)


if __name__ == "__main__":
    run(sys.argv[1])
