using System;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Imports reviewed original conversation portraits through native asset APIs.</summary>
[InitializeOnLoad]
public static class MiniwowConversationSetup
{
    /// <summary>Explicit integration request consumed only while the editor is idle.</summary>
    private const string requestPath = "Library/GameCLI/NextCapabilityBatch/conversation-setup.request";

    /// <summary>Registers the edit-time authoring worker.</summary>
    static MiniwowConversationSetup()
    {
        EditorApplication.update += OnUpdate;
    }

    /// <summary>Processes one explicit preview or import request without starting Play.</summary>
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
            bool dryRun = (bool)input["dryRun"];
            var rows = new JArray();
            foreach (var row in input["assets"])
            {
                string source = (string)row["source"];
                string target = (string)row["destination"];
                if (!File.Exists(source) || !target.StartsWith("Assets/Data/Widgets/Recruit/Portraits/"))
                    throw new InvalidOperationException("Conversation portrait input is invalid.");

                if (File.Exists(target) && !File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(target)))
                    throw new InvalidOperationException("An existing conversation portrait has different bytes.");

                if (!dryRun)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    if (!File.Exists(target))
                        File.Copy(source, target);
                    AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(target);
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    importer.alphaIsTransparency = true;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }

                rows.Add(new JObject {
                    ["path"] = target,
                    ["guid"] = AssetDatabase.AssetPathToGUID(target)
                });
            }

            AssetDatabase.SaveAssets();
            File.WriteAllText(resultPath, new JObject {
                ["ok"] = true,
                ["dryRun"] = dryRun,
                ["assets"] = rows
            }.ToString());
        }
        catch (Exception exception)
        {
            File.WriteAllText(resultPath, new JObject { ["ok"] = false, ["error"] = exception.ToString() }.ToString());
            Debug.LogException(exception);
        }
    }
}
