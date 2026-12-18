using Newtonsoft.Json;

/// <summary>Resolve consumable effects from the original item command list.</summary>
public static class ItemUtility
{
    /// <summary>Find the item skill independently of a hero's learned skill list.</summary>
    public static bool TryGetSkill(int itemId, out int skillId)
    {
        skillId = 0;
        if (!Config.Excel.itemConfig.TryGetValue(itemId, out var item) || item.Type != 5
            || string.IsNullOrEmpty(item.Effects))
            return false;

        foreach (var command in JsonConvert.DeserializeObject<string[][]>(item.Effects))
        {
            if (command.Length == 2 && command[0] == "UseSkill" && int.TryParse(command[1], out skillId))
                return Config.Excel.skillConfig.ContainsKey(skillId);
        }

        return false;
    }
}
