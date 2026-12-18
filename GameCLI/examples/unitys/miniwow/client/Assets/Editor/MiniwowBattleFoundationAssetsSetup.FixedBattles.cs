using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Extends existing fixed encounter rooms with native model and effect bindings.</summary>
public static partial class MiniwowBattleFoundationAssetsSetup
{
    /// <summary>Verifies decoded sources before appending identities to each shared room.</summary>
    /// <param name="dryRun">Inspect dependencies without importing or saving assets.</param>
    /// <returns>Room GUIDs, model identities and particle names selected for installation.</returns>
    private static JObject InstallFixedBattles(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        const string folder = "Library/GameCLI/FixedBattles/";
        const string prefix = "Assets/Data/Scenes/Battle/";
        var bindings = JObject.Parse(File.ReadAllText(folder + "bindings.json"));
        var particles = JArray.Parse(File.ReadAllText(folder + "effects-source.json"));
        var audit = JObject.Parse(File.ReadAllText(folder + "shader-audit.json"));
        var rooms = (JObject)bindings["rooms"];
        if (rooms.Count != 2 || rooms["map_30"]?.Count() != 40 || rooms["map_31"]?.Count() != 24
            || bindings["plays"].Count() != 11 || particles.Count != 3 || audit["unresolved"].Any())
            throw new InvalidDataException("Unexpected fixed encounter source selection.");

        foreach (var room in rooms.Properties())
        {
            var prefab = Required<GameObject>(prefix + room.Name + ".prefab");
            if (!prefab.GetComponent<BattleLaneView>() || !prefab.GetComponent<BattleLaneEffects>())
                throw new InvalidDataException("Missing fixed encounter lane components in " + room.Name);
        }

        var missing = new JArray();
        foreach (var asset in bindings["imports"])
        {
            string path = (string)asset["destination"];
            VerifyHash((string)asset["source"], (string)asset["sha256"]);
            if (File.Exists(path))
                VerifyHash(path, (string)asset["sha256"]);
            else
                missing.Add(asset);
        }

        if (!dryRun)
        {
            ImportInputs(new JObject { ["imports"] = missing }, false);
            CreateEffects(particles);
            foreach (var row in audit["materials"])
            {
                var material = Required<Material>(effects + (string)row["name"] + ".mat");
                if (!material.shader || ShaderUtil.ShaderHasError(material.shader))
                    throw new InvalidDataException("Invalid fixed battle particle shader " + material.name);
            }
        }

        var results = new JObject();
        foreach (var room in rooms.Properties())
        {
            string path = prefix + room.Name + ".prefab";
            var plays = bindings["plays"].Where(play => play["rooms"].Values<string>().Contains(room.Name));
            var catalog = new JObject
            {
                ["models"] = room.Value,
                ["plays"] = new JArray(plays)
            };

            if (!dryRun)
            {
                BindRandomArea(path, catalog);
                BindMysticMonsters(path, room.Value.ToArray(), System.Array.Empty<JToken>());
                catalog["plays"] = new JArray(plays.Where(play => !string.IsNullOrEmpty((string)play["cast"])));
                BindMineTimeline(path, catalog);
            }

            results[room.Name] = new JObject
            {
                ["guid"] = AssetDatabase.AssetPathToGUID(path),
                ["identities"] = new JArray(room.Value.Values<int>("id")),
                ["plays"] = new JArray(plays.Values<int>("id"))
            };
        }

        if (!dryRun)
            AssetDatabase.SaveAssets();

        return new JObject
        {
            ["dryRun"] = dryRun,
            ["rooms"] = results,
            ["particles"] = new JArray(particles.Values<string>("name"))
        };
    }
}
