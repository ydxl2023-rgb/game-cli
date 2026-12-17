using System;
using System.Linq;
using Config;
using static MysticAction;

long now = DateTimeOffset.Parse("2026-12-17T12:00:00+08:00").ToUnixTimeMilliseconds();
var village = new HomeVillageEntity { paid = true };
TaskCollectionEntity.Current.claimed = true;
int passed = 0;
void Check(bool ok, string condition)
{
    if (!ok) throw new Exception(condition);
    Console.WriteLine($"ok {++passed} {condition}");
}
MysticRealmSave Realm() => village.state.mysticRealm;
bool Act(MysticAction command, int value = 0) => village.ActMystic(Realm().revision, now, command, value);
var task = Excel.taskConfig[62810];
Check(village.AdvanceManor(now, true), "territory created");
Check(!village.StartMystic(0, now, 2, false, false), "locked difficulty");
Check(village.StartMystic(0, now, 1, false, false), "free start");
Check(!village.StartMystic(0, now, 1, false, false) && Realm().exploreTimes == 1, "duplicate start rejected");
string frozen = village.Json;
village.Restore(frozen);
Check(frozen == village.Json && Realm().run.cells.Count == 25, "entire generated floor round trip");
Check(!Act(Move, -1) && !Act(Move, 25) && !Act(Move, Realm().run.curPos), "invalid moves");
Check(!Act(NextLevel) && village.ManorProgressFor(task) == 0, "spawn is not progress");
var floor = Realm().run;
var goal = floor.cells.FindIndex(c => c.nodeType == MysticNode.Exit);
while (Realm().run.curPos != goal)
{
    int p = Realm().run.curPos;
    int target = p / 5 == goal / 5 ? p + Math.Sign(goal - p) : p + 5 * Math.Sign(goal / 5 - p / 5);
    long before = Realm().revision;
    Check(Act(Move, target) && !village.ActMystic(before, now, Move, p), "move and stale rejection");
    if (Realm().run.cells[target].status == MysticCellStatus.DecisionPending)
        Check(!Act(Choice, 3) && Act(Choice, 0) && !Act(Choice, 0), "one branch only");
}
Check(village.ManorProgressFor(task) == 0 && Act(NextLevel) && village.ManorProgressFor(task) == 1,
      "completed first level without battle");
Check(Realm().run.level == 2 && !Act(NextLevel), "no duplicate advance");
long amount = Realm().run.items[70062];
Check(!village.state.items.ContainsKey(70062) && amount > 0, "temporary only");
now += 86400000;
Check(village.ReadMysticRealm(now).exploreTimes == 2 && Realm().run.level == 2, "midnight retains session");
village.failWrite = true;
string pending = village.Json;
try { Act(Settle); throw new Exception("write accepted"); } catch (System.IO.IOException) { }
village.failWrite = false;
Check(village.Json == pending && Act(Settle) && !Act(Settle) && village.state.items[70062] == amount, "atomic payout");
Check(Act(SaveRecord) && !Act(SaveRecord), "record acknowledged once");
for (int i = 0; i < 2; i++)
    Check(village.StartMystic(Realm().revision, now, 0, true, false) && Act(End), "record replay");
Check(!village.StartMystic(Realm().revision, now, 0, true, true), "missing ticket");
village.state.items[70069] = 1;
Check(village.StartMystic(Realm().revision, now, 0, true, true) && Act(End) && village.state.items[70069] == 0
    && village.state.items[70062] == 4 * amount && village.ManorProgressFor(task) == 1, "ticket and no extra task");
now = Realm().record.expires;
Check(!village.StartMystic(Realm().revision, now, 0, true, false), "expired at exact deadline");

var replay = MysticRealmSave.ReplayItems(new() {
    [70063]=9, [70065]=1, [83028]=7, [70062]=10, [83031]=4, [83038]=1
});
Check(replay.Keys.Order().SequenceEqual(new[] {70062,83031,83038}), "filter special items from replay");
