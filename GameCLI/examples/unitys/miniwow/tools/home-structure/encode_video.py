"""Encode variable-cadence Game View frames using their original realtime timestamps."""
import hashlib
import json
from pathlib import Path
import subprocess
import sys

from migrate import ROOT, HERE, WORK
sys.path.insert(0, str(ROOT / 'tools/editor-background'))
from window_recording import index_direct_recordings, new_capture_case

FFMPEG = ROOT.parents[2] / '.codex/skills/analyze-video/bin/ffmpeg.exe'
OUTPUT = WORK / 'media'
OUTPUT.mkdir(exist_ok=True)
direct = index_direct_recordings(WORK, OUTPUT)
if direct is not None:
    print(json.dumps(direct))
    raise SystemExit(0)
if '--legacy-jpg' not in sys.argv:
    print(json.dumps({'videos': 0, 'directory': str(OUTPUT), 'reason': 'No new direct recordings; historical JPG inputs require explicit --legacy-jpg'}))
    raise SystemExit(0)
OUTPUT = new_capture_case(OUTPUT / 'legacy-jpg')
OUTPUT.mkdir(exist_ok=False)
rows = []
for recording in sorted((WORK / 'runtime-review').glob('recording-*.json')):
    data = json.loads(recording.read_text(encoding='utf-8'))
    if data['label'] not in {'fresh-opening-final-actions1920', 'tax-reward-final1920', 'p1-guide2400', 'hero-activation2400'}:
        continue
    source = Path(data['source'])
    assert (source / 'done').exists(), source
    frames = [line.split('\t') for line in (source / 'frames.tsv').read_text().splitlines() if line.strip()]
    # Omit long idle tooling gaps in the first recording; retain its complete source frame index.
    cutoff = max(0, float(frames[-1][0]) - 23) if data['label'] == 'fixed-map-gathering' else 0
    frames = [row for row in frames if float(row[0]) >= cutoff]
    concat = OUTPUT / (data['label'] + '.concat.txt')
    entries = []
    for index, row in enumerate(frames):
        path = (source / row[1]).as_posix().replace("'", "'\\''")
        entries.append("file '" + path + "'")
        duration = float(frames[index + 1][0]) - float(row[0]) if index + 1 < len(frames) else .05
        entries.append('duration ' + str(duration))
    concat.write_text('\n'.join(entries) + '\n', encoding='utf-8')
    target = OUTPUT / (data['label'] + ('-corrected' if data['label'] == 'hero-activation2400' else '') + '.mp4')
    command = [str(FFMPEG), '-n', '-v', 'error', '-f', 'concat', '-safe', '0', '-i', str(concat),
        '-fps_mode', 'vfr', '-c:v', 'libx264', '-bf', '0', '-preset', 'fast', '-crf', '23', '-pix_fmt', 'yuv420p', str(target)]
    result = subprocess.run(command, capture_output=True, encoding='utf-8')
    assert result.returncode == 0, result.stderr
    probe = subprocess.run([str(FFMPEG.with_name('ffprobe.exe')), '-v', 'error', '-show_entries', 'format=duration:stream=width,height,nb_frames', '-of', 'json', str(target)], capture_output=True, encoding='utf-8', check=True)
    metadata = json.loads(probe.stdout)
    rows.append({'metadata': metadata, 'recording': str(recording), 'sourceFrames': str(source), 'sourceIndexSha256':
        hashlib.sha256((source / 'frames.tsv').read_bytes()).hexdigest(), 'video': str(target),
        'sha256': hashlib.sha256(target.read_bytes()).hexdigest(), 'frameCount': len(frames),
        'sourceStart': float(frames[0][0]), 'sourceEnd': float(frames[-1][0]),
        'timeModel': 'source realtime deltas through concat VFR; JPEG demuxer quantizes to 1/25 sec; encoder B frames disabled to keep large final gaps in container duration; original TSV is exact timing authority'})
(OUTPUT / 'MEDIA-INDEX.json').write_text(json.dumps(rows, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(json.dumps({'videos': len(rows), 'directory': str(OUTPUT)}))
