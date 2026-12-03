"""Read-only samples during the independently protected natural run; never invoke playback or completion."""
from pathlib import Path
import argparse
import datetime
import json
import subprocess
import time

ROOT = Path(__file__).resolve().parents[3]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=False)

    def call(owner, member, *values):
        command = [str(ROOT / "client/Library/UnityCLI/UnityCLI.exe"), "--project", str(ROOT / "client"),
                   "--format", "json", "call", "--invoke-type", owner, "--invoke-member", member,
                   "--args-json", json.dumps(values)]
        result = subprocess.run(command, capture_output=True, text=True, encoding="utf-8", timeout=30)
        with (args.output / "unity.jsonl").open("a", encoding="utf-8") as stream:
            stream.write(json.dumps({"atUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
                "command": command, "exit": result.returncode, "stdout": result.stdout, "stderr": result.stderr})+"\n")
        value = json.loads(result.stdout)
        assert value["ok"], value
        return value["data"]["returnSummary"]

    call("System.Reflection.Assembly", "LoadFrom", str(ROOT / "client/Library/GameCLI/ChapterTwo/acceptance/video-observer-02/ChapterTwoVideoObserver.dll"))
    for index in range(3):
        value = {"decoder": json.loads(call("ChapterTwoVideoObserver", "Snapshot")),
                 "movies": json.loads(call("MiniwowChapterProbe", "ObserveMovies")),
                 "player": json.loads(call("MiniwowChapterProbe", "Observe"))}
        (args.output / ("sample-"+str(index)+".json")).write_text(json.dumps(value, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")
        print(json.dumps({"sample": index, "tracked": value["player"]["tracked"],
                          "decoder": value["decoder"]}, ensure_ascii=False), flush=True)
        if index != 2:
            time.sleep(3)


if __name__ == "__main__":
    main()
