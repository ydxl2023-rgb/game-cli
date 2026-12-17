using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Config;

void Check(bool passed, string detail)
{
    if (!passed)
        throw new InvalidDataException(detail);
}

JObject Read(string relative, string expected)
{
    var bytes = File.ReadAllBytes("client/Library/GameCLI/Continuous/" + relative);
    Check(Convert.ToHexStringLower(SHA256.HashData(bytes)) == expected, relative);
    Console.WriteLine($"CHECK {relative} {expected}");
    return JObject.Parse(System.Text.Encoding.UTF8.GetString(bytes));
}

HomeVillageSave Village(JObject data) =>
    JsonConvert.DeserializeObject<HomeVillageSave>(data.Value<string>("home.homeentity.village"));

HomeVillageSave Reload(HomeVillageSave before)
{
    string serialized = JsonConvert.SerializeObject(before);
    var copy = JsonConvert.DeserializeObject<HomeVillageSave>(serialized);
    Check(serialized == JsonConvert.SerializeObject(copy), "round trip");
    return copy;
}

string Snapshot(HomeVillageSave value) => JsonConvert.SerializeObject(value);

var entity = new RecruitEntity();
var step = Excel.recruitStepConfig.Values.Single(r => (RecruitStepKind)r.Kind == RecruitStepKind.Call);
var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

void Acknowledge(HomeVillageSave next)
{
    var state = next.recruit;
    var receipt = state.pendingCallReceipt;
    Check(state.pendingCall > 0 && state.callReceipts.Contains(receipt), "pending");
    string snapshot = Snapshot(next);
    Check(!entity.PrepareCallPool(next, step, now) && !RecruitEntity.AcknowledgeCall(next, "mismatch")
          && snapshot == Snapshot(next), "cannot reroll or acknowledge another result");
    var inventory = JsonConvert.SerializeObject(next.items);
    var results = JsonConvert.SerializeObject(state.callResults);
    var count = state.regularCount;
    var owned = state.heroes.ToHashSet();
    if (state.pendingCallNewHero)
    {
        Check(!RecruitEntity.AcknowledgeCall(next, receipt), "premature acknowledgment");
        Check(RecruitEntity.AcknowledgeReward(next, 0, 0, receipt)
              && !RecruitEntity.AcknowledgeReward(next, 0, 0, receipt), "new hero");
    }

    Check(RecruitEntity.AcknowledgeCall(next, receipt)
          && !RecruitEntity.AcknowledgeCall(next, receipt), "call acknowledgment");
    var restored = Reload(next);
    Check(restored.recruit.pendingCall == 0 && !restored.recruit.pendingRewards.Any()
          && owned.SetEquals(restored.recruit.heroes) && restored.recruit.regularCount == count
          && inventory == JsonConvert.SerializeObject(restored.items)
          && results == JsonConvert.SerializeObject(restored.recruit.callResults), "double grant");
}

var starter = Village(Read("p1-starter/20261215-073630-1fec6c57/checkpoints/00001.json",
    "1c6bfcfecf05a971e12b2cf5983b182d6433e8a70e164e0771660cb29586f656"));
Check(starter.recruit.pendingCall == 127 && starter.recruit.pendingCallRuleVersion == 2, "v2");
Acknowledge(Reload(starter));
Console.WriteLine("PASS starter v2 hero 127 pending reveal and single acknowledgment");

var pending = Village(Read("MW055-R6/20261216-123023-696c3ad5/checkpoints/00089.json",
    "35f4c96065a0d76bf839418c295b0b92dac5f29ab630fa3a7d369279c8173863"));
Check(pending.recruit.pendingCall == 137 && pending.recruit.pendingCallRuleVersion == 3
      && pending.recruit.callDrawn.SetEquals(new[]{137}), "v3");
Acknowledge(Reload(pending));
Console.WriteLine("PASS ordinary v3 hero 137 pending duplicate and single acknowledgment");

var source = Read("Manor-R3/20261216-150528-23ec8929/checkpoints/00025.json",
    "6b72ecb7200a5f16554fa8d8b9c4864745f848f9fcdc4bb2fb9bb4d8fdccd285");
PlayerPrefs.Install(source);
var tasks = new TaskCollectionEntity();
tasks.Restore();
var current = Reload(Village(source));
var history = current.recruit;
var prior = history.callResults.ToDictionary(e => e.Key, e => JsonConvert.SerializeObject(e.Value));
var oldReceipt = pending.recruit.pendingCallReceipt;
Check(history.pendingCall == 0 && history.callReceipts.Contains(oldReceipt)
      && prior[oldReceipt] == JsonConvert.SerializeObject(pending.recruit.callResults[oldReceipt])
      && !RecruitEntity.AcknowledgeCall(current, oldReceipt), "retained claim");
Check(RecruitEntity.IsDynamicCall(current, step) && history.regularCount == 28
      && history.callCandidates.SequenceEqual(new[]{125,129,140})
      && history.callCandidates.SequenceEqual(history.refreshReceipts["pool:31"].candidates), "retained candidates");
string before = Snapshot(current);
Check(!entity.Call(current, step, tasks, oldReceipt, 1, false, now) && Snapshot(current) == before, "replay");
Check(entity.GetCallProbability(current, step, 125) > 0 && Snapshot(current) == before, "read only");
Console.WriteLine("PASS v3 prior claims and in-flight candidate pool 31 [125,129,140] before normal refresh");
entity.PrepareCallPool(current, step, now);
var rules = Excel.recruitCallSettingConfig[1];
long balance = current.items[rules.CostItemID];
var seen = new HashSet<int>();
var selected = new HashSet<int>();
var extra = Excel.recruitCallPoolConfig.Values.Where(r => r.ID > 41).Select(r => r.HeroID).ToHashSet();
int acquired = 0;
int total = 0;
while (current.items[rules.CostItemID] >= rules.CostCount)
{
    var r = current.recruit;
    var candidates = RecruitEntity.GetCallCandidates(current, step);
    Check(candidates.Distinct().Count() == 3 && candidates.SequenceEqual(r.callCandidates), "fresh candidate set");
    seen.UnionWith(candidates);
    var weights = candidates.Select(i => Excel.recruitCallQualityConfig[Excel.heroGrowthConfig[i].Quality].Weight).ToArray();
    for (int i = 0; i < candidates.Length; i++)
        Check(entity.GetCallProbability(current, step, candidates[i]) == (float)weights[i] / weights.Sum(), "quality");
    long costBefore = current.items[rules.CostItemID];
    var owned = r.heroes.Append(current.heroId).ToHashSet();
    var inventory = current.items.ToDictionary();
    string id = "isolated-" + total++;
    Check(entity.Call(current, step, tasks, id, 1, false, now), "commit");
    var result = r.callResults[id];
    Check(result.candidates.SequenceEqual(candidates) && candidates.Contains(result.heroId)
          && result.newHero != owned.Contains(result.heroId)
          && current.items[rules.CostItemID] == costBefore - rules.CostCount && r.callReceipts.Contains(id), "payment");
    var hero = Excel.heroGrowthConfig[result.heroId];
    long granted = current.items.GetValueOrDefault(hero.ChipID) - inventory.GetValueOrDefault(hero.ChipID);
    Check(granted == (result.newHero ? 0 : hero.TranslateChip)
          && (current.heroId == hero.ID || r.heroes.Contains(hero.ID)), "ownership and conversion");
    if (result.newHero)
        acquired++;
    selected.Add(result.heroId);
    current = Reload(current);
    Acknowledge(current);
    Check(entity.RefreshCallPool(current, step, RecruitRefreshKind.Abandon, "replace-" + id, now), "replace");
}
before = Snapshot(current);
Check(!entity.Call(current, step, tasks, "insufficient", 1, false, now) && before == Snapshot(current), "no overspend");
Check(current.recruit.regularCount == 28 + total && total * rules.CostCount == balance
      && current.trialInputs == total && current.dailyInputs == total
      && prior.All(p => p.Value == JsonConvert.SerializeObject(current.recruit.callResults[p.Key]))
      && selected.Overlaps(extra), "progress and legacy history");
Console.WriteLine($"PASS isolated dynamic calls {total}, newly owned {acquired}, duplicates {total-acquired}, "
    + $"whistles {balance}->{current.items[rules.CostItemID]}, old dynamic receipts {prior.Count} retained");
Console.WriteLine($"New identities in candidates [{string.Join(",",seen.Intersect(extra).Order())}]");
Console.WriteLine($"New identities paid [{string.Join(",",selected.Intersect(extra).Order())}]");

