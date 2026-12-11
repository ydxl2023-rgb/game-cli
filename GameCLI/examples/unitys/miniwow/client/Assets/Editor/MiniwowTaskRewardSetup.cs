using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Validates the enabled chapter reward catalog before refreshing its existing native bindings.</summary>
[InitializeOnLoad]
public static class MiniwowTaskRewardSetup
{
    /// <summary>Explicit edit-time preview or binding request.</summary>
    private const string requestPath = "Library/GameCLI/NextCapabilityBatch/task-reward-setup.request";

    /// <summary>Registers the queued native authoring operation.</summary>
    static MiniwowTaskRewardSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Checks real item assets and enabled chapter rewards before applying the existing binder.</summary>
    private static void OnUpdate()
    {
        if (!File.Exists(requestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        var input = JObject.Parse(File.ReadAllText(requestPath));
        File.Delete(requestPath);
        string resultPath = (string)input["resultPath"];
        try
        {
            MiniwowAndroidBuildSetup.RequireIdentity();
            var items = Read("HomeBuildingItem");
            var chapters = Read("TaskChapter");
            var tasks = Read("Task");
            var activations = Read("RecruitResult").Children<JProperty>().Select(row => row.Value)
                .Where(row => (int?)row["AutoUseItemID"] > 0)
                .Select(row => (int)row["AutoUseItemID"]).ToArray();
            int chapterId = (int)Read("TaskSetting").Children<JProperty>().Single().Value["InitialChapterID"];
            var checkedRewards = new JArray();
            while (chapterId > 0)
            {
                var chapter = chapters[chapterId.ToString()];
                foreach (int taskId in chapter["TaskIDs"].Values<int>())
                {
                    foreach (var reward in tasks[taskId.ToString()]["Rewards"])
                    {
                        int itemId = (int)reward["Id"];
                        if (activations.Contains(itemId))
                            continue;

                        var item = items[itemId.ToString()];
                        if (item == null || !AssetDatabase.LoadAssetAtPath<Sprite>((string)item["IconPath"]))
                            throw new InvalidOperationException("Enabled task reward lacks its original sprite: "
                                + itemId);

                        checkedRewards.Add(new JObject {
                            ["taskId"] = taskId,
                            ["itemId"] = itemId,
                            ["path"] = item["IconPath"].DeepClone()
                        });
                    }
                }

                chapterId = (int)chapter["NextChapterID"];
            }

            bool dryRun = (bool)input["dryRun"];
            const string prefabPath = "Assets/Data/Widgets/Opening/UIHomeOpening.prefab";
            string guid = AssetDatabase.AssetPathToGUID(prefabPath);
            if (!dryRun)
                MiniwowStoryDetailsSetup.RefreshRewardItems();

            if (guid != AssetDatabase.AssetPathToGUID(prefabPath))
                throw new InvalidOperationException("Existing reward page identity changed.");

            File.WriteAllText(resultPath, new JObject {
                ["ok"] = true,
                ["dryRun"] = dryRun,
                ["prefabGuid"] = guid,
                ["rewards"] = checkedRewards
            }.ToString());
        }
        catch (Exception exception)
        {
            File.WriteAllText(resultPath, new JObject {
                ["ok"] = false,
                ["error"] = exception.ToString()
            }.ToString());
            Debug.LogException(exception);
        }
    }

    /// <summary>Reads the product's exported table without initializing runtime state.</summary>
    /// <param name="name">Generated configuration table name.</param>
    /// <returns>The generated data dictionary.</returns>
    private static JObject Read(string name)
    {
        return (JObject)JObject.Parse(File.ReadAllText("Assets/Data/Jsons/Excels/" + name + "Config.bytes"))["data"];
    }
}
