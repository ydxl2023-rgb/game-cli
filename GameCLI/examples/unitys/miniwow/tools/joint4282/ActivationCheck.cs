using System;
using System.IO;
using System.Linq;
using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

internal static class ActivationCheck
{
    private static void Load(string name)
    {
        var text = File.ReadAllText("Assets/Data/Jsons/Excels/" + name + "Config.bytes");
        var type = typeof(Excel).Assembly.GetType("Config." + name + "Config");
        var data = (IConfigData)JsonConvert.DeserializeObject(text, type);
        typeof(Excel).GetField(data.GetName()).SetValue(null, data.GetData());
    }

    public static void Main(string[] args)
    {
        Load("RecruitHero");
        Load("BlacksmithHero");
        RecruitResult prior = null;
        for (int i = 0; i < 2; i++)
        {
            Load("RecruitResult");
            RecruitResult result;
            int count = 0;
            foreach (var rule in Excel.recruitResultConfig.Values)
            {
                if (rule.AutoUseItemID <= 0)
                    continue;
                if (!RecruitEntity.TryGetActivation(rule.AutoUseItemID, out result) || result != rule)
                    throw new Exception("Wrong binding");
                count++;
            }
            foreach (int id in new[] { 0, -1, 610102, 620102, 630102, 31127, 76024, 70001 })
                if (RecruitEntity.TryGetActivation(id, out result))
                    throw new Exception("Unexpected activation");
            if (!RecruitEntity.TryGetActivation(30138, out result) || result.ID != 138 || result == prior)
                throw new Exception("Stale rule");
            prior = result;
            Console.WriteLine("load {0}, active {1}, negative 8", i + 1, count);
        }
        var raw = JObject.Parse(File.ReadAllText(args[0]));
        var save = JsonConvert.DeserializeObject<HomeVillageSave>((string)raw["home.homeentity.village"]);
        string before = JsonConvert.SerializeObject(save);
        try
        {
            RecruitEntity.ActivateReward(save, prior, 0, 60753);
            throw new Exception("Invalid amount accepted");
        }
        catch (InvalidOperationException) {}
        if (JsonConvert.SerializeObject(save) != before)
            throw new Exception("Rejected mutation");
        long pieces;
        save.items.TryGetValue(31138, out pieces);
        RecruitEntity.ActivateReward(save, prior, 1, 60753);
        if (save.recruit.heroes.Count(id => id == 138) != 1 || save.items[31138] != pieces + 10)
            throw new Exception("Duplicate conversion");
        Console.WriteLine("invalid amount unchanged, owned conversion +10, single hero");
    }
}
