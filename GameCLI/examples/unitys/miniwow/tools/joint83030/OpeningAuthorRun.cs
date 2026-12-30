using System;
using System.IO;
using UnityEditor;

/// <summary>One-shot authoring and bundle verification in an idle editor.</summary>
public static class OpeningAuthorRun
{
    [InitializeOnLoadMethod]
    private static void Install()
    {
        EditorApplication.update += Poll;
    }

    private static void Poll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        EditorApplication.update -= Poll;
        const string area = "Library/GameCLI/Joint83030/";
        if (File.Exists(area + "authored.txt") && File.Exists(area + "author.request") && !File.Exists(area + "build.txt"))
        {
            Build();

            return;
        }

        if (!File.Exists(area + "author.request") || File.Exists(area + "author.started"))
            return;

        File.WriteAllText(area + "author.started", DateTime.UtcNow.ToString("O"));
        try
        {
            MiniwowHomeHighlightSetup.Install();
            File.WriteAllText(area + "authored.txt", MiniwowOpeningHealthSetup.Install());
            EditorApplication.update += Poll;
        }
        catch (Exception error)
        {
            File.WriteAllText(area + "author.error", error.ToString());
        }
    }

    private static void Build()
    {
        try
        {
            OpeningBundleCheck.Schedule();
        }
        catch (Exception error)
        {
            File.WriteAllText("Library/GameCLI/Joint83030/schedule.error", error.ToString());
        }
    }
}


