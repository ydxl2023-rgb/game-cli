using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// Detached, in-memory fixtures only. Never run a valid supply, save, or launch a Unity scene.
static class CheckQuote
{
    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (sender, e) =>
        {
            var name = new AssemblyName(e.Name).Name + ".dll";
            if (name == "netstandard.dll")
                return Assembly.Load("netstandard, Version=2.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51");
            var file = args.Skip(1).Select(dir => Path.Combine(dir, name)).FirstOrDefault(File.Exists);
            return file == null ? null : Assembly.LoadFrom(file);
        };
        try { Run(Path.Combine(args[0], "Assets/Data/Jsons/Excels")); }
        catch (Exception error)
        {
            for (; error != null; error = error.InnerException)
                Console.Error.WriteLine("{0} {1}", error.GetType().Name, error.Message);
            Environment.ExitCode = 1;
        }
    }

    static void Load<T>(string dir)
    {
        var name = typeof(T).Name + "Config";
        var file = Path.Combine(dir, name + ".bytes");
        var rows = JObject.Parse(File.ReadAllText(file))["data"].ToObject<Dictionary<int, T>>();
        typeof(Excel).GetField(char.ToLowerInvariant(name[0]) + name.Substring(1)).SetValue(null, rows);
    }

    static void Require(bool pass, string test)
    {
        if (!pass) throw new InvalidDataException(test);
    }

    static int rejected;
    static void Refuse(BlacksmithEntity entity, HomeVillageSave data, ReqEquipmentOperation request, int expected)
    {
        var method = typeof(BlacksmithEntity).GetMethod("Change", BindingFlags.Instance | BindingFlags.NonPublic);
        var before = JsonConvert.SerializeObject(data);
        var code = (int)method.Invoke(entity, new object[] { data, request, 0L });
        Require(code == expected && before == JsonConvert.SerializeObject(data), "wrong refusal or changed fixture");
        rejected++;
    }

    static void Run(string dir)
    {
        Load<BlacksmithSetting>(dir);
        Load<BlacksmithShop>(dir);
        Load<BlacksmithMaterial>(dir);
        Load<BlacksmithRecipe>(dir);
        Load<BlacksmithCost>(dir);
        Load<HomeBuildingLevel>(dir);
        var setting = Excel.blacksmithSettingConfig[60002];
        int eligible = 0;
        foreach (var recipe in Excel.blacksmithRecipeConfig.Values)
        {
            var costs = Excel.blacksmithCostConfig.Values.Where(c => c.RecipeID == recipe.ID
                && Excel.blacksmithMaterialConfig[c.ItemID].BuyoutPrice > 0).ToArray();
            var data = new HomeVillageSave();
            var entity = new BlacksmithEntity();
            entity.SelectShop(recipe.BuildingID);
            entity.SelectRecipe(recipe.ID);
            data.buildings[recipe.BuildingID] = 1;
            long price;
            Require(entity.Quote(data, out price).Count == 0 && price == 0, "without paper");
            if (costs.Length == 0) continue;

            Require(recipe.PaperID > 0 && costs.Length == 1, "unexpected buyout table");
            var cost = costs.Single();
            var unit = Excel.blacksmithMaterialConfig[cost.ItemID].BuyoutPrice;
            data.items.Add(recipe.PaperID, 1);
            var before = JsonConvert.SerializeObject(data);
            var quote = entity.Quote(data, out price);
            Require(price == (long)unit * cost.Amount && quote.Count == 1 && quote[cost.ItemID] == cost.Amount
                && before == JsonConvert.SerializeObject(data), "full shortage");
            var request = new ReqEquipmentOperation { action = BlacksmithAction.Supply, recipeId = recipe.ID,
                quantity = 1, price = price, materials = quote };
            data.items[setting.DiamondID] = price - 1;
            Refuse(entity, data, request, Excel.TEXT_BLACKSMITH_NO_MATERIAL);
            data.items[setting.DiamondID] = price;
            request.price++;
            Refuse(entity, data, request, Excel.TEXT_BLACKSMITH_NO_SELECTION);
            request.price = price;
            request.quantity++;
            Refuse(entity, data, request, Excel.TEXT_BLACKSMITH_NO_SELECTION);
            request.quantity = 1;
            request.recipeId = 0;
            Refuse(entity, data, request, Excel.TEXT_BLACKSMITH_NO_SELECTION);
            request.recipeId = recipe.ID;
            request.materials = null;
            Refuse(entity, data, request, Excel.TEXT_BLACKSMITH_NO_SELECTION);
            request.materials = new Dictionary<int, long> { { cost.ItemID, cost.Amount + 1 } };
            Refuse(entity, data, request, Excel.TEXT_BLACKSMITH_NO_SELECTION);
            request.materials = new Dictionary<int, long> { { recipe.PaperID, cost.Amount } };
            Refuse(entity, data, request, Excel.TEXT_BLACKSMITH_NO_SELECTION);
            request.materials = quote;
            data.items.Remove(recipe.PaperID);
            Refuse(entity, data, request, Excel.TEXT_BLACKSMITH_NO_SELECTION);
            data.items.Add(recipe.PaperID, 1);
            entity.ChangeQuantity(1);
            Require(entity.Quote(data, out price).Count == 0 && price == 0, "one paper for two");
            data.items[recipe.PaperID] = 2;
            Require(entity.Quote(data, out price)[cost.ItemID] == 2 * cost.Amount
                && price == 2 * request.price, "two papers for two");
            Refuse(entity, data, request, Excel.TEXT_BLACKSMITH_NO_SELECTION);
            entity.ChangeQuantity(-1);
            data.items[recipe.PaperID] = 1;
            data.items[cost.ItemID] = cost.Amount - 1;
            Require(entity.Quote(data, out price)[cost.ItemID] == 1 && price == unit, "one missing");
            data.items[cost.ItemID] = cost.Amount;
            Require(entity.Quote(data, out price).Count == 0 && price == 0, "all paid materials owned");
            Refuse(entity, data, request, Excel.TEXT_BLACKSMITH_NO_SELECTION);
            data.items.Remove(cost.ItemID);
            data.buildings[recipe.BuildingID] = 0;
            Refuse(entity, data, request, Excel.TEXT_BLACKSMITH_NO_SELECTION);
            data.buildings[recipe.BuildingID] = 1;
            for (int i = 0; i < setting.MaximumItemCount; i++)
                data.blacksmith.shelf.Add(new BlacksmithEquipment { recipeId = recipe.ID, id = i + 1 });
            Refuse(entity, data, request, Excel.TEXT_BLACKSMITH_NO_SELECTION);
            data.blacksmith.shelf.Clear();
            entity.SelectShop(Excel.blacksmithShopConfig.Keys.First(id => id != recipe.BuildingID));
            entity.SelectRecipe(recipe.ID);
            Refuse(entity, data, request, Excel.TEXT_BLACKSMITH_NO_SELECTION);
            entity.Cancel();
            Require(entity.Quote(data, out price).Count == 0 && price == 0, "cancelled");
            Refuse(entity, data, request, Excel.TEXT_BLACKSMITH_NO_SELECTION);
            Console.WriteLine("recipe={0} material={1} total={2}", recipe.ID, cost.ItemID, request.price);
            eligible++;
        }
        Require(eligible == 12, "recipe coverage");
        Console.WriteLine("PASS total={0} eligible={1} refused={2}", Excel.blacksmithRecipeConfig.Count, eligible, rejected);
    }
}
