"""Retain only inspected analyze-video evidence, with provenance; never runs Unity."""
from pathlib import Path
import hashlib
import json
import shutil
import subprocess

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[4]
OUT = HERE / "offline-video"
OUT.mkdir(exist_ok=True)
reference = Path("D:/sv_client/参考视频.mp4")
developer = HERE.parent / "dev-native-entrance-2x-native-warning19-retry/review.mp4"
refscan = Path("D:/sv_client/game-cli/.ai-debug/video-analysis/参考视频/deep/20261202-075845")
devscan = Path("D:/sv_client/game-cli/.ai-debug/video-analysis/review/deep/20261202-075845")
records = []

def digest(path):
    value = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            value.update(block)
    return value.hexdigest()

for label, folder, stems in (
    ("reference", refscan, ["timeline-atlas-09", "timeline-atlas-10", "timeline-atlas-11",
                           "event-atlas-0248500-0252500ms", "event-atlas-0305300-0306500ms",
                           "full-frame-000306404ms"]),
    ("developer", devscan, ["timeline-atlas-01", "timeline-atlas-02", "event-atlas-0018500-0021500ms",
                           "event-atlas-0051700-0053500ms", "full-frame-000053330ms"]),
):
    for stem in stems:
        for extension in (".jpg", ".png", ".txt"):
            source = folder / (stem + extension)
            if not source.exists():
                continue
            target = OUT / (label + "-" + source.name)
            shutil.copyfile(source, target)
            records.append({"source": str(source), "retained": str(target.relative_to(HERE)),
                            "sha256": digest(target), "bytes": target.stat().st_size})
probe = ROOT.parents[2] / ".codex/skills/analyze-video/bin/ffprobe.exe"
for label, source in (("reference", reference), ("developer", developer)):
    result = subprocess.run([str(probe), "-v", "error", "-show_entries",
                             "format=duration:stream=index,codec_type,width,height,duration,r_frame_rate,avg_frame_rate",
                             "-of", "json", str(source)], capture_output=True)
    (OUT / (label + "-ffprobe.stdout.json")).write_bytes(result.stdout)
    (OUT / (label + "-ffprobe.stderr.txt")).write_bytes(result.stderr)
    records.append({"input": str(source), "sha256": digest(source), "bytes": source.stat().st_size,
                    "ffprobeExit": result.returncode, "scope": "Original source" if label == "reference" else "Developer rendering, not frozen independent runtime"})
    assert result.returncode == 0
failure = {"action": "scan", "source": str(reference), "depth": "deep", "mode": "ui-motion",
           "exit": 1, "session": 76786,
           "reportedError": "FFmpeg did not produce atlas tile #23 at 00:09:02.934.",
           "outputDir": str(refscan), "completedTimelineAtlases": 18,
           "requiredIntervalSeconds": [240, 310],
           "requiredIntervalAtlases": [9, 10, 11],
           "subsequentInspectsSucceeded": [[248.5, 252.5], [305.3, 306.5]],
           "limitation": "Full-video scan did not complete its last atlas. Relevant earlier atlases and requested interval inspect outputs are retained; do not report full scan passed."}
(OUT / "reference-scan-failure.json").write_text(json.dumps(failure, indent=2) + "\n", encoding="utf8")
(OUT / "provenance.json").write_text(json.dumps(records, indent=2) + "\n", encoding="utf8")
print(json.dumps({"retainedFiles": len(records), "manifest": str(OUT / "provenance.json")}))
