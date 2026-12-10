"""Encode an upright derivative with actual GPU timestamps; preserve and verify all source bytes."""
from pathlib import Path
import argparse
import hashlib
import json
import subprocess
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "editor-background"))
from window_recording import reuse_video


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    manifest = json.loads(args.manifest.read_text(encoding="utf-8"))
    if manifest.get("captureKind") == "window-video":
        args.output.mkdir(parents=True, exist_ok=False)
        result = reuse_video(args.manifest, args.output / "review.mp4")
        (args.output / "video.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
        print(json.dumps(result))
        return
    source = Path(manifest["source"])
    for row in manifest["files"]:
        assert hashlib.sha256((source / row["name"]).read_bytes()).hexdigest() == row["sha256"], row["name"]
    args.output.mkdir(parents=True, exist_ok=False)
    rows = [line.split("\t") for line in (source / "frames.tsv").read_text(encoding="utf-8").splitlines()]
    concat = []
    for index, row in enumerate(rows):
        path = (source / row[1]).as_posix()
        assert "'" not in path
        concat.append("file '" + path + "'")
        if index + 1 < len(rows):
            concat.append("duration " + format(float(rows[index + 1][0]) - float(row[0]), ".9f"))
    concat.append("file '" + (source / rows[-1][1]).as_posix() + "'")
    definition = args.output / "actual-timestamps.concat.txt"
    definition.write_text("\n".join(concat) + "\n", encoding="utf-8")
    target = args.output / "review.mp4"
    ffmpeg = Path(__file__).resolve().parent.parents[5] / ".codex/skills/analyze-video/bin/ffmpeg.exe"
    command = [str(ffmpeg), "-hide_banner", "-n", "-safe", "0", "-f", "concat", "-i", str(definition),
               "-vf", "vflip", "-fps_mode", "vfr", "-c:v", "libx264", "-threads", "2", "-preset", "fast",
               "-crf", "18", "-pix_fmt", "yuv420p", "-movflags", "+faststart", str(target)]
    process = subprocess.run(command, capture_output=True, encoding="utf-8", errors="replace")
    (args.output / "encode.log").write_text(process.stderr, encoding="utf-8")
    result = {"command": command, "exit": process.returncode, "source": str(source),
              "sourceManifestSha256": hashlib.sha256(args.manifest.read_bytes()).hexdigest(),
              "sourceFramesUnchanged": True, "viewingOnlyVerticalFlip": True,
              "actualTimestamps": True, "frames": len(rows), "seconds": float(rows[-1][0])}
    if target.exists():
        result["sha256"] = hashlib.sha256(target.read_bytes()).hexdigest()
    (args.output / "video.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(result))
    assert process.returncode == 0


if __name__ == "__main__":
    main()
