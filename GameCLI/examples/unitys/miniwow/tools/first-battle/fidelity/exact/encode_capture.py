"""Encode a review copy while preserving all original frames and their actual presentation timestamps."""
from pathlib import Path
import hashlib
import json
import subprocess
import sys

case = Path(sys.argv[1]).resolve()
source = Path((case / 'source.txt').read_text(encoding='utf8'))
frames = [(float(line.split('\t')[0]), line.split('\t')[1])
          for line in (source / 'frames.tsv').read_text(encoding='utf8').splitlines()]
concat = case / 'encoded-concat.txt'
rows = []
for index, (stamp, name) in enumerate(frames):
    path = (source / name).as_posix()
    if "'" in path:
        raise ValueError('Quote in frame filename requires explicit concat escaping')
    rows.append(f"file '{path}'")
    if index + 1 < len(frames):
        rows.append(f'duration {frames[index + 1][0] - stamp:.9f}')
rows.append(f"file '{(source / frames[-1][1]).as_posix()}'")
concat.write_text('\n'.join(rows) + '\n', encoding='utf8')
output = case / 'review.mp4'
ffmpeg = Path('D:/sv_client/game-cli/GameCLI/.codex/skills/analyze-video/bin/ffmpeg.exe')
run = subprocess.run([str(ffmpeg), '-hide_banner', '-y', '-safe', '0', '-f', 'concat', '-i', str(concat),
                      '-vf', 'vflip', '-fps_mode', 'vfr', '-c:v', 'libx264', '-preset', 'fast',
                      '-crf', '18', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', str(output)],
                     capture_output=True, encoding='utf8', errors='replace')
(case / 'encode.log').write_text(run.stderr, encoding='utf8')
run.check_returncode()
record = {'rawFramesModified': False, 'verticalFlipForReview': True, 'usesActualTimestamps': True,
          'file': str(output), 'sha256': hashlib.sha256(output.read_bytes()).hexdigest()}
(case / 'review-video.json').write_text(json.dumps(record, indent=2), encoding='utf8')
print(json.dumps(record))
