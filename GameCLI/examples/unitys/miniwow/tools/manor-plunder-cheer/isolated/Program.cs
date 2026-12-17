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
var cfg = Excel.manorPlunderConfig[1];
var plunder = Excel.taskConfig[62908];
var cheer = Excel.taskConfig[64224];
var baseline = v.Json;
var startingVillage = baseline;
long start = now;
ManorView Read() => v.ReadManor(now);
ReqManor Action(ManorCommand command, ManorPoint p, params long[] workers)
{
    var req = Request(command, p.index, 0, workers);
    req.uid = p.owner;
    req.resourceId = p.id;
    return req;
}
ReqManor Help(ManorInvitation i, ManorCommand command, params long[] workers)
{
    var p = Read().rivals.Single(r => r.uid == i.playerId).points.Single(p => p.id == i.resId);
    var req = Action(command, p, workers);
    req.helpTarget = i.helpTarget;
    req.shareTime = i.shareTime;
    return req;
}
ManorPoint Find(ManorPoint p) => Read().rivals.SelectMany(r => r.points).Concat(Read().points).Single(q => q.id == p.id);
void Start()
{
    now = start;
    v.Restore(baseline);
    if (!v.AdvanceManor(now, true))
        throw new Exception("manor entry");
}
void Supply(int card)
{
    var purchase = Request(BuyCard, 0, card);
    int cost = card == cfg.PowerCard ? cfg.PowerPrice : card == cfg.KickCard ? cfg.KickPrice : cfg.InsertPrice;
    long prior = v.state.items.GetValueOrDefault(card);
    v.state.items[cfg.DiamondId] = cost;
    Check("one confirmed card debited; no implicit use", Send(purchase) && Unchanged(purchase)
        && v.state.items[cfg.DiamondId] == 0 && v.state.items[card] == prior + 1);
}
Start();
var firstVisit = Read();
Check("independent owner, resource and worker identities", firstVisit.neighbors.Count == cfg.StrangerMins.Count
    && firstVisit.rivals.All(r => r.points.All(p => p.owner == r.uid) && r.points.Count == setup.ResMax)
    && firstVisit.rivals.SelectMany(r => r.workers.Select(w => w.id).Concat(r.points.Select(p => p.id))).Distinct().Count()
        == firstVisit.rivals.Count * (setup.InitWorkerNum + setup.ResMax));
Check("initial raid and two unresolved invitations", firstVisit.enemies.Count == 1 && firstVisit.invitations.Count == 2
    && firstVisit.invitations.Select(i => i.helpTarget).Distinct().Count() == 2 && firstVisit.results.Count == 0);
var pin = Request(Star);
pin.uid = firstVisit.enemies.Single().uid;
Check("pin by identity and stale duplicate", Send(pin) && Unchanged(pin) && Read().enemies.Single().star);
Check("refresh cooldown and unknown pin", Unchanged(Request(Search, 0, 1)) && Unchanged(Request(Star)));
var raid = Read().points.Single(p => p.attacker > 0);
Check("countermeasure needs inventory", Unchanged(Action(Kick, raid)) && Unchanged(Request(BuyCard, 0, -1)));
Supply(cfg.KickCard);
var kick = Action(Kick, raid);
Check("kick clears attackers and applies protection", Send(kick) && Unchanged(kick)
    && Find(raid).attacker == 0 && Find(raid).protectUntil == now + cfg.KickCardProtect * 1000L
    && v.state.items[cfg.KickCard] == 0);
Start();
raid = Read().points.Single(p => p.attacker > 0);
Check("defense opposes a real raider", Send(Action(Dispatch, raid, ids[0], ids[1]))
    && Find(raid).speed > 0 && Find(raid).attackPower > 0 && Find(raid).defendPower > Find(raid).attackPower);
Check("aid request allocates an independent worker", Send(Action(Invite, raid)) && Find(raid).defendHelpers == 1);
Check("manor refresh cannot remove a contest", Send(Request(Refresh)) && Find(raid).workers.Count == 2);
long collected = v.state.manor.gathered;
now = Find(raid).endTime;
Check("defense settles as collection only", v.AdvanceManor(now) && v.state.manor.gathered == collected + 1
    && Read().results.Any(r => r.resourceId == raid.id && r.winner == 1)
    && v.ManorProgressFor(plunder) == 0 && v.ManorProgressFor(cheer) == 0);
Start();
raid = Read().points.Single(p => p.attacker > 0);
var wallet = JsonConvert.SerializeObject(v.state.items);
now = raid.endTime;
Check("unopposed attack cannot debit player inventory", v.AdvanceManor(now)
    && wallet == JsonConvert.SerializeObject(v.state.items)
    && Read().results.Single(r => r.resourceId == raid.id).winner == raid.attacker);
now += cfg.EnemyExpired + 1L;
v.AdvanceManor(now);
Check("offline settlement never initiates attacks and expires enemies", Read().enemies.Count == 0
    && Read().points.All(p => p.attacker == 0) && Read().fatigue == 0);
Check("refresh after cooldown", Send(Request(Search, 0, 1)) && Read().neighbors.Count == 3
    && Read().searchAt == now + cfg.SearchTimes);

ManorPoint Loot()
{
    var victim = Read().neighbors.First(r => r.points.All(p => p.attacker == 0));
    var p = victim.points.First();
    var offer = Action(Preview, p, ids[0], ids[1]);
    before = v.Json;
    Check("preview validates both rosters without reservation", v.ApplyManor(offer, now, out var preview)
        && preview > now && v.Json == before);
    var wrongOwner = Action(Dispatch, p, ids[0]);
    wrongOwner.uid = 1;
    var wrongInstance = Action(Dispatch, p, ids[0]);
    wrongInstance.resourceId++;
    Check("reject wrong territory and stale resource", Unchanged(wrongOwner) && Unchanged(wrongInstance));
    offer.command = Dispatch;
    v.failWrite = true;
    try { Send(offer); throw new Exception("write should fail"); }
    catch (IOException) { Check("write failure preserves owner, queue and ledger", before == v.Json); }
    v.failWrite = false;
    var balance = JsonConvert.SerializeObject(v.state.items);
    Check("plunder dispatch is not delivery", Send(offer) && Unchanged(offer)
        && JsonConvert.SerializeObject(v.state.items) == balance && Find(p).endTime == preview && Find(p).speed < 0);
    Check("cross-territory worker lock and one raid per owner", Unchanged(Request(Train, 0, 0, ids[0]))
        && Unchanged(Request(Dispatch, 0, 0, ids[0]))
        && Unchanged(Action(Dispatch, victim.points[1], ids[2])));
    return Find(p);
}
Start();
var target = Loot();
now = target.endTime;
Check("pre-activation raid has no retroactive observation", v.AdvanceManor(now) && v.ManorProgressFor(plunder) == 0);
tasks.issued.Add(new TaskEntity { configuration = plunder, status = TaskStatus.Active });
tasks.issued.Add(new TaskEntity { configuration = cheer, status = TaskStatus.Active });
Check("activating later does not replay prior receipts", v.ManorProgressFor(plunder) == 0);
Start();
target = Loot();
Supply(cfg.PowerCard);
var boost = Action(Preview, target, ids[0], ids[1]);
boost.cardNum = cfg.BattleCardLimit + 1;
Check("power card cap", Unchanged(boost));
boost.cardNum = 1;
before = v.Json;
Check("adjusting an active queue quotes but never spends a card", v.ApplyManor(boost, now, out long boostedTime)
    && boost.preview.cards == 1 && boost.preview.attackPower > target.attackPower && boostedTime > now
    && before == v.Json && Find(target).cards == 0);
Check("repeat preview and cancel retain the whole ledger", Send(boost) && before == v.Json);
boost.command = Dispatch;
Check("only confirmed team adjustment charges once", Send(boost) && Unchanged(boost)
    && Find(target).cards == 1 && v.state.items[cfg.PowerCard] == 0
    && Find(target).attackPower > target.attackPower && Find(target).endTime == boostedTime);
Reload();
boost.revision = Read().revision;
Check("fresh unpaid retry cannot stack after restart", Unchanged(boost) && Find(target).cards == 1);
boost.cardNum = 0;
before = v.Json;
Check("unchanged boosted team cannot restart the clock", Send(boost) && v.Json == before);
now += 1000;
Check("recall freezes position and releases both workers", Send(Action(Recall, target))
    && Find(target).position > target.position && Find(target).workers.Count == 0 && Find(target).attacker == 0
    && Find(target).guards.Count == 1 && Find(target).cards == 0);
Check("reassign without rerolling reserved resource", Send(Action(Dispatch, target, ids[0], ids[1]))
    && Find(target).initial == target.initial && Find(target).itemId == target.itemId);
Reload();
now = Find(target).endTime;
var oldRequest = Action(Recall, target);
long oldBalance = v.state.items.GetValueOrDefault(target.itemId);
Check("deadline wins over recall and duplicate request", Unchanged(oldRequest) && v.AdvanceManor(now) && Unchanged(oldRequest));
var outcome = Read().results.Single(r => r.resourceId == target.id);
Check("one settlement, conservation and independent observations", outcome.winner == 1
    && outcome.initial + outcome.bonus == outcome.amount + outcome.loss
    && v.state.items[target.itemId] == oldBalance + outcome.amount && v.ManorProgressFor(plunder) == 1
    && v.ManorProgressFor(cheer) == 0 && v.state.manor.gathered == collected);
Reload();
Check("restart and rollback cannot repeat payment", !v.AdvanceManor(now) && !v.AdvanceManor(now - 1)
    && v.ManorProgressFor(plunder) == 1 && Read().queues.Count == 0);
Start();
var invite = Read().invitations.First();
var aid = Help(invite, Dispatch, ids[0]);
Check("cancelled invitation and preview are inert", v.ApplyManor(Help(invite, Preview, ids[0]), now, out _)
    && Read().queues.Count == 0 && v.ManorProgressFor(cheer) == 0);
aid.helpTarget = 1;
Check("reject self and excess help workers", Unchanged(aid) && Unchanged(Help(invite, Dispatch, ids[0], ids[1])));
aid.helpTarget = invite.helpTarget;
aid.shareTime -= 1;
Check("reject altered invitation", Unchanged(aid));
aid.shareTime = invite.shareTime;
Check("aid commits exactly one idle worker", Send(aid) && Unchanged(aid) && Read().invitations.Count == 0
    && v.ManorProgressFor(cheer) == 0 && Read().queues.Single().helpTarget == invite.helpTarget);
aid.revision = Read().revision;
Check("duplicate new revision rejected", Unchanged(aid));
var helpQueue = Read().queues.Single();
Check("recall aid before settlement", Send(Action(Recall, helpQueue)) && Read().queues.Count == 0);
now += cfg.HelpLimitTime * 1000L + 1;
v.AdvanceManor(now);
aid.revision = Read().revision;
Check("expired or settled invitation cannot rejoin", Unchanged(aid) && v.ManorProgressFor(cheer) == 0);
Start();
var active = Read().rivals.SelectMany(r => r.points).Single(p => p.attacker > 0);
Supply(cfg.InsertCard);
var replace = Action(Dispatch, active, ids[0], ids[1]);
replace.insert = true;
if (active.endTime == 0 || active.endTime - now >= cfg.InsertCardRestLimit * 1000L)
    Check("insertion displaces raider and invalidates invitations", Send(replace) && Find(active).attacker == 1
        && Find(active).raiders.Count == 0 && Read().invitations.Count == 0 && v.state.items[cfg.InsertCard] == 0);
else
    Check("insertion deadline rejects card", Unchanged(replace) && v.state.items[cfg.InsertCard] == 1);

// Test actual generated matchups without changing worker, resource or victory state.
v.Restore(baseline);
for (int n = 2; n < 8; n++)
{
    var source = Excel.manorLevelConfig[n];
    for (int i = 0; i < source.NeedItemIDs.Count; i++)
        v.state.items[source.NeedItemIDs[i]] = source.NeedAmounts[i];

    v.state.items[source.NeedItem2ID] = source.NeedAmount2;
    Check($"level {n} natural prerequisites within the isolated inventory", Send(Request(Upgrade)));
}
baseline = v.Json;
int wins = 0, losses = 0, ties = 0;
for (int sample = 0; sample < 256 && (wins < 3 || losses == 0); sample++)
{
    Start();
    var invitations = Read().invitations;
    var point = Read().rivals.SelectMany(r => r.points).Single(p => p.attacker > 0);
    var selected = invitations.Single(i => (i.helpTarget == point.owner) == (point.defendPower <= point.attackPower));
    if (wins < 3 && sample % 2 == 0)
        selected = invitations.Single(i => i.helpTarget != selected.helpTarget);

    var join = Help(selected, Dispatch, ids[0]);
    if (!Send(join))
        throw new Exception("join rejected");

    var committed = Find(point);
    if (committed.endTime == 0)
    {
        ties++;
        if (committed.speed != 0 || committed.workers.Count != 1 || !Send(Action(Recall, committed)))
            throw new Exception("stalled queue lost worker");
        continue;
    }

    var saved = v.Json;
    v = new HomeVillageEntity { paid = true };
    v.Restore(saved);
    bool won = committed.speed > 0 ? selected.helpTarget == point.owner : selected.helpTarget == point.attacker;
    var walletBefore = JsonConvert.SerializeObject(v.state.items);
    now = committed.endTime;
    if (!v.AdvanceManor(now) || v.AdvanceManor(now))
        throw new Exception("settlement timing");

    var result = Read().results.Single(r => r.resourceId == committed.id);
    if (won != (result.winner == selected.helpTarget) || v.ManorProgressFor(cheer) != (won ? 1 : 0)
        || v.ManorProgressFor(plunder) != 0 || v.state.manor.gathered != collected
        || walletBefore != JsonConvert.SerializeObject(v.state.items)
        || result.amount + result.loss != result.initial + result.bonus || Read().queues.Count != 0)
        throw new Exception("help accounting");

    if (won) wins++;
    else losses++;
}
Check($"actual aid win/loss paths after JSON restart ({wins}/{losses}, stalled {ties})", wins >= 3 && losses > 0);

// The same isolated condition tracks several independent settled contests without reopening any chapter.
Start();
int helped = 0;
for (int step = 0; step < 24 && helped < 3; step++)
{
    var invitation = Read().invitations.FirstOrDefault();
    if (invitation != null)
    {
        var point = Read().rivals.Single(r => r.uid == invitation.playerId).points.Single(p => p.id == invitation.resId);
        var side = Read().invitations.Single(i => i.resId == point.id && (i.helpTarget == point.owner)
            == (point.defendPower >= point.attackPower));
        if (!Send(Help(side, Dispatch, ids[0])))
            throw new Exception("eligible invitation rejected");

        var job = Find(point);
        if (job.endTime == 0)
        {
            if (!Send(Action(Recall, job))) throw new Exception("cannot leave tie");
        }
        else
        {
            now = job.endTime;
            v.AdvanceManor(now);
            if (Read().results.Single(r => r.resourceId == point.id).winner == side.helpTarget) helped++;
            if (v.ManorProgressFor(cheer) != helped) throw new Exception("credit drift");
            v.Restore(v.Json);
        }
    }

    now += cfg.SearchTimes + 1;
    v.AdvanceManor(now, true);
    if (!Send(Request(Search, 0, 1))) throw new Exception("refresh rejected");
}
Check("three distinct aid wins persisted on one isolated observer", helped == 3 &&
    v.ManorProgressFor(cheer) == 3 && v.ManorProgressFor(plunder) == 0);
var historical = Newtonsoft.Json.Linq.JObject.Parse(v.Json);
var oldLand = (Newtonsoft.Json.Linq.JObject)historical["manor"];
oldLand.Remove("grants");
oldLand["rewards"] = Newtonsoft.Json.Linq.JObject.Parse("{'83031':8}");
v.Restore(historical.ToString());
var oldFeedback = Read().grants.Single();
Check("legacy pending total restores once with neutral rate", oldFeedback.itemId == 83031 &&
    oldFeedback.amount == 8 && oldFeedback.ratio == 0 && v.state.manor.grants.Count == 1);
v.ExerciseRateGroups();
Reload();
var groups = Read().grants;
Check("same item distinct rates persist and equal rates coalesce", groups.Count == 3 &&
    groups.Single(g => g.ratio == -1500).amount == 12 && groups.Single(g => g.ratio == 1000).amount == 15 &&
    groups.Single(g => g.ratio == 0).amount == 8 &&
    groups.Sum(g => g.amount) == Read().rewards[83031]);
var inventory = JsonConvert.SerializeObject(v.state.items);
Check("one acknowledgement clears both projections only", Send(Request(Reward)) && Unchanged(Request(Reward))
    && Read().grants.Count == 0 && Read().rewards.Count == 0 && inventory == JsonConvert.SerializeObject(v.state.items));
Reload();
Check("cleared feedback stays clear after reload", Read().grants.Count == 0 && Read().rewards.Count == 0);
Start();
target = Loot();
v.PopulateInvitePool(now, cfg.ResHelpMax + 2);
for (int n = 1; n <= cfg.ResHelpMax; n++)
{
    if (!Send(Action(Invite, target)))
        throw new Exception("eligible helper rejected " + n);
    var confirmed = Find(target);
    if (confirmed.attackHelpers != n || confirmed.helpProtect != (n >= cfg.HelperLimit))
        throw new Exception("protection mismatch " + n);
}
Reload();
Check("5 of 50 protection, independent helpers retained, 51st denied without mutation",
    cfg.HelperLimit == 5 && cfg.ResHelpMax == 50 && Find(target).helpProtect
    && Find(target).helpers.Select(h => h.uid).Distinct().Count() == 50 && Unchanged(Action(Invite, target)));
baseline = startingVillage;
bool matched = false;
for (int sample = 0; sample < 160 && !matched; sample++)
{
    Start();
    var incoming = Read().points.Single(p => p.attacker > 0);
    foreach (var worker in ids)
    {
        var quote = Action(Preview, incoming, worker);
        if (!Send(quote) || quote.preview.attackPower != quote.preview.defendPower)
            continue;
        var tieDispatch = Action(Dispatch, incoming, worker);
        if (!Send(tieDispatch))
            throw new Exception("tie tieDispatch failed");
        var tied = Find(incoming);
        Reload();
        now += 2000;
        v.AdvanceManor(now);
        var tiedAfter = Find(incoming);
        matched = tiedAfter.endTime == 0 && tiedAfter.speed == 0 && tiedAfter.position == tied.position
            && Send(Action(Recall, tiedAfter)) && Find(tiedAfter).speed < 0;
        if (!matched)
            throw new Exception("tie moved or did not resume");
        break;
    }
}
Check("equal power freezes actual point across reload until recall", matched);
Console.WriteLine($"Final total {checks} isolated assertions. No Unity, user data or chapter issuance.");
