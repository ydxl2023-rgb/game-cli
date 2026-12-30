using System;
using System.IO;
using System.Reflection;
using UnityEditor;

/// <summary>Runs the requested single prefab edit only inside an idle development editor.</summary>
public static class ChapterTerminalRun
{
    /// <summary>Waits for imports before authoring.</summary>
    [InitializeOnLoadMethod]
    private static void Install()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Consumes a local one-shot request and records the persisted prefab verification.</summary>
    private static void Poll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        EditorApplication.update -= Poll;
        const string area = "Library/GameCLI/Joint5357/";
        if (!File.Exists(area + "author.request") || File.Exists(area + "author.txt"))
            return;

        try
        {
            var type = Assembly.Load(File.ReadAllBytes("../tools/joint5357/terminal/ChapterTerminalAuthor.dll"))
                .GetType("ChapterTerminalAuthor", true);
            var result = type.GetMethod("Install").Invoke(null, null);
            File.WriteAllText(area + "author.txt", result + Environment.NewLine + type.GetMethod("Verify").Invoke(null, null));
        }
        catch (Exception exception)
        {
            File.WriteAllText(area + "author-error.txt", exception.ToString());
            throw;
        }
    }
}
