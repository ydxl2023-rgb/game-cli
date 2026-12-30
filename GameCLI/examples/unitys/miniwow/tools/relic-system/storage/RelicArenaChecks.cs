using System;
using System.Linq;
using System.IO;
using Newtonsoft.Json;
using Excel = Config.Excel;

/// <summary>Use consecutive arena settlements on a staged checkpoint. No replacement reports or results.</summary>
internal static partial class RelicStorageChecks
{
    private static void ArenaChecks(string phase)
    {
        var village = RestoreVillage();
        var arena = village.ReadArena();
        var team = arena.attack;
        Check(team.Length == 5 && team.Distinct().Count() == 5 && team.All(HeroResources.BattleReady),
            "five original battle-ready owners");
        var rule = Excel.fightRuleConfig[Excel.arenaSettingConfig[1].FightRuleID];
        var read = typeof(BlacksmithEntity).GetMethod("CaptureAttributes", flags, null,
            new[] { typeof(HomeVillageSave), typeof(int) }, null);
        var evidence = Directory.GetParent(Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR")).FullName;
        string FileName(long id) => Path.Combine(evidence, "arena-" + id + ".json");
        void Frozen(ArenaRecord row)
        {
            Check(JsonConvert.SerializeObject(row.report) == File.ReadAllText(FileName(row.id)),
                "unchanged archived action report " + row.id);
        }

        void Verify(ArenaRecord row)
        {
            var report = row.report;
            var lane = report.formation.Single();
            var rounds = lane.encounters.Single().rounds;
            Check(rounds.Count > 0 && report.attemptId == "arena:" + row.id && lane.members.Count == team.Length,
                "real rounds for receipt " + row.id);
            var profile = Load();
            foreach (int id in team)
            {
                var card = (BlacksmithAttributes)read.Invoke(null, new object[] { profile, id });
                var actor = lane.members.Single(x => x.ownedHeroId == id);
                long hp = ((long)(card.baseHealth + card.equipmentHealth) * rule.HealthOutput
                    + rule.HealthInput - 1) / rule.HealthInput;
                long attack = Math.Max(1, (long)(card.baseAttack + card.equipmentAttack) * rule.AttackOutput / rule.AttackInput);
                long armor = Math.Max(0, (long)(card.baseArmor + card.equipmentArmor) * rule.ArmorOutput / rule.ArmorInput);
                Check(actor.maxHealth == hp && actor.attack == attack && actor.armor == armor,
                    $"receipt {row.id} hero {id} hp={hp} attack={attack} armor={armor} rounds={rounds.Count}");
            }
        }

        if (phase == "arena-reopen")
        {
            Check(arena.pending == arena.participation, "last report pending after restart");
            Frozen(arena.records[1]);
            Frozen(arena.records[0]);
            Verify(arena.records[0]);
            long balance = village.Count(70041);
            Check(village.FinishArena(arena.pending) && !village.FinishArena(arena.pending)
                && village.Count(70041) == balance && Load().arena.pending == 0, "finish only once without a second charge");
            return;
        }

        var type = typeof(HomeVillageEntity);
        var credit = type.GetMethod("CreditGmBalance", instance);
        void Ensure(int item, int minimum)
        {
            long balance = village.Count(item);
            if (balance < minimum)
                Check((bool)credit.Invoke(village, new object[] { false, item, balance, (int)(minimum - balance) }),
                    $"assisted item {item} quantity {minimum - balance}");
        }

        if (phase == "arena-before")
            Check(Load().relicDraw == null && arena.pending == 0, "original profile before first acquisition");
        else if (phase == "arena-after")
        {
            Frozen(arena.records[0]);
            Check(village.FinishArena(arena.pending), "acknowledge opening report");
            var draw = type.GetMethod("TryDrawRelic", instance);
            var close = type.GetMethod("AcknowledgeRelicDraw", instance);
            for (long version = 0; version < 50; version++)
            {
                if (village.Count(190004) < 10)
                    Check((bool)credit.Invoke(village, new object[] { false, 190004, village.Count(190004), 10 }),
                        "assisted ten tickets");
                Check((bool)draw.Invoke(village, new object[] { 1, version, 10 })
                    && (bool)close.Invoke(village, new object[] { version + 1 }), "regular first-pool transaction");
                var profile = Load();
                if (profile.relicDraw.owned.Count >= 5 && profile.relicDraw.owned.ContainsKey(30003)
                    && profile.relicDraw.owned.ContainsKey(30004))
                    break;
            }

            var acquired = Load().relicDraw;
            Console.WriteLine("owned=" + string.Join(",", acquired.owned.Keys) + " draws=" + acquired.totalDraws);
            Check(acquired.owned.Count >= 5, "distinct ownership from paid draws");
            arena = village.ReadArena();
            Frozen(arena.records[0]);
        }
        else
        {
            Frozen(arena.records[0]);
            Check(village.FinishArena(arena.pending), "acknowledge prior report " + phase);
            var progress = type.GetMethod("TryProgressRelic", instance);
            var kind = type.Assembly.GetType("RelicOperation");
            void Spend(string operation, int id)
            {
                long version = Load().relicDraw.progressRevision;
                Check((bool)progress.Invoke(village, new object[] { Enum.Parse(kind, operation), id, version, 1 }),
                    $"arena {operation} {id} revision {version}");
            }

            switch (phase)
            {
                case "arena-level":
                    Ensure(190003, 50);
                    for (int i = 0; i < 5; i++)
                        Spend("Level", 30004);
                    break;
                case "arena-star":
                case "arena-set":
                    Ensure(190009, 20);
                    Spend("Star", phase == "arena-star" ? 30004 : 30003);
                    break;
                case "arena-reset":
                    Spend("Reset", 30004);
                    break;
                default:
                    throw new InvalidDataException(phase);
            }

            var args = new object[] { 1, 0 };
            int tier = (int)type.GetMethod("ReadRelicSet", instance).Invoke(village, args);
            int expected = phase == "arena-set" || phase == "arena-reset" ? 1 : 0;
            Check(tier == expected, phase + " verified set tier " + tier);
            arena = village.ReadArena();
        }

        Ensure(70041, 1);
        long tickets = village.Count(70041);
        Check(village.ChallengeArena(arena.revision, arena.opponents.First(), team, out var record),
            "challenge paid and committed");
        Check(!village.ChallengeArena(arena.revision, arena.opponents.First(), team, out var duplicate)
            && village.Count(70041) == tickets - 1, "one ticket, no duplicate battle");
        Verify(record);
        File.WriteAllText(FileName(record.id), JsonConvert.SerializeObject(record.report));
        var persisted = Load().arena;
        Frozen(persisted.records[0]);
        if (phase == "arena-after")
        {
            Frozen(persisted.records[1]);
            var before = persisted.records[1].report.formation.Single().members;
            var after = persisted.records[0].report.formation.Single().members;
            int changed = 0;
            foreach (var actor in after)
            {
                var previous = before.Single(x => x.ownedHeroId == actor.ownedHeroId);
                if (actor.attack > previous.attack || actor.maxHealth > previous.maxHealth || actor.armor > previous.armor)
                    changed++;
            }

            Check(changed > 0, "increased combat attributes for " + changed + " original heroes");
        }
    }
}
