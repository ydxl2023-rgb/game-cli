"""Validate earned total04 inputs offline; this module never invokes Unity."""
import hashlib
import json
from pathlib import Path

CHECKPOINT_SHA = '3fcce62a66e95b7dfdb354b105437a09b67fab8f30462594ae37f8d78877a652'
PROVENANCE_SHA = '90d5fa55b18ea9dcdfedc8ac3a684ad432daaaed550522656f8d168c57cf39dd'
VILLAGE = 'home.homeentity.village'


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def validate_resume(path, provenance_path, hunts):
    assert digest(path) == CHECKPOINT_SHA, 'Earned13 checkpoint drift'
    assert digest(provenance_path) == PROVENANCE_SHA, 'Earned13 provenance drift'
    proof = json.loads(Path(provenance_path).read_bytes())
    saved = json.loads(json.loads(Path(path).read_bytes())[VILLAGE])
    receipts = {key: value for key, value in saved['heroExperienceReceipts'].items() if value['heroId'] == 129}
    assert saved['growth']['129'] == {'star': 1, 'level': 1, 'exp': 780}
    assert len(hunts) == len(receipts) == 13 and set(hunts) == set(receipts)
    assert not proof['seedSelection'] and not proof['syntheticExperience']
    for key, record in hunts.items():
        assert record['receipt'] == receipts[key]
        assert record['receipt']['amount'] == record['receipt']['credited'] == 60
        assert record['origin'] == 'total04-prior-earned-real-source'
        assert record['priorCheckpointSha256'] == CHECKPOINT_SHA
        frozen = record['frozenHunt']
        assert frozen['heroId'] == 129 and frozen['receiptId'] == record['source'] == key.split(':', 1)[1]
        assert frozen['experienceVersion'] > 0 and frozen['experience'] == 60 and frozen['won']
        assert record['source'] in saved['explore']['eventReceipts']
        assert digest(record['tracePath']) == record['traceSha256']
        assert proof['receiptFirstAppearances'][key]['receipt'] == record['receipt']
    return json.loads(json.dumps(hunts))


def prior_hunts(provenance_path):
    proof = json.loads(Path(provenance_path).read_bytes())
    trace_ref = next(row for row in proof['lineage'] if row['path'].endswith('natural-experience-native.jsonl'))
    trace_path = Path(trace_ref['path'])
    assert digest(trace_path) == trace_ref['sha256']
    wanted = proof['receiptFirstAppearances']
    found = {}
    for number, raw in enumerate(trace_path.open(encoding='utf-8-sig'), 1):
        frame = json.loads(raw)
        for dispatch in frame['save'].get('explore', {}).get('dispatches', {}).values():
            frozen = dispatch.get('hunting')
            if not frozen or frozen['heroId'] != 129:
                continue
            key = '129:' + frozen['receiptId']
            if key in wanted and key not in found:
                found[key] = {'source': frozen['receiptId'], 'receipt': wanted[key]['receipt'],
                    'monster': frozen['monsterId'], 'event': frozen['eventId'],
                    'healthAfter': frozen['healthAfter'], 'frozenHunt': frozen,
                    'nativeFrame': frame['frame'], 'nativeUtcTicks': frame['utc'], 'traceLine': number,
                    'tracePath': str(trace_path), 'traceSha256': trace_ref['sha256'],
                    'priorCheckpointSha256': CHECKPOINT_SHA, 'origin': 'total04-prior-earned-real-source'}
    assert len(found) == 13, 'All13 require independently observed real frozen encounters, not only receipts'
    return found
