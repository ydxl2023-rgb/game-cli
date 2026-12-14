using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Entity;

/// <summary>Checks detached equipment payloads without invoking a transaction or advancing the clock.</summary>
public static partial class PartyReviewObserver
{
    /// <summary>Round trips large identifiers through the same JSON library used for village saves.</summary>
    /// <param name="identity">Decimal item identity that cannot be represented by a double.</param>
    /// <returns>Detached data and method signatures for the tool preflight.</returns>
    public static string EquipmentContracts(string identity)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        Func<BlacksmithEntity, ReqEquipmentOperation, long, int> change = home.village.ChangeEquipment;
        Func<long, bool> clock = home.village.AdvanceShop;
        long id = long.Parse(identity, CultureInfo.InvariantCulture);
        var row = new EquipmentListing {
            item = new BlacksmithEquipment { id = id, recipeId = 520401, level = 4, affixes = new List<int> { 1, 1 } },
            seller = 125, expires = DateTime.UtcNow.Ticks, price = id
        };
        var actions = new[] {
            BlacksmithAction.Lock, BlacksmithAction.Dismantle, BlacksmithAction.Enhance,
            BlacksmithAction.Buyback, BlacksmithAction.Supply
        };
        var requests = actions.Select(action => new ReqEquipmentOperation {
            action = action, ids = new[] { id }, level = row.item.level, locked = false,
            expires = row.expires, price = row.price, recipeId = row.item.recipeId,
            quantity = 1, materials = new Dictionary<int, long> { [76055] = id }
        });
        var restored = JsonConvert.DeserializeObject<ReqEquipmentOperation[]>(JsonConvert.SerializeObject(requests));
        var listing = JsonConvert.DeserializeObject<EquipmentListing>(JsonConvert.SerializeObject(row));

        return JsonConvert.SerializeObject(new {
            listing, restored, change = change.Method.Name, clock = clock.Method.Name,
            actions = restored.Select(request => request.action.ToString()), detachedOnly = true
        });
    }
}
