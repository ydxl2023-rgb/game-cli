"""Create a standalone upright review video; preserve original GPU JPGs and timestamps."""
from pathlib import Path
import hashlib
import json
import subprocess
import sys

case = Path(sys.argv[1]).resolve()
source = Path((case / "source.txt").read_text(encoding="utf8"))
stamps = [(float(row.split("\t")[0]), row.split("\t")[1]) for row in (case / "timestamps.tsv").read_text(encoding="utf8").splitlines()]
concat = []
for index, (stamp, name) in enumerate(stamps):
    path = (source / name).as_posix()
    assert "'" not in path
    concat.append("file '" + path + "'")
    if index + 1 < len(stamps):
        concat.append("duration " + format(stamps[index + 1][0] - stamp, ".9f"))
concat.append("file '" + (source / stamps[-1][1]).as_posix() + "'")
(case / "encoded-concat.txt").write_text("\n".join(concat) + "\n", encoding="utf8")
run = subprocess.run(["D:/sv_client/game-cli/GameCLI/.codex/skills/analyze-video/bin/ffmpeg.exe", "-hide_banner", "-y", "-safe", "0", "-f", "concat", "-i", str(case / "encoded-concat.txt"), "-vf", "vflip", "-fps_mode", "vfr", "-c:v", "libx264", "-threads", "2", "-preset", "fast", "-crf", "18", "-pix_fmt", "yuv420p", "-movflags", "+faststart", str(case / "review.mp4")], capture_output=True, encoding="utf8", errors="replace")
(case / "encode.log").write_text(run.stderr, encoding="utf8")
assert run.returncode == 0
(case / "review-video.json").write_text(json.dumps({"rawFramesModified": False, "usesActualTimestamps": True, "verticalFlipForViewingOnly": True, "captureSize": [720, 1600], "threads": 2, "sha256": hashlib.sha256((case / "review.mp4").read_bytes()).hexdigest()}, indent=2) + "\n", encoding="utf8")
print(case.name + " review encoded")
