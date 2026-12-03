"""Record a complete Unity playthrough and encode Game View frames at observed wall times."""
import argparse
import json
from pathlib import Path
import shutil
import subprocess
import time

ROOT = Path(__file__).resolve().parents[4]
CLIENT = ROOT / "client"
EVIDENCE = Path(__file__).resolve().parent

class Recording:
    def __init__(self, run):
        self.out = EVIDENCE / run
        self.out.mkdir(exist_ok=False)
        self.started = None

    def cli(self, *args):
        command = [str(CLIENT / "Library/UnityCLI/UnityCLI.exe"), "--project", str(CLIENT), "--format", "json", *args]
        result = subprocess.run(command, capture_output=True, encoding="utf8", timeout=100)
        now = time.monotonic()
        with (self.out / "unity.jsonl").open("a", encoding="utf8") as log:
            log.write(json.dumps(dict(args=args, seconds=None if self.started is None else now-self.started,
                                     stdout=result.stdout, stderr=result.stderr), ensure_ascii=False) + "\n")
        response = json.loads(result.stdout)
        if not response["ok"]:
            raise RuntimeError(response["message"])
        return response["data"]

    def call(self, cls, method, *values):
        return self.cli("call", "--invoke-type", cls, "--invoke-member", method, "--args-json", json.dumps(values))["returnSummary"]

    def click(self, name):
        if self.call("MiniwowHospitalProbe", "Click", name).lower() != "true":
            raise RuntimeError("Raycast did not activate " + name)

    def play(self, gather_button):
        self.cli("run", "play")
        time.sleep(2)
        self.call("MiniwowHomeProbe", "SetResolution", 720, 1600)
        for _ in range(20):
            if json.loads(self.call("MiniwowFirstBattleProbe", "Diagnose"))["chapters"]:
                break
            time.sleep(.5)
        checkpoint = json.loads(self.call("MiniwowFirstBattleProbe", "Backup"))
        original = checkpoint["fingerprint"]
        (self.out/"player-backup.json").write_text(json.dumps(checkpoint,indent=2),encoding="utf8")
        capture = None
        try:
            self.call("MiniwowFirstBattleProbe", "Prepare", True)
            self.call("MiniwowTaskProbe", "EnterGame")
            time.sleep(5)
            self.started = time.monotonic()
            capture = CLIENT / self.call("MiniwowBattleVisualCapture", "Begin")
            time.sleep(1.5)
            self.click("TaskClick")
            time.sleep(.4)
            for button, delay in (("MapClick", 1.8), ("StageClick", 2), ("SelectClick", 1.2), ("GatherClick", 3)):
                if button == "MapClick":
                    accepted = self.call("MiniwowTaskGuideProbe", "ClickGuide", "Main/MainPage/ExploreBtn")
                    if accepted.lower() != "true":
                        raise RuntimeError("Original explore button was not clickable.")
                else:
                    self.click(button)
                time.sleep(delay)
                self.call("MiniwowTaskGuideProbe", "InspectLive")
            if gather_button:
                self.call("MiniwowBattleVisualCapture", "AssemblyHud")
                (self.out/"gather-texts.json").write_text(self.call("MiniwowBattleFidelitySetup", "InspectTexts"), encoding="utf8")
                self.click(gather_button)
            limit = time.monotonic() + 155
            while time.monotonic() < limit:
                snapshot = json.loads(self.call("MiniwowFirstBattleProbe", "Snapshot"))
                if snapshot["passed"] and snapshot["fightRuntime"]:
                    break
                time.sleep(1)
            else:
                raise RuntimeError("Battle did not settle during the recording.")
            time.sleep(2.4)
            self.click("ContinueClick")
            time.sleep(2.5)
            snapshot = json.loads(self.call("MiniwowFirstBattleProbe", "Snapshot"))
            if snapshot["fightRuntime"] or not snapshot["homeReady"]:
                raise RuntimeError("Town did not resume.")
        finally:
            try:
                if capture:
                    self.call("MiniwowBattleVisualCapture", "End")
                    for _ in range(30):
                        if self.call("MiniwowBattleVisualCapture", "Ready").lower() == "true":
                            break
                        time.sleep(.2)
                    shutil.copyfile(capture/"frames.tsv", self.out/"frames.tsv")
                    (self.out/"source.txt").write_text(str(capture), encoding="utf8")
            finally:
                self.call("MiniwowFirstBattleProbe", "Restore")
                restored = self.call("MiniwowBattleSessionProbe", "Fingerprint")
                self.cli("run", "stop")
                if restored != original:
                    raise RuntimeError("PlayerPrefs fingerprint changed.")
        encode(capture, self.out)

def encode(source, output):
    try:
        import imageio_ffmpeg
        ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
    except ImportError:
        ffmpeg = "ffmpeg"
    series = []
    for line in (source/"frames.tsv").read_text(encoding="utf8").splitlines():
        sec, name = line.split("\t")
        series.append((float(sec),name))
    if len(series) < 2 or not (source/"done").exists():
        raise RuntimeError("Capture did not close.")
    manifest = source / "capture.ffconcat"
    with manifest.open("w", encoding="utf8") as listing:
        listing.write("ffconcat version 1.0\n")
        for (left, name), (right, _) in zip(series, series[1:]):
            listing.write(f"file {name}\noption framerate 1000\nduration {right-left:.6f}\n")
        listing.write(f"file {series[-1][1]}\noption framerate 1000\n")
    result = subprocess.run([ffmpeg, "-loglevel", "warning", "-y", "-f","concat","-safe","0","-i", str(manifest),
                             "-vf","vflip,fps=24","-c:v","libx264","-preset","medium","-crf","18","-pix_fmt","yuv420p",
                             "-movflags","+faststart",str(output/"unity-playthrough.mp4")], capture_output=True, text=True)
    (output/"encode.log").write_text(result.stderr, encoding="utf8")
    result.check_returncode()

if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("run", help="New evidence directory under acceptance")
    parser.add_argument("--gather-button", default="", help="Start button shown by the assembly screen")
    args = parser.parse_args()
    Recording(args.run).play(args.gather_button)




