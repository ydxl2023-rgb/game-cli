using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Config;
using Newtonsoft.Json;
using static ManorCommand;

long now = new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
var setup = Excel.manorGlobalConfig[1];
var tasks = TaskCollectionEntity.Current;
var v = new HomeVillageEntity();
int checks = 0;

void Check(string label, bool result)
{
    if (!result)
        throw new InvalidOperationException(label);
    Console.WriteLine($"ok {++checks} {label}");
}
ReqManor Request(ManorCommand command, int slot = 0, int mode = 0, params long[] workers)
{
    return new ReqManor {
        revision = v.state.manor.revision, command = command, index = slot, quantity = mode, refresh = (ManorRefresh)mode, workers = workers.ToList()
    };
}
bool Send(ReqManor req) => v.ApplyManor(req, now, out _);
bool Unchanged(ReqManor req)
{
    string before = v.Json;
    return !Send(req) && before == v.Json;
}
void Reload()
{
    string before = v.Json;
    v = new HomeVillageEntity { paid = true };
    v.Restore(before);
    Check("JSON reloaded into a new in-memory owner", v.Json == before);
}
Dictionary<int,int> Bonuses()
{
    var result = new Dictionary<int,int>();
    HomeVillageEntity.AddAuraModifiers(v.state, result);
    return result;
}

Check("no prior claim", !v.AdvanceManor(now, true));
v.paid = true;
Check("economic receipt alone cannot open", !v.AdvanceManor(now, true));
tasks.claimed = true;
Check("login alone does not create territory", !v.AdvanceManor(now));
Check("create once", v.AdvanceManor(now, true) && !v.AdvanceManor(now, true));
var initial = v.ReadManor(now);
Check("template and count", initial.workers.Count == setup.InitWorkerNum &&
    initial.workers.All(w => w.defId == setup.DefaultWorkerTemplate && w.power > 0) &&
    initial.workers.Select(w => w.id).Distinct().Count() == setup.InitWorkerNum);
Check("authored positions", initial.points.Select(p => p.defId).SequenceEqual(setup.InitResourceIDs)
    && initial.points.Select(p => (int)p.position).SequenceEqual(setup.InitPositions));
long[] ids = initial.workers.Select(w => w.id).ToArray();
var assigned = ids.Take(2).ToArray();
int index = 3;
long pointId = initial.points[index].id;
initial.points.Clear();
Check("detached view", v.ReadManor(now).points.Count == setup.ResMax);
Check("no empty, duplicate, missing or excess workers",
    Unchanged(Request(Dispatch, index)) && Unchanged(Request(Dispatch, index, 0, ids[0], ids[0]))
    && Unchanged(Request(Dispatch, index, 0, -1)) && Unchanged(Request(Dispatch, index, 0, ids)));
string before = v.Json;
Check("preview has no side effects", v.ApplyManor(Request(Preview, index, 0, assigned), now, out long end)
    && end > now && before == v.Json);
var dispatch = Request(Dispatch, index, 0, assigned);
Check("same quote and submitted deadline", v.ApplyManor(dispatch, now, out long deadline) && deadline == end);
Check("stale revision and occupied worker", Unchanged(dispatch) && Unchanged(Request(Dispatch, 1, 0, ids[0])));
Check("active worker cannot train", Unchanged(Request(Train, 0, 0, ids[0])));
Check("no reward on dispatch", v.state.manor.gathered == 0 && v.state.items.Count == 0);
Reload();
before = v.Json;
Check("clock rollback", !v.AdvanceManor(now - 10_000, true) && before == v.Json
    && !v.ApplyManor(Request(Recall, index), now - 1, out _) && before == v.Json);
now += 1000;
Check("one worker recalled", Send(Request(Recall, index, 0, ids[0])) &&
    v.ReadManor(now).points[index].workers.SequenceEqual(new[]{ids[1]}));
Check("nonparticipant recall rejected", Unchanged(Request(Recall, index, 0, ids[2])));
Check("whole queue recalled", Send(Request(Recall, index)) && v.ReadManor(now).points[index].endTime == 0);
var stopped = v.ReadManor(now).points[index];
Check("progress frozen after recall", stopped.position < setup.InitPositions[index] &&
    v.ReadManor(end + 1).points[index].position == stopped.position && v.state.items.Count == 0);
Check("reassign same slot", Send(Request(Dispatch, index, 0, assigned)));
end = v.ReadManor(now).points[index].endTime;
var previousTarget = Request(Dispatch, 0, 0, ids[2]);
Check("free refresh preserves moving queue", Send(Request(Refresh)) &&
    v.ReadManor(now).points[index].id == pointId && v.ReadManor(now).points[index].endTime == end);
Check("old target and unavailable refresh", Unchanged(previousTarget) && Unchanged(Request(Refresh))
    && Unchanged(Request(Refresh, 0, 1)) && Unchanged(Request(Refresh, 0, 2)));
var first = Excel.taskConfig[62702];
var repeat = Excel.taskConfig[62809];
var bless = Excel.taskConfig[63302];
var wrong = JsonConvert.DeserializeObject<Config.Task>(JsonConvert.SerializeObject(new {
    ID = -1, repeat.TaskConditionType, repeat.TaskConditionShape, Param1 = 2, Param2 = 0 }));
tasks.issued.Add(new TaskEntity { configuration = repeat, status = TaskStatus.Active, progress = 2 });
tasks.issued.Add(new TaskEntity { configuration = wrong, status = TaskStatus.Active });
tasks.issued.Add(new TaskEntity { configuration = Excel.taskConfig[62907], status = TaskStatus.Claimed });
Check("not yet delivered", !v.AdvanceManor(end - 1) && v.ManorProgressFor(first) == 0);
now = end;
Check("recall at deadline rejected", Unchanged(Request(Recall, index)));
before = v.Json;
v.failWrite = true;
try
{
    v.AdvanceManor(now);
    throw new InvalidOperationException("expected storage fault");
}
catch (IOException)
{
    Check("discard candidate on simulated write failure", v.Json == before);
}
v.failWrite = false;
Check("retry delivers once", v.AdvanceManor(now) && v.state.manor.gathered == 1 &&
    v.state.manor.receipts.Values.Count(s => s.StartsWith($"Delivery/{pointId}/")) == 1);
var drop = Excel.manorResourceConfig[setup.InitResourceIDs[index]];
long actual = v.state.items[drop.DropItemIDs.Single()];
Check("income within original bounds", actual >= drop.DropMins.Single() && actual <= drop.DropMaxs.Single());
Check("first flag, active baseline, mismatched and claimed filters", v.ManorProgressFor(first) == 1
    && v.ManorProgressFor(repeat) == 3 && v.ManorProgressFor(wrong) == 0
    && v.ManorProgressFor(Excel.taskConfig[62907]) == 0);
Reload();
Check("late replay cannot duplicate", !v.AdvanceManor(now) && v.state.items[drop.DropItemIDs.Single()] == actual);
Check("ack clears feedback only", Send(Request(Reward)) && Unchanged(Request(Reward))
    && v.state.items[drop.DropItemIDs.Single()] == actual && v.state.manor.rewards.Count == 0);
Check("dispatch after worker release", Send(Request(Dispatch, 0, 0, ids[0])) && Send(Request(Dispatch, 1, 0, ids[1])));
Reload();
now += 10L * 86400000;
Check("ten-day gap and batch settlement", v.AdvanceManor(now) && v.state.manor.gathered == 3
    && v.state.manor.fatigue == 0 && v.state.manor.points.Count == setup.ResMax
    && v.state.manor.points.All(p => p.workers.Count == 0) && v.ManorProgressFor(repeat) == 5);
Check("rollover no additional delivery", !v.AdvanceManor(now, true) && v.state.manor.gathered == 3);

// Synthetic inventory only, outside Unity. Costs come from the installed product tables.
var aura = Excel.manorAuraConfig[1];
v.state.items.Clear();
v.state.items[aura.NeedItemIDs[0]] = 400;
Check("missing second material leaves currency intact", Unchanged(Request(Bless)));
v.state.items[aura.NeedItemIDs[1]] = 4;
var frozen = Bonuses();
var buy = Request(Bless);
Check("level one, stale retry", Send(buy) && Unchanged(buy) && v.state.items[70001] == 200
    && v.state.items[83038] == 2 && v.ManorProgressFor(bless) == 1);
var one = Bonuses();
Check("first common modifiers", one[4101] == 4 && one[4100] == 1 && one[4107] == 1);
Check("level two consumes both", Send(Request(Bless)) && v.state.items[70001] == 0 && v.state.items[83038] == 0);
Reload();
var two = Bonuses();
Check("totals independent across snapshots", two[4101] == 10 && two[4100] == 3 && two[4107] == 2
    && frozen.Count == 0 && one[4101] == 4 && v.ManorProgressFor(bless) == 2);
Check("view agrees without stacking", v.ReadManor(now).attrs[4101] == 10 && Bonuses()[4101] == 10);
Check("empty wallet rejects", Unchanged(Request(Bless)) && Unchanged(Request(Upgrade)));
var firstLevel = Excel.manorLevelConfig[1];
v.state.items[firstLevel.NeedItemIDs[0]] = firstLevel.NeedAmounts[0];
Check("missing secondary manor cost", Unchanged(Request(Upgrade)));
v.state.items[firstLevel.NeedItem2ID] = firstLevel.NeedAmount2;
v.state.items[firstLevel.SuperCard] = 1;
Check("old timber card blocks change without charging", Unchanged(Request(Upgrade)));
Check("consume old card", Send(Request(Refresh, 0, 3)) && v.state.items[firstLevel.SuperCard] == 0);
Check("territory level two", Send(Request(Upgrade)) && v.state.manor.level == 2 &&
    v.state.items[firstLevel.NeedItem2ID] == 0 && v.state.items[firstLevel.NeedItemIDs[0]] == 0);
v.state.items[setup.RefreshItem] = 1;
Check("paid refresh", Send(Request(Refresh, 0, 2)) && v.state.items[setup.RefreshItem] == 0
    && Unchanged(Request(Refresh, 0, 2)));
var level = Excel.manorLevelConfig[2];
v.state.items[level.SuperCard] = 1;
Check("special wood refresh", Send(Request(Refresh, 0, 3)) && v.state.items[level.SuperCard] == 0
    && v.state.manor.points.Any(p => level.SuperResourceIDs.Contains(p.defId)));
v.state.items[setup.WokerExpItem] = Excel.manorWorkerQualityConfig[Excel.manorWorkerConfig[setup.DefaultWorkerTemplate].Quality].BaseExp;
Check("train idle worker", Send(Request(Train, 0, 0, ids[0])) && v.state.manor.workers[0].level == 2
    && v.state.items[setup.WokerExpItem] == 0);
v.state.items[setup.BuyItemIDs[0]] = setup.BuyCosts[0];
Check("population purchase", Send(Request(BuyPopulation)) && v.state.manor.population == initial.population + setup.BuyAdds[0]);
Reload();
Check("permanent counts", v.state.manor.gathered == 3 && v.state.manor.auraLevel == 2 && v.state.manor.level == 2);
// Isolated progression with real commands. Only fixture inventory is supplied.
for (int levelId = 2; levelId <= 8; levelId++)
{
    var current = Excel.manorLevelConfig[levelId];
    foreach (int item in current.NeedItemIDs)
        v.state.items[item] = current.NeedAmounts[current.NeedItemIDs.IndexOf(item)];
    v.state.items[current.NeedItem2ID] = current.NeedAmount2;
    if (levelId == 6)
    {
        foreach (int i in Enumerable.Range(0, setup.StoneThresholds.Count))
            Check($"wood band {i}", HomeVillageEntity.ManorWoodRate(new ManorSave {
                level = levelId, woodOutput = setup.StoneThresholds[i] }) == setup.StoneRates[i]);
        v.state.items[current.SuperCard] = 1;
        Check("level six timber card", Send(Request(Refresh, 0, 3)));
        var tree = v.state.manor.points.First(p => current.SuperResourceIDs.Contains(p.defId));
        Check("timber dispatched", Send(Request(Dispatch, tree.index, 0, ids[0])));
        now = v.state.manor.points.Single(p => p.id == tree.id).endTime;
        long wood = setup.WoodItems.Sum(id => v.state.items.GetValueOrDefault(id));
        Check("timber credit drives band", v.AdvanceManor(now) && v.state.manor.woodOutput > 0 &&
            v.state.manor.woodOutput == setup.WoodItems.Sum(id => v.state.items.GetValueOrDefault(id)) - wood);
        Reload();
    }
    if (levelId == 7)
        Check("wood reset", v.state.manor.woodOutput == 0);
    if (current.BossLevelLimit == 0)
        Check($"upgrade {levelId}", Send(Request(Upgrade)) && v.state.manor.level == levelId + 1);
    else
        Check("campaign gate retains all costs", Unchanged(Request(Upgrade)));
}
var idle = v.ReadManor(now).points.First();
Check("dispatch for adjustments", Send(Request(Dispatch, idle.index, 0, ids[0])));
before = v.Json;
Check("unchanged team does not restart", Send(Request(Dispatch, idle.index, 0, ids[0])) && before == v.Json);
now += 250;
Check("clear existing team without payment", Send(Request(Dispatch, idle.index)) &&
    v.ReadManor(now).points.Single(p => p.id == idle.id).endTime == 0 && v.state.manor.gathered == 4);
for (int target = 3; target <= 31; target++)
{
    var next = Excel.manorAuraConfig[target];
    for (int n = 0; n < next.NeedItemIDs.Count; n++)
        v.state.items[next.NeedItemIDs[n]] = next.NeedAmounts[n];
    if (!Send(Request(Bless)) || v.state.manor.auraLevel != target)
        throw new InvalidOperationException($"failed blessing {target}");
    if (target == 30 || target == 31)
        Check($"blessing count {target}", v.ManorProgressFor(bless) == target);
}
Reload();
Check("stage crossing preserved", v.ManorProgressFor(bless) == 31 && v.state.manor.level == 8);
Check("only point operations reference a resource instance", v.state.manor.receipts.Values.All(r =>
    r.StartsWith("Delivery/") || (r.Split('/')[2].Length > 0) == (r.StartsWith("Dispatch/") || r.StartsWith("Recall/"))));
Console.WriteLine($"Passed {checks} isolated assertions. No user save loaded.");
