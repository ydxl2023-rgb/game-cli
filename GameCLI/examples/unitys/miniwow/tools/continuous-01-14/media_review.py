"""Read-only local review, with a separate analyze-video cache per reviewer."""
import argparse
import json
from pathlib import Path
import subprocess
import time
from media import CACHE, reserve, publish, read_segment, wr


def scan(manifest, expected, interval=None):
    meta, _ = read_segment(json.loads(manifest.read_bytes()))
    if meta['sha256'] != expected or not Path(meta['video']).resolve().is_relative_to(CACHE):
        raise RuntimeError('Unverified MP4')
    root = reserve(CACHE, 'media-review')
    skill = wr.FFMPEG.parent.parent
    command = ['pwsh.exe', '-NoProfile', '-File', str(skill/'scripts/analyze-video.ps1'),
               '-Depth', 'deep', '-Mode', 'ui-motion', '-Video', meta['video'],
               '-ProjectRoot', str(skill.parents[2]), '-OutputDir', str(root)]
    def run(action, *args):
        start = time.monotonic()
        data = subprocess.check_output(command+['-Action',action,*args],
                                       creationflags=subprocess.BELOW_NORMAL_PRIORITY_CLASS,
                                       timeout=300)
        answer = json.loads(data)
        answer.update(seconds=time.monotonic()-start, sourceSha256=expected,
                      sourceManifest=str(manifest), sourceManifestSha256=wr.sha(manifest))
        publish(root/(action+'.json'), answer)
        print(action, root, round(answer['seconds'],3), flush=True)
    run('scan')
    if interval:
        run('inspect', '-StartSeconds',str(interval[0]), '-EndSeconds',str(interval[1]))
    if wr.sha(Path(meta['video'])) != expected:
        raise RuntimeError('Source changed while reading')


def review(index, event):
    index = index.resolve()
    if not index.is_relative_to(CACHE):
        raise ValueError('Local GameCLI index only')
    data = json.loads(index.read_bytes())
    if index.name == 'sealed.json':
        if event:
            raise ValueError('Use video-index.json for event IDs')
        if wr.sha(index.parent/'manifest.json') != data['manifestSha256']:
            raise RuntimeError('Invalid sealed manifest')
        scan(index.parent/'manifest.json', data['sha256'])
        return
    if index.name != 'video-index.json':
        raise ValueError('Use sealed.json or video-index.json')
    parts = {}
    if event:
        item, = [r for r in data['events'] if r['id']==event]
        if item['review']=='missing':
            print('Missing coverage',item.get('gaps'))
        parts = {r['clip']:(r['startPts'],r['endPts']) for r in item.get('intervals',[])}
        if not parts:
            raise RuntimeError('No matching frames')
    for clip in data['clips']:
        key = clip['clip']
        if event and key not in parts:
            continue
        folder = (index.parent/key).resolve()
        if folder.parent != index.parent or wr.sha(folder/'manifest.json') != clip['manifestSha256']:
            raise RuntimeError('Invalid sealed manifest')
        scan(folder/'manifest.json',clip['sha256'],parts.get(key))


if __name__=='__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('index',type=Path)
    parser.add_argument('--event',type=int)
    opts = parser.parse_args()
    review(opts.index,opts.event)
