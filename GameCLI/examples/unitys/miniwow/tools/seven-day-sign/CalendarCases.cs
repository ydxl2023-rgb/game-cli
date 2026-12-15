using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

// Isolated calendar only. No live player, reward receiver, Unity clock or task state.
var config = File.ReadAllText("client/Assets/Data/Jsons/Excels/SevenDaySignDayConfig.bytes");
var rows = JsonConvert.DeserializeObject<Config.SevenDaySignDayConfig>(config).data.Values
    .OrderBy(row => row.NeedDay).ToArray();
void Check(string name, bool condition)
{
    if (!condition)
        throw new InvalidOperationException(name);
    Console.WriteLine(name);
}
Check("ordered thresholds", rows.Select(r => r.NeedDay).SequenceEqual(Enumerable.Range(1, 7)));
var ledger = new SevenDaySignSave();
var date = new DateTime(2026, 12, 31, 23, 59, 59, DateTimeKind.Local);
Check("first visit", ledger.Visit(date, rows.Length));
var first = ledger.Capture(rows, date);
Check("midnight", first.nextTime == new DateTimeOffset(date).ToUnixTimeSeconds() + 1);
Check("reject future and invalid", first.SelectRewards(2).Length == 0 && first.SelectRewards(-1).Length == 0);
Check("same day", !ledger.Visit(date, rows.Length));
date = date.AddSeconds(1);
Check("year boundary", ledger.Visit(date, rows.Length) && ledger.day == 2);
date = date.AddDays(4);
Check("absence", ledger.Visit(date, rows.Length) && ledger.day == 3);
Check("clock rollback", !ledger.Visit(date.AddDays(-2), rows.Length));
var state = ledger.Capture(rows, date);
Check("single", state.SelectRewards(2).Single().itemId == 30145);
var candidate = JsonConvert.DeserializeObject<SevenDaySignSave>(JsonConvert.SerializeObject(ledger));
candidate.Record(rows[1]);
Check("discard detached candidate", ledger.receipts.Count == 0 && state.SelectRewards(0).Length == 3);
ledger = JsonConvert.DeserializeObject<SevenDaySignSave>(JsonConvert.SerializeObject(candidate));
state = ledger.Capture(rows, date);
Check("roundtrip and duplicate", state.SelectRewards(2).Length == 0 && !ledger.Visit(date, rows.Length));
Check("catch up", state.SelectRewards(0).Select(r => r.needDay).SequenceEqual(new[]{1,3}));
for (int day = 4; day <= 7; day++)
{
    date = date.AddDays(1);
    Check("visit " + day, ledger.Visit(date, rows.Length) && ledger.day == day);
}
state = ledger.Capture(rows, date);
Check("day seven", state.SelectRewards(7).Single().itemId == 70021 && state.SelectRewards(7).Single().itemNum == 50);
foreach (var slot in state.SelectRewards(0))
    ledger.Record(rows.Single(r => r.NeedDay == slot.needDay));
Check("no cycle", !ledger.Visit(date.AddDays(30), rows.Length) && ledger.Capture(rows, date).complete
    && ledger.Capture(rows, date).SelectRewards(0).Length == 0);
Check("committed ledger valid",ledger.IsValid(configRows()));
Check("enum preserves receipt wire values", (int)SevenDaySignStatus.Available == 1
    && (int)SevenDaySignStatus.Received == 2 && (int)SevenDaySignStatus.Locked == 3);
var encoded = JsonConvert.SerializeObject(ledger);
Check("numeric save format", encoded.Contains("\"status\":2"));
void Reject(string name, Action<SevenDaySignSave> damage)
{
    var isolated = JsonConvert.DeserializeObject<SevenDaySignSave>(encoded);
    damage(isolated);
    Check(name, !isolated.IsValid(configRows()) && JsonConvert.SerializeObject(ledger) == encoded);
}
Reject("missing collection", s => s.receipts = null);
Reject("missing receipt", s => s.receipts[1] = null);
Reject("invalid key", s => s.receipts.Add(0,s.receipts[1]));
Reject("wrong day", s => s.receipts[2].needDay = 3);
Reject("unearned day", s => s.day = 6);
Reject("non-received status", s => s.receipts[1].status = SevenDaySignStatus.Available);
Reject("item mismatch", s => s.receipts[1].itemId = 81001);
Reject("quantity mismatch", s => s.receipts[1].itemNum++);
Reject("invalid login", s => s.lastLogin = 0);
System.Collections.Generic.Dictionary<int, Config.SevenDaySignDay> configRows() => rows.ToDictionary(r => r.ID);
