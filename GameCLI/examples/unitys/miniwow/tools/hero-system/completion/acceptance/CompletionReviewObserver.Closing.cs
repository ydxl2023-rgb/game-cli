using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Declared low-health resolver input, separate from presentation lifecycle injection.</summary>
public static partial class CompletionReviewObserver
{
    /// <summary>Reads or delivers a real pointer to the original result Return button only.</summary>
    /// <param name="click">Whether to deliver one actual checked pointer.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    public static string ResultReturn(bool click)
    {
        var screen = UnityEngine.Object.FindObjectOfType<UIFight>();
        if (!screen)
            return JsonConvert.SerializeObject(new { ready = false, reason = "UIFight not opened" });

        var passage = ClosingNative.Read(screen, "passage");
        var outcome = ClosingNative.Read(passage, "outcomeView");
        var buttons = new[] { "returnButton", "finalReturnButton" }.Select(name =>
            (UnityEngine.UI.Button)ClosingNative.Read(outcome, name)).Where(button =>
                button.gameObject.activeInHierarchy).ToArray();
        if (buttons.Length != 1)
            return JsonConvert.SerializeObject(new { ready = false, activeReturns = buttons.Length });

        var overlays = new[]
        {
            (UnityEngine.GameObject)ClosingNative.Read(passage, "loading"),
            ((UnityEngine.UI.Image)ClosingNative.Read(passage, "iris")).gameObject,
            ((UnityEngine.UI.Image)ClosingNative.Read(passage, "entryLoadingFade")).gameObject
        };

        bool revealed = overlays.All(node => !node.activeInHierarchy);
        var evidence = Button(buttons[0]);
        bool ready = revealed && (bool)evidence["active"] && (bool)evidence["interactable"]
            && (bool)evidence["ownsRaycast"];
        object pointer = click && ready ? Deliver(buttons[0]) : null;

        return JsonConvert.SerializeObject(new { ready, revealed, evidence, pointer,
            originalNavigation = CompletionPlaybackDriver.ClosingStatus() });
    }

    /// <summary>Produces and retains one first-attempt real report without editing original monsters or selecting a seed.</summary>
    /// <param name="inputPath">Retained declared ownership and growth input.</param>
    /// <param name="heroId">Original identity selected by the declared scope.</param>
    /// <param name="outputPath">Fresh first-attempt resolver output.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    public static string LowHealthHideReport(string inputPath, int heroId, string outputPath)
    {
        if ((heroId != 152 && heroId != 158) || File.Exists(outputPath))
            throw new InvalidOperationException("Retain one first declared low-health report for original152 or158.");

        var saved = ReadInput(inputPath);
        if (!saved.recruit.heroes.Contains(heroId))
            throw new InvalidOperationException("Use the explicitly declared original ownership/growth fixture.");

        string original = JsonConvert.SerializeObject(saved);
        saved.healthPoints[heroId] = 1;
        int[][] ids = { new[] { heroId }, new[] { 125 }, new[] { 129 } };
        var party = ids.Select(lane => lane.Select(id => new HeroEntity(saved, id)).ToArray()).ToArray();
        try
        {
            var attributes = ids.SelectMany(lane => lane).Select(id => Attributes(saved, id)).ToArray();
            var report = FightResolver.Resolve(101005, party, attributes);

            var result = new JObject
            {
                ["input"] = inputPath,
                ["originalInput"] = JObject.Parse(original),
                ["declaredInput"] = JObject.FromObject(saved),
                ["onlyInputChange"] = "healthPoints." + heroId + "=1",
                ["singleHideHeroPerLane"] = heroId,
                ["otherOriginalLanes"] = JArray.FromObject(new[] { 125, 129 }),
                ["report"] = JObject.FromObject(report.Capture()),
                ["actualResolver"] = true,
                ["monsterDefinitionsChanged"] = false,
                ["seedChosenOrRetried"] = false,
                ["naturalAcquisitionClaimed"] = false,
                ["progressCommitted"] = false
            };

            File.WriteAllText(outputPath, result.ToString(Formatting.Indented));

            return result.ToString(Formatting.None);
        }
        finally
        {
            foreach (var hero in party.SelectMany(lane => lane))
                hero.Destroy();
        }
    }
}
