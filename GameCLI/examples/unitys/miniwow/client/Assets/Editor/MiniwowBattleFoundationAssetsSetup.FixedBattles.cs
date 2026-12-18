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
    /// <param name="expansion">Include the additional source maps and their area bindings.</param>
    /// <param name="late">Append the remaining fixed encounters to existing rooms.</param>
    /// <returns>Room GUIDs, model identities and particle names selected for installation.</returns>
    private static JObject InstallFixedBattles(bool dryRun, bool expansion = false, bool late = false)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        string folder = late ? "Library/GameCLI/DFIX500Assets/"
            : expansion ? "Library/GameCLI/DFIX174Assets/" : "Library/GameCLI/FixedBattles/";
        const string prefix = "Assets/Data/Scenes/Battle/";
        var bindings = JObject.Parse(File.ReadAllText(folder + "bindings.json"));
        var particles = JArray.Parse(File.ReadAllText(folder + "effects-source.json"));
        var audit = JObject.Parse(File.ReadAllText(folder + "shader-audit.json"));
        var rooms = (JObject)bindings["rooms"];
        var scenery = expansion ? JObject.Parse(File.ReadAllText(folder + "room-source.json")) : null;
        var destinations = expansion ? scenery["rooms"].Values<string>("destination").ToArray()
            : System.Array.Empty<string>();
        if (expansion)
        {
            var ids = rooms.Properties().SelectMany(room => room.Value.Values<int>("id")).ToArray();
            if (rooms.Count != 10 || ids.Length != 1392 || ids.Distinct().Count() != ids.Length
                || destinations.Distinct().Count() != 3 || destinations.Length != 3
                || destinations.Any(path => !rooms.Properties().Any(room => prefix + room.Name + ".prefab" == path))
                || bindings["plays"].Count() != 49 || particles.Count != 18 || audit["unresolved"].Any())
                throw new InvalidDataException("Unexpected fixed expansion source selection.");
        }
        else if (late)
        {
            var ids = rooms.Properties().SelectMany(room => room.Value.Values<int>("id")).ToArray();
            if (rooms.Count != 13 || ids.Length != 4000 || ids.Distinct().Count() != ids.Length
                || bindings["plays"].Count() != 95 || particles.Count != 48 || audit["unresolved"].Any())
                throw new InvalidDataException("Unexpected late fixed encounter inputs.");
        }
        else if (rooms.Count != 2 || rooms["map_30"]?.Count() != 40 || rooms["map_31"]?.Count() != 24
            || bindings["plays"].Count() != 11 || particles.Count != 3 || audit["unresolved"].Any())
            throw new InvalidDataException("Unexpected fixed encounter source selection.");

        foreach (var room in rooms.Properties())
        {
            if (destinations.Contains(prefix + room.Name + ".prefab"))
                continue;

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
            if (expansion)
                CreateScenery(scenery, bindings);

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
        {
            if (expansion)
                BindPage(scenery);

            AssetDatabase.SaveAssets();
        }

        return new JObject
        {
            ["dryRun"] = dryRun,
            ["rooms"] = results,
            ["particles"] = new JArray(particles.Values<string>("name"))
        };
    }
}
