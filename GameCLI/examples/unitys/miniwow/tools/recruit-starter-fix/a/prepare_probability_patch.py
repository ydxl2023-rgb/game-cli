"""Prepare isolated minimal display hunks; never write production Assets or invoke Unity."""
import difflib
import hashlib
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
GAMECLI = ROOT.parents[2]
changes = []


def prepare(relative, operation):
    path = ROOT / relative
    before = path.read_text(encoding="utf-8-sig")
    after = operation(before)
    assert after != before, relative
    target = HERE / "candidate" / relative
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text(after, encoding="utf-8")
    changes.append({
        "path": path.relative_to(GAMECLI).as_posix(),
        "beforeSha256": hashlib.sha256(path.read_bytes()).hexdigest(),
        "candidateSha256": hashlib.sha256(target.read_bytes()).hexdigest(),
        "before": before,
        "after": after,
    })


def replace(text, old, new, count=1):
    assert text.count(old) == count, (old, text.count(old), count)
    return text.replace(old, new)


def view(text):
    text = replace(text,
        '    /// <param name="step">Source-backed first-call rule.</param>\n',
        '    /// <param name="recruit">Rule owner supplying the current effective call probabilities.</param>\n'
        '    /// <param name="step">Source-backed first-call rule.</param>\n')
    text = replace(text,
        '    public void Invalidate(HomeVillageEntity village, Config.RecruitStep step, long gems)\n',
        '    public void Invalidate(HomeVillageEntity village, RecruitEntity recruit, Config.RecruitStep step, long gems)\n')
    text = replace(text,
        '        vm.ThirdName = CommonText.Get(candidates[2].NameTextID);\n',
        '        vm.ThirdName = CommonText.Get(candidates[2].NameTextID);\n'
        '        vm.FirstProbability = FormatProbability(recruit.GetCallProbability(saved, step, candidates[0].ID));\n'
        '        vm.SecondProbability = FormatProbability(recruit.GetCallProbability(saved, step, candidates[1].ID));\n'
        '        vm.ThirdProbability = FormatProbability(recruit.GetCallProbability(saved, step, candidates[2].ID));\n')
    text = replace(text,
        '    /// <summary>Sends the displayed result identity without starting another economic operation.</summary>\n',
        '    /// <summary>Formats the source rounded basis-point probability without deciding the recruitment rule.</summary>\n'
        '    /// <param name="fraction">Effective probability supplied by the rule owner.</param>\n'
        '    /// <returns>The source two-decimal percentage, including an explicit zero chance.</returns>\n'
        '    private static string FormatProbability(float fraction)\n'
        '    {\n'
        '        double basisPoints = System.Math.Round(fraction * 10000d);\n'
        '\n'
        '        return (basisPoints / 100d).ToString("F2") + "%";\n'
        '    }\n'
        '\n'
        '    /// <summary>Sends the displayed result identity without starting another economic operation.</summary>\n')
    return text


def vm(text):
    assert text.endswith('}\n')
    return text[:-2] + '''
    /// <summary>Current effective chance of the first source candidate.</summary>
    [Binding(typeof(SyncText))]
    string firstProbability;

    /// <summary>Current effective chance of the second source candidate.</summary>
    [Binding(typeof(SyncText))]
    string secondProbability;

    /// <summary>Current effective chance of the third source candidate.</summary>
    [Binding(typeof(SyncText))]
    string thirdProbability;
}
'''


def system(text):
    text = replace(text,
        'widget.Invalidate(home.village, Config.Excel.recruitStepConfig[recruit.selectedStep],',
        'widget.Invalidate(home.village, recruit, Config.Excel.recruitStepConfig[recruit.selectedStep],', 2)
    return replace(text,
        'widget.Invalidate(home.village, step, home.Snapshot().profile.gem);',
        'widget.Invalidate(home.village, recruit, step, home.Snapshot().profile.gem);')


AUTHOR_METHOD = '''    /// <summary>Binds only the three existing source probability labels on the current recruitment page.</summary>
    /// <param name="dryRun">Whether to report the exact aliases without changing the asset.</param>
    /// <returns>The native label plan and formal Metadata generation result.</returns>
    public static string BindCallProbabilities(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before authoring recruitment bindings.");

        string path = folder + "/UIRecruitCall.prefab";
        var rows = new JArray();
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var nodes = root.GetComponentsInChildren<Transform>(true);
            string[] aliases = { "FirstProbability", "SecondProbability", "ThirdProbability" };
            for (int index = 0; index < aliases.Length; index++)
            {
                string original = "Call_heroSpine_" + index + "_probTxt";
                string alias = aliases[index];
                var label = nodes.Single(node => node.name == original || node.name == alias);
                if (!label.GetComponent<Text>())
                    throw new InvalidOperationException("Original probability label has no Text: " + original);

                rows.Add(new JObject {
                    ["source"] = original,
                    ["currentName"] = label.name,
                    ["bindingName"] = alias
                });
                if (!dryRun)
                    label.name = alias;
            }

            if (!dryRun)
                PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        var report = new JObject {
            ["ok"] = true,
            ["dryRun"] = dryRun,
            ["path"] = path,
            ["guid"] = AssetDatabase.AssetPathToGUID(path),
            ["labels"] = rows
        };
        if (dryRun)
            return report.ToString();

        var preview = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(
            path, nameof(UIRecruitCall), nameof(VMRecruitCall), true));
        if (!(bool)preview["ok"])
            throw new InvalidOperationException(preview.ToString());

        var metadata = JObject.FromObject(WidgetMetadataPrefabGenerator.Generate(
            path, nameof(UIRecruitCall), nameof(VMRecruitCall), false));
        if (!(bool)metadata["ok"])
            throw new InvalidOperationException(metadata.ToString());

        AssetDatabase.SaveAssets();
        report["metadataPreview"] = preview;
        report["metadata"] = metadata;

        return report.ToString();
    }

'''


def author(text):
    text = replace(text, 'using Newtonsoft.Json.Linq;\n',
                   'using Newtonsoft.Json.Linq;\nusing Oathx.Widget.Editor;\n')
    return replace(text,
        '    /// <summary>Consumes one source-backed authoring request outside Play Mode.</summary>\n',
        AUTHOR_METHOD + '    /// <summary>Consumes one source-backed authoring request outside Play Mode.</summary>\n')


prepare('client/Assets/Scripts/Systems/Recruit/UI/UIRecruitCall.cs', view)
prepare('client/Assets/Scripts/Systems/Recruit/VM/VMRecruitCall.cs', vm)
prepare('client/Assets/Scripts/Systems/Recruit/RecruitSystem.cs', system)
prepare('client/Assets/Editor/MiniwowChapterSetup.cs', author)
patch = ''.join(''.join(difflib.unified_diff(
    row['before'].splitlines(keepends=True), row['after'].splitlines(keepends=True),
    fromfile='a/' + row['path'], tofile='b/' + row['path'])) for row in changes)
(HERE / 'probability-display.patch').write_text(patch, encoding='utf-8')
(HERE / 'SOURCE-HASHES.json').write_text(json.dumps([
    {key: value for key, value in row.items() if key not in {'before', 'after'}} for row in changes
], ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(json.dumps({'patch': str(HERE / 'probability-display.patch'), 'files': len(changes)}))
