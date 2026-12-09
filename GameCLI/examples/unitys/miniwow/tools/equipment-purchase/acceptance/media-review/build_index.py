"""Index R-media's own evidence; never modifies source captures or product files."""
from pathlib import Path
import hashlib
import json
import struct

PRODUCT = Path(__file__).resolve().parents[4]
MEDIA = PRODUCT / 'client/Library/GameCLI/EquipmentPurchase/acceptance/independent-media'
CASES = {
    'c03-arrival-cancel': ('03', '20261207-112440-party-equipment-purchase-boundary-arrival-cancel', 'real-arrival-window-cancel'),
    'c03-returning-tax': ('03', '20261207-112934-party-equipment-purchase-boundary-returning-tax', 'returning-tax-real-queue'),
    'c03-recalling-tax': ('03', '20261207-113401-party-equipment-purchase-boundary-recalling-tax', 'recalling-tax-real-queue'),
    'c04-rest-hold': ('04', '20261207-115619-party-equipment-purchase-boundary-rest-tax', 'actual-rest-priority-over-tax'),
    'c04-rest-resume': ('04', '20261207-115619-party-equipment-purchase-boundary-rest-tax', 'actual-rest-completion-tax-and-counter-resumption'),
    'c04-tax-force': ('04', '20261207-120317-party-equipment-purchase-boundary-tax-force', 'tax-force-real-queue'),
    'c04-hospital-priority': ('04', '20261207-120854-party-equipment-purchase-hospital-priority', 'actual-tax-buy-priority-and-hospital-resumption'),
    'c04-model-hide-cancellation': ('04', '20261207-124957-party-equipment-purchase-display-contention', 'declared-original-model-child-hide-and-native-order-cancellation'),
}
VIEWPORT_RUN = '20261207-123534-party-equipment-purchase-boundary-viewports'
for viewport in ['1920-full', '1920-safe', '2400-full', '2400-safe']:
    CASES['c04-viewport-' + viewport] = ('04', VIEWPORT_RUN, 'native-pointers-and-declared-caption-' + viewport)

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def entry(path):
    return {'path': str(path), 'sha256': sha(path)}

result = {'reviewer': 'R-media', 'status': 'assigned-media-scope-complete',
          'unityOrProductWrites': False, 'fullFramesExtracted': 0, 'cases': []}
for label, (candidate, run, stem) in CASES.items():
    folder = MEDIA / label
    manifest = PRODUCT / 'client/Library/GameCLI/MultiPartyBattle/acceptance' / run / (stem + '-raw-manifest.json')
    scan_path = folder / 'scan.json'
    scan = json.loads(scan_path.read_text(encoding='utf-8-sig'))
    video_info = json.loads((folder / 'video.json').read_text(encoding='utf-8-sig'))
    item = {'label': label, 'candidate': candidate, 'run': run,
            'sourceManifest': entry(manifest), 'video': entry(folder / 'review.mp4'),
            'encoding': video_info, 'scan': entry(scan_path), 'metadata': scan['metadata'],
            'readTimelineAtlases': [entry(Path(a['image'])) | {'textIndex': entry(Path(a['index']))} for a in scan['timeline_atlases']]}
    inspect_path = folder / 'inspect.json'
    if inspect_path.exists():
        inspect = json.loads(inspect_path.read_text(encoding='utf-8-sig'))
        atlas = inspect['event_atlas']
        item['inspect'] = entry(inspect_path)
        item['readEventAtlas'] = entry(Path(atlas['image'])) | {'textIndex': entry(Path(atlas['index'])), 'startSeconds': atlas['start_seconds'], 'endSeconds': atlas['end_seconds']}
    result['cases'].append(item)
result['candidateManifests'] = [entry(PRODUCT / ('client/Library/GameCLI/EquipmentPurchase/candidate' + value + '/manifest.json')) for value in ['03', '04']]
viewport_folder = PRODUCT / 'client/Library/GameCLI/MultiPartyBattle/acceptance' / VIEWPORT_RUN
result['nativeViewportImages'] = []
for label in ['1920-full', '1920-safe', '2400-full', '2400-safe', '2160-full', '2340-full']:
    png = viewport_folder / ('actual-original-caption-' + label + '.png')
    geometry = viewport_folder / ('actual-native-attribute-geometry-' + label + '.json')
    safe = viewport_folder / ('native-safe-area-' + label + '.json')
    dimensions = struct.unpack('>II', png.read_bytes()[16:24])
    result['nativeViewportImages'].append({
        'label': label, 'readNativeImage': entry(png), 'pngWidth': dimensions[0], 'pngHeight': dimensions[1],
        'readGeometry': entry(geometry), 'geometry': json.loads(geometry.read_text(encoding='utf-8-sig')),
        'readSafeAreaResponse': entry(safe), 'normalizedSafeAreaResponse': json.loads(safe.read_text(encoding='utf-8-sig')),
        'scope': 'Declared visual fixture using original template and earlier real caption; no new sale or chapter claim',
        'clickScope': 'Actual original Forge/Close pointers audited by R' if label.startswith(('1920', '2400')) else 'Static geometry only; no click claim',
    })
result['viewportRelatedAuditEvidence'] = [entry(viewport_folder / name) for name in [
    'viewports-scoped-result.json', 'scoped-result.json', 'geometry-fixture-original-real-caption-source.json',
    'restoration-summary.json', 'candidate-after.json',
]]
result['preservedToolFailure'] = entry(PRODUCT / 'client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-122908-party-equipment-purchase-boundary-viewports/failure.json')
last_run = PRODUCT / 'client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-124957-party-equipment-purchase-display-contention'
canvas_path = last_run / 'actual-current-native-canvas-configuration.json'
canvas_snapshot = json.loads(canvas_path.read_text(encoding='utf-8-sig'))
result['lastRunRelatedAuditEvidence'] = [entry(last_run / name) for name in ['display-and-contention-scoped-result.json', 'model-hide-real-frames.jsonl', 'restoration-summary.json']]
result['readCurrentCanvasSnapshot'] = entry(canvas_path) | {'screen': canvas_snapshot['screen'], 'canvases': canvas_snapshot['canvases'], 'scope': 'Only this sampling instant; not retrospective per-size sampling for run123534'}
result['limitations'] = [
    'Business and exact ledger/route assertions belong to R acceptance, not pixel inspection.',
    'Rest videos show UIInn and occlude world routes; some other routes are partly off camera.',
    'Earlier and 1920 viewport videos are 720x1280; 2400 viewport videos are 720x1600. Six native PNGs preserve 1080-wide viewport visual evidence.',
    'Safe cases declare simulated safety margins, not physical device safeArea. Native safe-area response files contain ApplySafeArea normalized anchor arrays, not CanvasScaler measurements; no per-viewport CanvasScaler sampling is claimed. Screen and raycast evidence is independently audited by R.',
    '2160/2340 cover static geometry only. Viewport fixture does not certify a fresh purchase or natural chapter progression.',
    'No Unity Inspector session was performed by R-media.',
]
(Path(__file__).parent / 'INDEX.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(json.dumps({'cases': len(result['cases']), 'output': str(Path(__file__).parent / 'INDEX.json')}, ensure_ascii=False))
