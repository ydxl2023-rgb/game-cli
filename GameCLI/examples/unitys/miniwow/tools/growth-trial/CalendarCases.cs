extern alias Product;
global using TaskStatus = Product::TaskStatus;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Config;
using Newtonsoft.Json;

// Detached boundary predicates only. No player, clock write, economy or grant callback.
static void Check(bool result, string name)
{
    if (!result)
        throw new InvalidOperationException(name);
    Console.WriteLine(name);
}

var setting = Excel.growthTrialSettingConfig.Values.Single();
var duration = setting.DurationDays;
long date = GrowthTrialSave.today;
var ledger = new GrowthTrialSave { period = date };
ledger.Visit(date);
ledger.Visit(date);
Check(ledger.IsValid() && ledger.counts[ETaskConditionType.Login] == 1, "same date counted once");
Check(!ledger.IsOpen(date - 1, duration), "earlier date rejected");
Check(ledger.IsOpen(date + duration - 1, duration), "last day inside");
Check(!ledger.IsOpen(date + duration, duration), "exclusive deadline");
var recovered = JsonConvert.DeserializeObject<GrowthTrialSave>(JsonConvert.SerializeObject(ledger));
Check(recovered.IsValid() && recovered.tasks.Count == 0 && recovered.normal.Count == 0, "empty receipts round trip");
var view = new GrowthTrialSnapshot { normal = new HashSet<int>(), extra = new HashSet<int>() };
Check(!view.CanClaim(0, false) && !view.CanClaim(-1, true), "invalid progress identities");
foreach (int id in setting.ProgressIDs)
{
    var row = Excel.growthTrialProgressConfig[id];
    view.score = row.ProgressValue - 1;
    Check(!view.CanClaim(id, false) && !view.CanClaim(id, true), "below threshold " + id);
    view.score = row.ProgressValue;
    Check(view.CanClaim(id, false) && !view.CanClaim(id, true), "threshold and entitlement " + id);
    view.normal.Add(id);
    Check(!view.CanClaim(id, false) && !view.CanClaim(id, true), "duplicate predicate " + id);
}
Check(!ledger.tasks.Any() && !ledger.normal.Any() && !ledger.extra.Any(), "predicates cannot grant");
ledger.Seal(new GrowthTrialSnapshot { normal = new HashSet<int>(), extra = new HashSet<int>() });
Check(ledger.IsValid() && !ledger.IsOpen(date, duration) && !ledger.pendingTasks.Any()
    && !ledger.pendingBoxes.Any(), "closed without credit or reopening");

// Feed the actual e2cs files into the generated readonly fields for this offline process.
namespace Config
{
    public sealed partial class Excel
    {
        static Excel()
        {
            growthTrialSettingConfig = Read<GrowthTrialSettingConfig>("GrowthTrialSetting").data;
            growthTrialTaskConfig = Read<GrowthTrialTaskConfig>("GrowthTrialTask").data;
            growthTrialProgressConfig = Read<GrowthTrialProgressConfig>("GrowthTrialProgress").data;
            taskConfig = Read<TaskConfig>("Task").data;
        }

        private static T Read<T>(string name)
        {
            return JsonConvert.DeserializeObject<T>(File.ReadAllText("client/Assets/Data/Jsons/Excels/" + name + "Config.bytes"));
        }
    }
}
