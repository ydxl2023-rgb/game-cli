"""Verify imported Unity sprite borders against recovered original FGUI data."""
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
rows = json.loads((ROOT / 'tools/ui-polish/slice-borders.json').read_text(encoding='utf8'))
issues = []
for row in rows:
    metadata = ROOT / 'client' / (row['path'] + '.meta')
    text = metadata.read_text(encoding='utf8')
    match = re.search(r'spriteBorder: \{([^}]+)\}', text)
    actual = [float(value) for value in re.findall(r':\s*([-\d.]+)', match.group(1))] if match else None
    if actual != row['border']:
        issues.append({'path': row['path'], 'expected': row['border'], 'actual': actual})

report = {'passed': not issues, 'checked': len(rows), 'issues': issues}
(ROOT / 'tools/ui-polish/border-report.json').write_text(json.dumps(report, indent=2), encoding='utf8')
print(json.dumps(report))
raise SystemExit(0 if not issues else 1)
