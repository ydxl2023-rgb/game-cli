using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Independently invokes the shipped resolver on an immutable historical lineup.</summary>
internal static class FixedReportReview
{
    /// <summary>Hashes an isolated input or assembly.</summary>
    /// <param name="path">Physical input path.</param>
    /// <returns>Lowercase SHA256 digest.</returns>
    private static string Digest(string path)
    {
        using (var hash = SHA256.Create())
            return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
    }

    /// <summary>Reads the table provider and calls the game assembly without a settlement receiver.</summary>
    /// <param name="args">Isolated checkpoint and its expected SHA256, then the original area table.</param>
    /// <returns>Nonzero on an individual exception or a changed checkpoint.</returns>
    public static int Main(string[] args)
    {
        var assembly = typeof(Excel).Assembly;
        foreach (var field in typeof(Excel).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (!field.IsInitOnly)
                continue;

            string name = char.ToUpperInvariant(field.Name[0]) + field.Name.Substring(1);
            string data = File.ReadAllText("Assets/Data/Jsons/Excels/" + name + ".bytes");
            var table = (IConfigData)JsonConvert.DeserializeObject(data, assembly.GetType("Config." + name));
            if (field.Name != table.GetName())
                throw new InvalidDataException(name);

            field.SetValue(null, table.GetData());
        }
        if (Digest(args[0]) != args[1])
            throw new InvalidDataException("Checkpoint fingerprint");

        string raw = (string)JObject.Parse(File.ReadAllText(args[0]))["home.homeentity.village"];
        var attributes = typeof(BlacksmithEntity).GetMethod("CaptureAttributes", BindingFlags.NonPublic
            | BindingFlags.Static, null, new[] { typeof(HomeVillageSave), typeof(int) }, null);
        string dll = Digest(assembly.Location);
        int count = 0;
        int errors = 0;
        foreach (var area in JArray.Parse(File.ReadAllText(args[2])))
        {
            int region = (int)area["ID"];
            if (region < 11 || region > 20)
                continue;

            foreach (int id in area["Boss"].Values<int>())
            {
                if (args.Length > 3 && !args.Skip(4).Contains(id.ToString()))
                    continue;

                count++;
                try
                {
                    var state = JsonConvert.DeserializeObject<HomeVillageSave>(raw);
                    var initial = JsonConvert.SerializeObject(state);
                    var roster = new HeroCollectionEntity(state);
                    var slots = state.deployment.slots;
                    var team = Excel.fightLaneConfig.Values.Where(row => row.StageID == id)
                        .OrderBy(row => row.Lane).Select(row => slots.Where(x => x.lane == row.Lane)
                        .OrderBy(x => x.slot).Select(x => roster.Find(x.ownedHeroId)).ToArray()).ToArray();
                    var props = team.SelectMany(lane => lane).Select(hero => (BlacksmithAttributes)
                        attributes.Invoke(null, new object[] { state, hero.configurationId })).ToArray();
                    var report = FightResolver.Resolve(id, team, props);
                    if (JsonConvert.SerializeObject(state) != initial)
                        throw new InvalidOperationException("Detached state changed");

                    if (args.Length > 3)
                    {
                        File.WriteAllText(Path.Combine(args[3], id + ".json"), JsonConvert.SerializeObject(report));
                        var small = roster.GetHeroIds().Select(roster.Find).Where(hero => hero.healthPercent > 0)
                            .OrderBy(hero => hero.maxHealth).Take(3).Select(hero => new[] { hero }).ToArray();
                        var gear = small.SelectMany(lane => lane).Select(hero => (BlacksmithAttributes)
                            attributes.Invoke(null, new object[] { state, hero.configurationId })).ToArray();
                        var boundary = FightResolver.Resolve(id, small, gear);
                        if (boundary.grantedRewards?.Any() == true || JsonConvert.SerializeObject(state) != initial)
                            throw new InvalidOperationException("Boundary side effect");

                        File.WriteAllText(Path.Combine(args[3], id + "-boundary.json"),
                            JsonConvert.SerializeObject(new { id, heroes = small.Select(lane => lane[0].configurationId), boundary.won, boundary.wins,
                                lanes = boundary.formation.Select(lane => lane.encounters.Count) }));
                    }

                    var result = new {
                        region, id, input = args[1], dll, error = "", report.ruleVersion, report.orderVersion,
                        report.formatVersion, report.stageId, report.roomPath, report.lanes, report.wins, report.won,
                        report.firstClearRewards, report.regularRewards, report.grantedRewards,
                        roads = report.formation.Select(lane => new {
                            lane.number, lane.id, lane.won,
                            heroes = lane.members.Select(member => new { member.modelId, member.slot, member.health }),
                            waves = lane.encounters.Select(wave => new {
                                wave.waveId, enemies = wave.enemies.Select(enemy => enemy.modelId),
                                rounds = wave.rounds.Count, actions = wave.rounds.Sum(round => round.actions.Count),
                                enemyPlays = wave.rounds.SelectMany(round => round.actions)
                                    .Where(action => wave.enemies.Any(enemy => enemy.instanceId == action.casterId))
                                    .Select(action => action.playId).Distinct()
                            })
                        })
                    };
                    Console.WriteLine(JsonConvert.SerializeObject(result));
                }
                catch (Exception exception)
                {
                    errors++;
                    var cause = exception.GetBaseException();
                    Console.WriteLine(JsonConvert.SerializeObject(new { region, id, input = args[1], dll,
                        error = cause.GetType().Name + " " + cause.Message }));
                }
            }
        }

        return count == (args.Length > 3 ? args.Length - 4 : 500) && errors == 0 && Digest(args[0]) == args[1] ? 0 : 1;
    }
}



