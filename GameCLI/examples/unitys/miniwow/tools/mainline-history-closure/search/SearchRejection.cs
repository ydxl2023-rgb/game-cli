using System;
using System.IO;
using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Exercises rejected search requests on detached copies of the paid area two history.</summary>
internal static class SearchRejection
{
    /// <summary>Reads the unmodified archive and evaluates the two rejection paths.</summary>
    public static void Main(string[] args)
    {
        Console.WriteLine("Assembly-CSharp MVID=" + typeof(Excel).Assembly.ManifestModule.ModuleVersionId);
        Load("ExploreSearchConfig");
        Load("HomeFeatureConfig");
        var raw = JObject.Parse(File.ReadAllText(args[0]));
        string village = (string)raw["home.homeentity.village"];
        var original = JsonConvert.DeserializeObject<HomeVillageSave>(village);
        var rules = new ExploreEntity();
        var rule = Excel.exploreSearchConfig[1];
        var unlock = Excel.homeFeatureConfig[rule.FeatureID].RequiredTaskID;
        string paid = "34ad08cc20be4616897d3f298a9a5a8f";
        if (rule.TicketID != 83009 || rule.Cost != 1 || unlock != 62101
            || !original.receipts.Contains(unlock) || !original.receipts.Contains(rule.RequiredTaskID)
            || original.items[rule.TicketID] != 95 || original.explore.search.purchases[paid].areaId != 2
            || rules.ReadCurrentArea(original) != 2 || !rules.IsAreaUnlocked(original, 2))
            throw new InvalidDataException("Search history mismatch.");

        Check(rules, original, paid, ExploreSearchStatus.Unavailable);
        var empty = JsonConvert.DeserializeObject<HomeVillageSave>(village);
        empty.items[rule.TicketID] = 0;
        Check(rules, empty, Guid.NewGuid().ToString("N"), ExploreSearchStatus.Insufficient);
    }

    /// <summary>Loads a generated table using the production name and data contract.</summary>
    private static void Load(string table)
    {
        var text = File.ReadAllText("Assets/Data/Jsons/Excels/" + table + ".bytes");
        var type = typeof(Excel).Assembly.GetType("Config." + table);
        var data = (IConfigData)JsonConvert.DeserializeObject(text, type);
        var field = typeof(Excel).GetField(data.GetName());
        field.SetValue(null, data.GetData());
    }

    /// <summary>Compares the entire serialized aggregate before and after rejection.</summary>
    private static void Check(ExploreEntity rules, HomeVillageSave copy, string request, ExploreSearchStatus expected)
    {
        string before = JsonConvert.SerializeObject(copy);
        var status = rules.SearchEvents(copy, 2, request, DateTime.UtcNow.Ticks);
        if (status != expected || before != JsonConvert.SerializeObject(copy))
            throw new InvalidOperationException("Unexpected status or mutated aggregate " + status);

        Console.WriteLine("PASS area=2 request={0} status={1} tickets={2} purchases={3} unchanged=true",
            request, status, copy.items[83009], copy.explore.search.purchases.Count);
    }
}
