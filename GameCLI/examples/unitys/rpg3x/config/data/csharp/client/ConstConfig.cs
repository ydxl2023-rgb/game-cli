using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class Const
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// NumID
        /// </summary>
        [JsonProperty]
        public int NumID { get; private set; }

        /// <summary>
        /// Value (JSON)
        /// </summary>
        [JsonProperty]
        public string Value { get; private set; }

        /// <summary>
        /// Version
        /// </summary>
        [JsonProperty]
        public string Version { get; private set; }

        /// <summary>
        /// MissingFields
        /// </summary>
        [JsonProperty]
        public string MissingFields { get; private set; }

        /// <summary>
        /// LegacyAliases
        /// </summary>
        [JsonProperty]
        public string LegacyAliases { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (Const exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ConstConfig : Config<Const>
    {
    }

    /// <summary>
    /// export excel Const data
    /// </summary>
    public sealed partial class Excel
    {
        public const int CONST_STAMINA = 10000;
        public const int CONST_STRENGTH = 10001;
        public const int CONST_AGILITY = 10002;
        public const int CONST_WIT = 10003;
        public const int CONST_SPIRT = 10004;
        public const int CONST_LAYER_ATTR_FACTOR = 10005;
        public const int CONST_STAMINA_POWER = 10006;
        public const int CONST_STRENGTH_POWER = 10007;
        public const int CONST_AGILITY_POWER = 10008;
        public const int CONST_WIT_POWER = 10009;
        public const int CONST_SPIRIT_POWER = 10010;
        public const int CONST_HP_POWER = 10011;
        public const int CONST_MP_POWER = 10012;
        public const int CONST_ATTACK_POWER = 10013;
        public const int CONST_DEFENSE_POWER = 10014;
        public const int CONST_HPRECOVER_POWER = 10015;
        public const int CONST_MPRECOVER_POWER = 10016;
        public const int CONST_HITRATE_POWER = 10017;
        public const int CONST_DODGE_POWER = 10018;
        public const int CONST_BLOCK_POWER = 10019;
        public const int CONST_CRITICALRATE_POWER = 10020;
        public const int CONST_CRITICALSTRIKERATE_POWER = 10021;
        public const int CONST_DAMAGE_POWER = 10022;
        public const int CONST_SLOTRATIO_POWER = 10023;
        public const int CONST_WEAPON_ATTR_RATIO = 10024;
        public const int CONST_WAVES = 20001;
        public const int CONST_ELITE = 20003;
        public const int CONST_BOSS = 20004;
        public const int CONST_MAXBAGSLOT = 20005;
        public const int CONST_BUFF_QUALITYS = 20006;
        public const int CONST_BUFF_AD_QUALITYS = 20007;
        public const int CONST_BUFF_TYPES = 20008;
        public const int CONST_REMIND = 30001;
        public const int CONST_LEVELUP = 30002;
        public const int CONST_SOUND_UPLEVEL = 40001;
        public const int CONST_SOUND_EMONEY = 40002;
        public const int CONST_SOUND_EQUIP = 40003;
        public const int CONST_BGM_ARGP = 40004;
        public const int CONST_BGM_ARGP02 = 40005;
        public const int CONST_BGM_ARGP03 = 40006;
        public const int CONST_MYSTERYSHOP_REFRESH_ADCOUNT = 50001;
        public const int CONST_MYSTERYSHOP_REFRESH_COST = 50002;
        public const int CONST_MYSTERYSHOP_SELLNUM = 50003;
        public const int CONST_REFRESH_SHOP_COUNT = 50004;
        public const int CONST_HOME_RUNTIME = 90001;
        public const int CONST_INITIAL_HERO_ID = 90002;
        public const int CONST_INITIAL_HERO_LEVEL = 90003;
        public const int CONST_LOCAL_DATABASE_FILE = 90004;
        public const int CONST_SKILL_TIMELINE_CATALOG = 90005;
        public const int CONST_FACILITY_REPAIR_WIDGET = 90006;
        public const int CONST_FACILITY_NPC_NAME_WIDGET = 90007;
        public const int CONST_FACILITY_NPC_ARRIVAL_EFFECT = 90008;
        public const int CONST_DISASTER_FIRE_EFFECT = 90009;
        public const int CONST_STARTER_BAG = 90010;
        public const int CONST_DISMANTLE_RESOURCE = 90011;
        public const int CONST_TALENT_INITIAL = 90012;
        public const int CONST_TALENT_PER_LEVEL = 90013;
        public const int CONST_TALENT_COST = 90014;
        public const int CONST_INITIAL_HERO_SKILLS = 90015;
        public const int CONST_HOME_FARM = 90016;
        public const int CONST_GUARD_PLAN = 90017;
        public const int CONST_GUARD_GUIDE = 90018;
        public const int CONST_ROGUE_PLAN = 90019;
        public const int CONST_ROGUE_INTERRUPT = 90020;
        public const int CONST_PRIEST_PLAN = 90021;
        public const int CONST_PRIEST_AI = 90022;
        public const int CONST_TOWN_PRODUCTS = 90023;
        public const int CONST_THREAT_SWITCH = 90024;
        public const int CONST_PLAYER_STATISTICS = 90025;
        /// <summary>
        /// config ConstConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Const> constConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static Const propConstById(int nId)
        {
            Const data;
            if (!constConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(Const).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}