using System.Linq;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Observes real equipment ownership and clicks original buyer rows for independent acceptance.</summary>
public static class MiniwowEquipmentProbe
{
    /// <summary>Returns detached original-unit attributes without modifying the live save.</summary>
    /// <param name="heroId">Actual owned hero identity.</param>
    /// <returns>Serialized attribute input and distinct equipment statistics.</returns>
    public static string CaptureAttributes(int heroId)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();

        return JsonConvert.SerializeObject(new {
            selectedHero = forge.selectedHero,
            attributes = forge.CaptureAttributes(home.village, heroId),
            equippedHeroes = forge.CountEquippedHeroes(home.village),
            equippedPieces = forge.CountEquippedPieces(home.village, heroId),
            equippedSlots = forge.GetEquippedSlots(home.village, heroId),
            gold = home.village.ReadHeroGold(heroId)
        });
    }

    /// <summary>Clicks the actual original ShopHeroDeal button through the existing raycast verifier.</summary>
    /// <param name="heroId">Owned identity displayed by the desired row.</param>
    /// <returns>Whether the actual visible button was hit and clicked.</returns>
    public static bool ClickHeroEntry(int heroId)
    {
        var row = Object.FindObjectsOfType<UIBlacksmithHero>().Single(item => {
            var view = (VMBlacksmithHero)item.GetVM();

            return view.heroId == heroId;
        });
        var button = row.GetComponentInChildren<Button>();
        string original = button.name;
        button.name = "EquipmentAcceptanceBuyer";
        try
        {
            return MiniwowHospitalProbe.Click(button.name);
        }
        finally
        {
            button.name = original;
        }
    }
}
