"""Atomic-file control and independent-media gates; never calls Unity or alters evidence."""
import hashlib
import json
from pathlib import Path


class RequestedStop(BaseException):
    """Unwind business contexts normally, including recorder/driver finally blocks."""


class ControlFile:
    def __init__(self, path, candidate_sha):
        self.path = Path(path) if path else None
        self.candidate_sha = candidate_sha

    def read(self):
        if self.path is None or not self.path.exists():
            return {}
        data = json.loads(self.path.read_bytes())
        assert data.get('candidateSha256') == self.candidate_sha, 'Control file belongs to another frozen candidate'
        return data

    def stop_reason(self):
        data = self.read()
        return str(data.get('reason') or 'Requested normal stop') if data.get('stop') else None

    def clip(self, label, manifest):
        row = self.read().get('clips', {}).get(label)
        if not row:
            return 'pending'
        assert row.get('status') in ('pending', 'passed', 'failed')
        if row['status'] != 'pending':
            assert row.get('reviewer'), 'A non-pending media result must identify its independent reviewer'
            assert row.get('manifestSha256') == hashlib.sha256(Path(manifest).read_bytes()).hexdigest(), 'Media reviewed different capture bytes'
        return row['status']
