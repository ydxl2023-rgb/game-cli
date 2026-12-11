"""Write only this independent media index; source evidence remains read-only."""
from pathlib import Path
import hashlib
import json
import struct

PRODUCT = Path(__file__).resolve().parents[4]
RUN = PRODUCT / 'client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-142515-party-recruit-starter-current-old-save'
MEDIA = PRODUCT / 'client/Library/GameCLI/RecruitStarterFix/acceptance/independent-media'
CASES = {
    'c01-missing127-reveal': 'real-current-old-save-missing127-original-reveal',
    'c01-pending127-ack': 'real-pending127-acknowledgement-and-complete-pool',
    'c01-complete-repeat': 'real-complete-roster-original-repeat-to-fragments',
}

def entry(path):
    return {'path': str(path), 'sha256': hashlib.sha256(path.read_bytes()).hexdigest()}

def read_json(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))

result = {'reviewer': 'R-media', 'status': 'assigned-media-scope-complete-no-confirmed-visual-defect',
          'unityProductOrUserSaveWrites': False, 'videoFullFramesExtracted': 1, 'cases': []}
for label, stem in CASES.items():
    folder = MEDIA / label
    scan = read_json(folder / 'scan.json')
    item = {'label': label, 'sourceManifest': entry(RUN / (stem + '-raw-manifest.json')),
            'encodedVideo': entry(folder / 'review.mp4'), 'encoding': read_json(folder / 'video.json'),
            'scan': entry(folder / 'scan.json'), 'metadata': scan['metadata'],
            'readTimelineAtlases': [entry(Path(a['image'])) | {'textIndex': entry(Path(a['index']))} for a in scan['timeline_atlases']]}
    if (folder / 'inspect.json').exists():
        inspect = read_json(folder / 'inspect.json')
        atlas = inspect['event_atlas']
        item['inspect'] = entry(folder / 'inspect.json')
        item['readEventAtlas'] = entry(Path(atlas['image'])) | {'textIndex': entry(Path(atlas['index'])), 'startSeconds': atlas['start_seconds'], 'endSeconds': atlas['end_seconds']}
    if (folder / 'frame.json').exists():
        frame = read_json(folder / 'frame.json')
        item['necessaryFullFrame'] = entry(Path(frame['frame'])) | {'timestampSeconds': frame['timestamp_seconds'], 'reason': frame['reason'], 'toolOutput': entry(folder / 'frame.json')}
    result['cases'].append(item)
png = RUN / 'actual-complete-starter-pool.png'
result['readNativePoolImage'] = entry(png) | {'dimensions': struct.unpack('>II', png.read_bytes()[16:24])}
result['candidateManifest'] = entry(PRODUCT / 'client/Library/GameCLI/RecruitStarterFix/candidate01/manifest.json')
result['readMechanismSources'] = [entry(PRODUCT / p) for p in [
    'tools/recruit-starter-fix/MECHANISMS.md', 'tools/recruit-starter-fix/a/MECHANISMS.md',
    'tools/recruit-starter-fix/a/ZERO-STATE.md', 'tools/chapter-two/source-controller-states.json',
]]
result['preservedEntryToolFailures'] = [entry(p) for folder in RUN.parent.glob('20261207-141844*') for p in folder.glob('failure.json')]
result['limitations'] = [
    'Videos are 720x1280, native pool PNG is 1080x1920; no additional size matrix or Inspector session.',
    'Exact economic values, receipt, no reroll across Stop/Play and runtime cleanup are independently audited by R, not inferred from media.',
    'This natural UI chain covers missing127 100% and complete roster three33.33%; first139 and intermediate50% groups are not claimed as natural media coverage.',
    'Original client pool/probability presentation is referenced; no original server selection algorithm is claimed.',
]
(Path(__file__).parent / 'INDEX.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(json.dumps({'cases': len(result['cases']), 'output': str(Path(__file__).parent / 'INDEX.json')}))
