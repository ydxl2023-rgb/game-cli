using System;
using System.Linq;
using System.Collections.Generic;
using Config;
using Newtonsoft.Json;

internal static class Test
{
    static BlacksmithAttributes Attribute(int hero, int level, int star)
    {
        var row = Excel.heroLevelConfig[hero * 1000 + level];
        int Stat(int id) => row.Values[row.AttributeIDs.IndexOf(id)];
        return new BlacksmithAttributes {
            heroId = hero, level = level, star = star, skillIds = HeroEntity.ReadSkills(hero,star),
            baseHealth = Stat(4101), baseAttack = Stat(4100), baseArmor = Stat(4107),
            equipmentIds = new long[] { 9007199254740993L + hero }
        };
    }

    static void Check(bool passed,string message)
    {
        if (!passed)
            throw new InvalidOperationException(message);
    }

    static void Main()
    {
        int wins = 0;
        int serial = 0;
        int actions = 0;
        int captures = 0;
        int maxSize = 0;
        int mirrors = 0;
        var guards = new HashSet<int>();
        var allBuffs = new HashSet<string>();
        var allPlays = new HashSet<int>();
        foreach (var pair in Excel.arenaRobotConfig)
        {
            int id = pair.Key;
            var team = id % 2 == 1 ? new[] { 125,129,133,139,143 } : new[] {125};
            int level = id % 2 == 1 ? 60 : 1;
            var data = team.Select(i => Attribute(i,level,1)).ToArray();
            var owners = data.Select(item => new HeroEntity(new HomeVillageSave{a=item},item.heroId)).ToArray();
            var report = FightResolver.ResolveArena("isolated:" + id,owners,data,id);
            Check(report != null && report.mode == FightMode.Arena && report.materialDrops == null
                && report.firstClearRewards.Count == 0 && report.settlement == null, "arena boundary " + id);
            serial++;
            if (report.won)
                wins++;
            var path = report.formation.Single();
            var fight = path.encounters.Single();
            Check(fight.rounds.Count >= 1 && fight.rounds.Count <= Excel.arenaSettingConfig[1].MaxRound,"round");
            var participants = path.GetMembers().Concat(fight.enemies).ToDictionary(p => p.instanceId);
            var health = participants.ToDictionary(p=>p.Key,p=>p.Value.health);
            foreach (var enemy in fight.enemies)
            {
                var guard = Excel.arenaRobotHeroConfig[pair.Value.Heros[enemy.slot - 1]];
                Check(enemy.modelId == guard.Hero && enemy.level == guard.Lv && enemy.power == guard.Power &&
                    enemy.star == guard.Star && HeroEntity.ReadSkills(guard.Hero,guard.Star)
                    .SequenceEqual(enemy.skillIds),"guard " + guard.ID);
                guards.Add(guard.Hero);
                if (team.Contains(guard.Hero) && guard.Star != 1)
                    mirrors++;
            }
            foreach (var action in fight.rounds.SelectMany(r=>r.actions))
            {
                actions++;
                Check(participants.ContainsKey(action.casterId) && action.playback.ID == action.playId,"action");
                allPlays.Add(action.playId);
                foreach (var target in action.effects.SelectMany(e=>e.targets))
                {
                    Check(health[target.instanceId] + target.delta == target.health,"HP continuity " + id);
                    health[target.instanceId] = target.health;
                    if (target.buffs != null)
                        foreach (var buff in target.buffs)
                            if (!string.IsNullOrEmpty(buff.presentation?.particle))
                                allBuffs.Add(buff.presentation.particle);
                }
            }
            Check(report.won == (health.Any(p=>p.Key>0 && p.Value>0) &&
                !health.Any(p=>p.Key<0 && p.Value>0)), "outcome");
            if (id == 1 || id % 101 == 0 || id == 1053)
            {
                captures++;
                var captured = report.CapturePlayback();
                var text = JsonConvert.SerializeObject(report);
                maxSize = Math.Max(maxSize, text.Length);
                Check(text == JsonConvert.SerializeObject(captured),"serialized playback " + id);
                var self = ArenaBattleStatistics.Calculate(captured,true);
                var other = ArenaBattleStatistics.Calculate(captured,false);
                Check(self.Sum(s=>s.damage)==other.Sum(s=>s.taken) &&
                    other.Sum(s=>s.damage)==self.Sum(s=>s.taken),"statistics " + id);
                Check(FightResolver.ResolveArena("x",owners,data,0) == null, "invalid guard");
                Check(FightResolver.ResolveArena("x",new[]{owners[0],owners[0]},new[]{data[0],data[0]},id)
                    == null, "duplicate owner");
            }
        }
        Check(wins > 0 && serial > wins && guards.Count == 29 && mirrors > 0, "coverage");
        Console.WriteLine(JsonConvert.SerializeObject(new {
            serial,wins,losses=serial-wins,actions,captures,maxSize,mirrors,models=guards.Count,allBuffs,allPlays
        }));
    }
}
