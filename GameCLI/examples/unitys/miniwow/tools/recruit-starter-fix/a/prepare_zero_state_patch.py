"""Prepare incremental source call=1 markers without touching formal Assets or Unity."""
import difflib
import hashlib
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
GAMECLI = ROOT.parents[2]
changes = []


def replace(text, old, new, count=1):
    assert text.count(old) == count, (old, text.count(old))
    return text.replace(old, new)


def prepare(relative, operation):
    source = ROOT / relative
    before = source.read_text(encoding='utf-8-sig')
    after = operation(before)
    target = HERE / 'candidate-zero' / relative
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text(after, encoding='utf-8')
    changes.append(dict(path=source.relative_to(GAMECLI).as_posix(),
        beforeSha256=hashlib.sha256(source.read_bytes()).hexdigest(),
        candidateSha256=hashlib.sha256(target.read_bytes()).hexdigest(), before=before, after=after))


def view(text):
    text = replace(text, '''        vm.FirstProbability = FormatProbability(recruit.GetCallProbability(saved, step, candidates[0].ID));
        vm.SecondProbability = FormatProbability(recruit.GetCallProbability(saved, step, candidates[1].ID));
        vm.ThirdProbability = FormatProbability(recruit.GetCallProbability(saved, step, candidates[2].ID));
''', '''        float firstProbability = recruit.GetCallProbability(saved, step, candidates[0].ID);
        float secondProbability = recruit.GetCallProbability(saved, step, candidates[1].ID);
        float thirdProbability = recruit.GetCallProbability(saved, step, candidates[2].ID);
        vm.FirstProbability = FormatProbability(firstProbability);
        vm.SecondProbability = FormatProbability(secondProbability);
        vm.ThirdProbability = FormatProbability(thirdProbability);
        vm.FirstUnavailableVisible = firstProbability <= 0;
        vm.SecondUnavailableVisible = secondProbability <= 0;
        vm.ThirdUnavailableVisible = thirdProbability <= 0;
''')
    text = replace(text,
        '    /// <returns>The source two-decimal percentage, including an explicit zero chance.</returns>',
        '    /// <returns>The source two-decimal percentage, or no text for the source unavailable state.</returns>')
    return replace(text,
        '    private static string FormatProbability(float fraction)\n    {\n',
        '    private static string FormatProbability(float fraction)\n    {\n'
        '        if (fraction <= 0)\n            return string.Empty;\n\n')


def vm(text):
    assert text.endswith('}\n')
    return text[:-2] + '''
    /// <summary>Whether the first candidate uses the original zero-chance check marker.</summary>
    [Binding(typeof(SyncVisible))]
    bool firstUnavailableVisible;

    /// <summary>Whether the second candidate uses the original zero-chance check marker.</summary>
    [Binding(typeof(SyncVisible))]
    bool secondUnavailableVisible;

    /// <summary>Whether the third candidate uses the original zero-chance check marker.</summary>
    [Binding(typeof(SyncVisible))]
    bool thirdUnavailableVisible;
}
'''


HELPER = '''    /// <summary>Restores the source call-controller check marker using already imported independent sprites.</summary>
    /// <param name="probability">Existing source label locating the unchanged candidate geometry.</param>
    /// <param name="alias">Metadata name of the candidate's zero-chance container.</param>
    private static void RestoreCallUnavailable(RectTransform probability, string alias)
    {
        var container = probability.parent.Find(alias) as RectTransform;
        if (!container)
        {
            container = new GameObject(alias, typeof(RectTransform)).GetComponent<RectTransform>();
            container.SetParent(probability.parent, false);
        }

        container.gameObject.layer = probability.gameObject.layer;
        container.anchorMin = probability.anchorMin;
        container.anchorMax = probability.anchorMax;
        container.pivot = Vector2.up;
        container.sizeDelta = new Vector2(120f, 120f);
        // Source probability center (111,342); marker top-left (72,-6), both scaled by 1.5.
        container.anchoredPosition = probability.anchoredPosition + new Vector2(-58.5f, 522f);
        container.SetSiblingIndex(probability.GetSiblingIndex() + 1);
        string[] names = { "SourceCallBackground", "SourceCallCheck" };
        string[] images = { "common_bg_4", "common_icon_4_0" };
        Vector2[] positions = { Vector2.zero, new Vector2(28.5f, -25.5f) };
        Vector2[] sizes = { new Vector2(120f, 120f), new Vector2(70.5f, 58.5f) };
        for (int index = 0; index < names.Length; index++)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "/Call/" + images[index] + ".png");
            if (!sprite)
                throw new InvalidOperationException("Source call marker sprite is missing: " + images[index]);

            var node = container.Find(names[index]) as RectTransform;
            if (!node)
            {
                node = new GameObject(names[index], typeof(RectTransform), typeof(Image))
                    .GetComponent<RectTransform>();
                node.SetParent(container, false);
            }

            node.gameObject.layer = probability.gameObject.layer;
            node.anchorMin = Vector2.up;
            node.anchorMax = Vector2.up;
            node.pivot = Vector2.up;
            node.anchoredPosition = positions[index];
            node.sizeDelta = sizes[index];
            var image = node.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
        }

        container.gameObject.SetActive(false);
    }

'''


def author(text):
    text = replace(text,
        '            string[] aliases = { "FirstProbability", "SecondProbability", "ThirdProbability" };\n',
        '            string[] aliases = { "FirstProbability", "SecondProbability", "ThirdProbability" };\n'
        '            string[] markers = { "FirstUnavailableVisible", "SecondUnavailableVisible",\n'
        '                "ThirdUnavailableVisible" };\n')
    text = replace(text,
        '                    ["bindingName"] = alias\n',
        '                    ["bindingName"] = alias,\n'
        '                    ["zeroMarker"] = markers[index]\n')
    text = replace(text,
        '                if (!dryRun)\n                    label.name = alias;\n',
        '                if (!dryRun)\n                {\n'
        '                    label.name = alias;\n'
        '                    RestoreCallUnavailable((RectTransform)label, markers[index]);\n'
        '                }\n')
    return replace(text,
        '    /// <summary>Consumes one source-backed authoring request outside Play Mode.</summary>\n',
        HELPER + '    /// <summary>Consumes one source-backed authoring request outside Play Mode.</summary>\n')


prepare('client/Assets/Scripts/Systems/Recruit/UI/UIRecruitCall.cs', view)
prepare('client/Assets/Scripts/Systems/Recruit/VM/VMRecruitCall.cs', vm)
prepare('client/Assets/Editor/MiniwowChapterSetup.cs', author)
(HERE / 'zero-state-display.patch').write_text(''.join(''.join(difflib.unified_diff(
    r['before'].splitlines(keepends=True),r['after'].splitlines(keepends=True),
    fromfile='a/'+r['path'],tofile='b/'+r['path'])) for r in changes),encoding='utf8')
(HERE / 'ZERO-STATE-HASHES.json').write_text(json.dumps([
    {k:v for k,v in r.items() if k not in {'before','after'}} for r in changes
],indent=2)+'\n',encoding='utf8')
print(json.dumps({'patch':str(HERE/'zero-state-display.patch'),'files':len(changes)}))
