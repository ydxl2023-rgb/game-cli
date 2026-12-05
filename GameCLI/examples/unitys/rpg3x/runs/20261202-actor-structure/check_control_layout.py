"""Check single-line control headers in handwritten Battle root files.

This scoped check is not a C# parser. Multiline headers and embedded controls
inside lambdas require manual review; third-party Maths sources are excluded.
"""
import json
from pathlib import Path
import re


def inline_body(line):
    match = re.match(r'^\s*(?:else\s+)?(?:if|for|foreach|while)\s*\(', line)
    if not match:
        return bool(re.match(r'^\s*else\s+(?!if\b|//)\S', line))
    depth = 1
    quoted = False
    escaped = False
    for index in range(match.end(), len(line)):
        char = line[index]
        if quoted:
            if escaped:
                escaped = False
            elif char == '\\':
                escaped = True
            elif char == '"':
                quoted = False
        elif char == '"':
            quoted = True
        elif char == '(':
            depth += 1
        elif char == ')':
            depth -= 1
            if depth == 0:
                tail = line[index + 1:].strip()
                return bool(tail and not tail.startswith('//'))
    return False


for bad in (
    'if (level <= 0) throw new Exception();',
    'if (!actor.TryGetSkill(id, out var skill)) return false;',
    'foreach (var item in items) item.Update();',
    'for (int i = 0; i < 3; i++) Do();',
    'else Do();',
):
    assert inline_body(bad), bad
for good in (
    'if (level <= 0)',
    'if (!actor.TryGetSkill(id, out var skill))',
    'foreach (var item in items)',
    'else',
    'if (text == "(") // A parenthesis in a literal.',
):
    assert not inline_body(good), good

root = Path(__file__).resolve().parents[2] / 'client/Assets/Scripts/Systems/Fight/Battle'
issues = []
for path in sorted(root.glob('*.cs')):
    for number, line in enumerate(path.read_text(encoding='utf-8-sig').splitlines(), 1):
        if inline_body(line):
            issues.append({'file': path.name, 'line': number})
print(json.dumps({'passed': not issues, 'fixtureCases': 10, 'issues': issues}))
raise SystemExit(1 if issues else 0)
