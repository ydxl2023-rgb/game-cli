"""Freeze the exact two-icon queue extension independently from sealed author/helper deliveries."""
from pathlib import Path
import difflib
import hashlib
import json

HERE = Path(__file__).resolve().parent
PRODUCT = HERE.parents[3]


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def method(text, signature):
    start = text.index(signature)
    end = text.index('{', start) + 1
    depth = 1
    while depth:
        depth += (text[end] == '{') - (text[end] == '}')
        end += 1
    return text[start:end]


def main():
    key = 'client/Assets/Editor/MiniwowBattleSettlementSetup.cs'
    source = PRODUCT / key
    baseline = HERE / 'after-fix05-author.cs.txt'
    assert sha(baseline) == '93a78eb403fb84c68482c808e64aba8d826c9f1962d6e31c6adaabd7584e47d8'
    before = baseline.read_text(encoding='utf8')
    after = source.read_text(encoding='utf8')
    for signature in ['private static void Import(JToken row)', 'public static string Install(bool dryRun)',
                      'internal void Build()']:
        assert method(before, signature) == method(after, signature)
    (HERE / source.name).write_bytes(source.read_bytes())
    (HERE / 'after-fix05-minimal.patch').write_text(''.join(difflib.unified_diff(before.splitlines(True),
        after.splitlines(True), fromfile='a/' + key, tofile='b/' + key)), encoding='utf8')
    request = HERE.parent / 'item70047-commonicon-native-request.json'
    assert sha(request) == 'db7582f10b4d5ddc2849715c8def66cead99c0ba5c453a4f85da1f5384e2eafa'
    (HERE / request.name).write_bytes(request.read_bytes())
    data = json.loads(request.read_text(encoding='utf8'))
    inputs = {row['prepared']['path']: row['prepared']['sha256'] for row in data['imports']}
    assert all(sha(Path(path)) == expected for path, expected in inputs.items())
    helper = PRODUCT / 'client/Assets/Editor/MiniwowBattleSettlementValidation.cs'
    assert sha(helper) == 'f8d6afadbc40cfac2342f800a0ffaeb0988d6424219586539c53875257abea24'
    assert not [issue for issue in json.loads((HERE / 'code-check.json').read_text(encoding='utf8'))['issues']
                if issue['severity'] == 'error']
    output = PRODUCT / 'client/Library/GameCLI/BattleSystem/development/item70047-icon-route/compile'
    compiled = json.loads((output / 'input-manifest.json').read_text(encoding='utf8'))
    assert compiled[key]['sha256'] == sha(source)
    log = (output / 'build.log').read_text(encoding='utf8')
    assert '0 Error(s)' in log or '0 个错误' in log
    frozen = {}
    for name in ['settlement-ui-fix05', 'settlement-ui-fix06', 'settlement-ui-fix07']:
        path = HERE.parent / name / 'manifest.json'
        previous = json.loads(path.read_text(encoding='utf8'))
        assert all(sha(PRODUCT / path) == expected for path, expected in previous['files'].items())
        frozen[name] = sha(path)
    manifest = {'scope': 'Exact item70047 two-icon preview/import-only queue; A Native pending',
        'payloadPath': key, 'payloadSha256': sha(source), 'expectedAuthorBaselineSha256': sha(baseline),
        'unchangedHelper07Sha256': sha(helper), 'requestPath': request.relative_to(PRODUCT).as_posix(),
        'requestSha256': sha(request), 'preparedDependencies': inputs,
        'files': {path.relative_to(PRODUCT).as_posix(): sha(path) for path in sorted(HERE.iterdir())
            if path.is_file() and path.name != 'manifest.json'},
        'offlineCompile': {'exitCode': 0, 'sources': len(compiled), 'references': 151,
            'inputManifestSha256': sha(output / 'input-manifest.json'),
            'buildLogSha256': sha(output / 'build.log'), 'output': str(output)},
        'frozenManifestsUnchanged': frozen,
        'nativeRequestFile': 'Library/GameCLI/BattleSystem/settlement-ui.request.json',
        'operations': ['item70047-preview', 'item70047-import']}
    path = HERE / 'manifest.json'
    path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
    print(json.dumps({'manifestSha256': sha(path), 'payloadSha256': sha(source), 'requestSha256': sha(request),
        'compileExitCode': 0}, indent=2))


if __name__ == '__main__':
    main()
