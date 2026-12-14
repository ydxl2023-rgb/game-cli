using System;using System.Collections.Generic;using System.IO;using Newtonsoft.Json;
public sealed class BlacksmithEquipment
{
    /// <summary>Current enhancement level.</summary>
    public int level
    { get; set; }

    /// <summary>Protected from transfer and dismantling.</summary>
    public bool locked
    { get; set; }

    /// <summary>Ordered rolled affix identities.</summary>
    public List<int> affixes
    { get; set; } = new List<int>();

    /// <summary>Unique saved instance identity.</summary>
    public long id
    { get; set; }

    /// <summary>Original equipment definition.</summary>
    public int recipeId
    { get; set; }
}
public sealed class BlacksmithAttributes
{
    /// <summary>Summed affix values by attribute ID.</summary>
    public Dictionary<int, int> modifiers
    { get; set; } = new Dictionary<int, int>();

    /// <summary>Worn instances at capture.</summary>
    public BlacksmithEquipment[] equipment
    { get; set; } = Array.Empty<BlacksmithEquipment>();

    /// <summary>Configured original-unit attribute projection version.</summary>
    public int ruleVersion
    { get; set; }

    /// <summary>Actually owned hero key.</summary>
    public int heroId
    { get; set; }

    /// <summary>Actual level at capture.</summary>
    public int level
    { get; set; }

    /// <summary>Evaluated total star at capture.</summary>
    public int star
    { get; set; }

    /// <summary>Ordered learned skill versions, absent on old hunting records.</summary>
    public int[] skillIds
    { get; set; }

    /// <summary>Local normalized combat rating for roster display and fast deployment.</summary>
    public long power
    { get; set; }

    /// <summary>Ungeared attack at this level and star in original absolute units.</summary>
    public int baseAttack
    { get; set; }

    /// <summary>Ungeared health at this level and star in original absolute units.</summary>
    public int baseHealth
    { get; set; }

    /// <summary>Ungeared armor at this level and star in original absolute units.</summary>
    public int baseArmor
    { get; set; }

    /// <summary>Original absolute attack provided by the equipped weapon.</summary>
    public int equipmentAttack
    { get; set; }

    /// <summary>Original absolute health provided by the equipped weapon.</summary>
    public int equipmentHealth
    { get; set; }

    /// <summary>Original absolute armor provided by the equipped weapon.</summary>
    public int equipmentArmor
    { get; set; }

    /// <summary>Equipment instances that produced these values.</summary>
    public long[] equipmentIds
    { get; set; } = Array.Empty<long>();
}

public class ExploreRandomEventSave { public string eventId; public int defId; }
public class HomeVillageSave {public BlacksmithAttributes a;}
public class HeroEntity {
 public long health; public int configurationId,healthPercent;
 public HeroEntity(HomeVillageSave save,int id){configurationId=id;health=save.a.baseHealth;healthPercent=100;}
 public void Destroy(){}
 public static long ReadHealth(HomeVillageSave save,int heroId)=>save.a.baseHealth;
 public static long ReadMaxHealth(HomeVillageSave save,int heroId)=>save.a.baseHealth;
}
public class BlacksmithEntity { public static BlacksmithAttributes CaptureAttributes(HomeVillageSave save,int id)=>save.a; }
namespace Config { public sealed partial class Excel {
 static Excel() {
 fightBuffConfig=JsonConvert.DeserializeObject<FightBuffConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FightBuffConfig.bytes")).data;
 fightBuffPlayConfig=JsonConvert.DeserializeObject<FightBuffPlayConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FightBuffPlayConfig.bytes")).data;
 fightBuffShowConfig=JsonConvert.DeserializeObject<FightBuffShowConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FightBuffShowConfig.bytes")).data;
 fightFailureTipConfig=JsonConvert.DeserializeObject<FightFailureTipConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FightFailureTipConfig.bytes")).data;
 fightLaneConfig=JsonConvert.DeserializeObject<FightLaneConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FightLaneConfig.bytes")).data;
 fightModelConfig=JsonConvert.DeserializeObject<FightModelConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FightModelConfig.bytes")).data;
 fightModelSkillConfig=JsonConvert.DeserializeObject<FightModelSkillConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FightModelSkillConfig.bytes")).data;
 fightPlayConfig=JsonConvert.DeserializeObject<FightPlayConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FightPlayConfig.bytes")).data;
 fightProjectileConfig=JsonConvert.DeserializeObject<FightProjectileConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FightProjectileConfig.bytes")).data;
 fightRuleConfig=JsonConvert.DeserializeObject<FightRuleConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FightRuleConfig.bytes")).data;
 fightSettlementConfig=JsonConvert.DeserializeObject<FightSettlementConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FightSettlementConfig.bytes")).data;
 fightSkillConfig=JsonConvert.DeserializeObject<FightSkillConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FightSkillConfig.bytes")).data;
 fightSkillEffectConfig=JsonConvert.DeserializeObject<FightSkillEffectConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FightSkillEffectConfig.bytes")).data;
 fightWaveConfig=JsonConvert.DeserializeObject<FightWaveConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FightWaveConfig.bytes")).data;
 exploreDispatchEventConfig=JsonConvert.DeserializeObject<ExploreDispatchEventConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/ExploreDispatchEventConfig.bytes")).data;
 exploreDispatchSettingConfig=JsonConvert.DeserializeObject<ExploreDispatchSettingConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/ExploreDispatchSettingConfig.bytes")).data;
 blacksmithAttributeConfig=JsonConvert.DeserializeObject<BlacksmithAttributeConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/BlacksmithAttributeConfig.bytes")).data;
 exploreRandomEventConfig=JsonConvert.DeserializeObject<ExploreRandomEventConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/ExploreRandomEventConfig.bytes")).data;
 battleEntryConfig=JsonConvert.DeserializeObject<BattleEntryConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/BattleEntryConfig.bytes")).data;
 heroGrowthSettingConfig=JsonConvert.DeserializeObject<HeroGrowthSettingConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/HeroGrowthSettingConfig.bytes")).data;
}}}
public static class CommonText { public static string Get(int id)=>id.ToString(); }
