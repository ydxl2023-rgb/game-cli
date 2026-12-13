"""Prepare exact reuse/checkpoint inputs without Unity, Play, or a new round/session."""
import json
from pathlib import Path
import natural_resume

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
LAST = ROOT / 'client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-134930-party-hero-completion-batch'


def prepare():
    previous = json.loads((LAST / 'suite-checkpoints.json').read_bytes())
    kept = previous['kept']
    checkpoint = LAST / 'natural-129-thirteen-real-wins-preferences.json'
    provenance = LAST / 'NATURAL-13-PROVENANCE.json'
    hunts = natural_resume.prior_hunts(provenance)
    natural_resume.validate_resume(checkpoint, provenance, hunts)
    for key in list(kept):
        if key.startswith(('mechanism-report-', 'mechanism-contract-', 'blockedMechanism', 'native-blocked')):
            del kept[key]
    kept.update({'natural-resume': str(checkpoint), 'natural-resume-provenance': str(provenance),
                 'naturalHunts': hunts})
    result = {**previous, 'kept': kept, 'closedRound': 4, 'notRoundStarted': True,
        'reviewedResults': str(HERE / 'REVIEWED-CASES-TOTAL04.json'),
        'reviewedResultsSha256': natural_resume.digest(HERE / 'REVIEWED-CASES-TOTAL04.json'),
        'oldCheckpoints': str(LAST / 'suite-checkpoints.json'),
        'oldCheckpointsSha256': natural_resume.digest(LAST / 'suite-checkpoints.json'),
        'exactEarnedCheckpointSha256': natural_resume.CHECKPOINT_SHA,
        'exactEarnedProvenanceSha256': natural_resume.PROVENANCE_SHA,
        'noSeedSelection': True, 'priorSources': 13,
        'boundary': 'All13 old real source hashes/frozen encounters reused. New E01 traces before Home resumes; no8+8craft reset, no XP/material/time injection. New candidate references must compile/freeze before the sole final lease.'}
    path = HERE / 'TOTAL05-REUSE-CHECKPOINTS.json'
    path.write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps({'offlineOnly': True, 'unityTouched': False, 'roundStarted': False,
        'checkpointPath': str(path), 'sha256': natural_resume.digest(path), 'realPriorSources': len(hunts)}, indent=2))
    return path


if __name__ == '__main__':
    prepare()
