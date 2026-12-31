using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class LegacyLanguage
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
        /// EN
        /// </summary>
        [JsonProperty]
        public string EN { get; private set; }

        /// <summary>
        /// CN
        /// </summary>
        [JsonProperty]
        public string CN { get; private set; }

        /// <summary>
        /// KR
        /// </summary>
        [JsonProperty]
        public string KR { get; private set; }

        /// <summary>
        /// CNTC
        /// </summary>
        [JsonProperty]
        public string CNTC { get; private set; }

        /// <summary>
        /// MissingFields
        /// </summary>
        [JsonProperty]
        public string MissingFields { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (LegacyLanguage exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class LegacyLanguageConfig : Config<LegacyLanguage>
    {
    }

    /// <summary>
    /// export excel LegacyLanguage data
    /// </summary>
    public sealed partial class Excel
    {
        public const int LG_VERSION_UPDATE = 10000;
        public const int LG_VERSION_DOWNLOAD = 10001;
        public const int LG_VERSION_DEMPORESS = 10002;
        public const int LG_USERNAME_ERROR = 10003;
        public const int LG_PASSWORD_ERROR = 10004;
        public const int LG_CONNECT_FAILURE = 10005;
        public const int LG_UNDEFINE_ERROR = 10006;
        public const int LG_DISCONNECT = 10007;
        public const int LG_VERSION = 10008;
        public const int LG_LOGIN = 10009;
        public const int LG_EQUIP = 10010;
        public const int LG_EQUIP_CHANGE = 10011;
        public const int LG_ITEM_USE = 10012;
        public const int LG_RECONNECT = 10013;
        public const int LG_FIGHT_MESSAGE = 10014;
        public const int LG_FIGHT_PAUSE = 10015;
        public const int LG_BUTTON_YES = 10016;
        public const int LG_BUTTON_NO = 10017;
        public const int LG_ERROR_EXIST = 10018;
        public const int LG_PICKUP_ITEM = 10019;
        public const int LG_LEVEL_TITLE = 10020;
        public const int LG_CRITICAL = 10021;
        public const int LG_CRITICAL_STRIKE = 10022;
        public const int LG_BLOCK = 10023;
        public const int LG_DODGE = 10024;
        public const int LG_NOHIT = 10025;
        public const int LG_PAGEINDEX = 10026;
        public const int LG_WARNING = 10027;
        public const int LG_SHOPBOXDROP = 10028;
        public const int LG_ERROR = 10029;
        public const int LG_MISSING = 10030;
        public const int LG_LEVEL = 10031;
        public const int LG_SHOPERROR = 10032;
        public const int LG_ERR_BAGFULL = 10033;
        public const int LG_TITLE_LEVEL = 10034;
        public const int LG_ERR_PREFESSION = 10035;
        public const int LG_ATTR_FORMAT = 10036;
        public const int LG_NAME_SKILL_LV = 10037;
        public const int LG_ATTR_POWER = 10038;
        public const int LG_PORMPT_NOAD = 10039;
        public const int LG_MYSTERY_REFRESH_NUM = 10040;
        public const int LG_IMM_EXIT = 10041;
        public const int LG_IMM_TIME_EXIT = 10042;
        public const int LG_NAME_EQUIP_BOY01_BELT01 = 20000;
        public const int LG_NAME_EQUIP_BOY01_BELT02 = 20001;
        public const int LG_NAME_EQUIP_BOY01_BELT03 = 20002;
        public const int LG_NAME_EQUIP_BOY01_CLOTH01 = 20003;
        public const int LG_NAME_EQUIP_BOY01_CLOTH02 = 20004;
        public const int LG_NAME_EQUIP_BOY01_CLOTH03 = 20005;
        public const int LG_NAME_EQUIP_BOY01_CLOTH04 = 20006;
        public const int LG_NAME_EQUIP_BOY01_CLOTH05 = 20007;
        public const int LG_NAME_EQUIP_BOY01_CLOTH06 = 20008;
        public const int LG_NAME_EQUIP_BOY01_CLOTH07 = 20009;
        public const int LG_NAME_EQUIP_BOY01_CROWN01 = 20010;
        public const int LG_NAME_EQUIP_BOY01_CROWN02 = 20011;
        public const int LG_NAME_EQUIP_BOY01_CROWN03 = 20012;
        public const int LG_NAME_EQUIP_BOY01_CROWN04 = 20013;
        public const int LG_NAME_EQUIP_BOY01_FACE01 = 20014;
        public const int LG_NAME_EQUIP_BOY01_FACE02 = 20015;
        public const int LG_NAME_EQUIP_BOY01_FACE03 = 20016;
        public const int LG_NAME_EQUIP_BOY01_FACE04 = 20017;
        public const int LG_NAME_EQUIP_BOY01_GLOVE01 = 20018;
        public const int LG_NAME_EQUIP_BOY01_GLOVE02 = 20019;
        public const int LG_NAME_EQUIP_BOY01_GLOVE03 = 20020;
        public const int LG_NAME_EQUIP_BOY01_GLOVE04 = 20021;
        public const int LG_NAME_EQUIP_BOY01_GLOVE05 = 20022;
        public const int LG_NAME_EQUIP_BOY01_GLOVE06 = 20023;
        public const int LG_NAME_EQUIP_BOY01_HAIR01 = 20024;
        public const int LG_NAME_EQUIP_BOY01_HAIR02 = 20025;
        public const int LG_NAME_EQUIP_BOY01_HAIR03 = 20026;
        public const int LG_NAME_EQUIP_BOY01_HAIR04 = 20027;
        public const int LG_NAME_EQUIP_BOY01_HAIR05 = 20028;
        public const int LG_NAME_EQUIP_BOY01_HAIR1HALF = 20029;
        public const int LG_NAME_EQUIP_BOY01_HAIR2HALF = 20030;
        public const int LG_NAME_EQUIP_BOY01_HAIR3HALF = 20031;
        public const int LG_NAME_EQUIP_BOY01_HAIR4HALF = 20032;
        public const int LG_NAME_EQUIP_BOY01_HAIR5HALF = 20033;
        public const int LG_NAME_EQUIP_BOY01_HAT01 = 20034;
        public const int LG_NAME_EQUIP_BOY01_HAT02 = 20035;
        public const int LG_NAME_EQUIP_BOY01_HAT03 = 20036;
        public const int LG_NAME_EQUIP_BOY01_HELM01 = 20037;
        public const int LG_NAME_EQUIP_BOY01_HELM02 = 20038;
        public const int LG_NAME_EQUIP_BOY01_HELM03 = 20039;
        public const int LG_NAME_EQUIP_BOY01_HELM04 = 20040;
        public const int LG_NAME_EQUIP_BOY01_HELM05 = 20041;
        public const int LG_NAME_EQUIP_BOY01_HELM06 = 20042;
        public const int LG_NAME_EQUIP_BOY01_HELM07 = 20043;
        public const int LG_NAME_EQUIP_BOY01_SHOE01 = 20044;
        public const int LG_NAME_EQUIP_BOY01_SHOE02 = 20045;
        public const int LG_NAME_EQUIP_BOY01_SHOE03 = 20046;
        public const int LG_NAME_EQUIP_BOY01_SHOE04 = 20047;
        public const int LG_NAME_EQUIP_BOY01_SHOE05 = 20048;
        public const int LG_NAME_EQUIP_BOY01_SHOE06 = 20049;
        public const int LG_NAME_EQUIP_BOY01_SHOULDERPAD01 = 20050;
        public const int LG_NAME_EQUIP_BOY01_SHOULDERPAD02 = 20051;
        public const int LG_NAME_EQUIP_BOY01_SHOULDERPAD03 = 20052;
        public const int LG_NAME_EQUIP_BOY01_SHOULDERPAD04 = 20053;
        public const int LG_NAME_EQUIP_BOY01_SHOULDERPAD05 = 20054;
        public const int LG_NAME_EQUIP_BOY01_SHOULDERPAD06 = 20055;
        public const int LG_NAME_WEAPON_ARROW01 = 20056;
        public const int LG_NAME_WEAPON_ARROW02 = 20057;
        public const int LG_NAME_WEAPON_BOW01 = 20058;
        public const int LG_NAME_WEAPON_BOW02 = 20059;
        public const int LG_NAME_WEAPON_AXE01 = 20060;
        public const int LG_NAME_WEAPON_HAMMER01 = 20061;
        public const int LG_NAME_WEAPON_SHIELD01 = 20062;
        public const int LG_NAME_WEAPON_SHIELD02 = 20063;
        public const int LG_NAME_WEAPON_SHIELD03 = 20064;
        public const int LG_NAME_WEAPON_SHIELD04 = 20065;
        public const int LG_NAME_WEAPON_SHIELD05 = 20066;
        public const int LG_NAME_WEAPON_SWORD01 = 20067;
        public const int LG_NAME_WEAPON_SWORD02 = 20068;
        public const int LG_NAME_WEAPON_SWORD03 = 20069;
        public const int LG_NAME_WEAPON_SWORD04 = 20070;
        public const int LG_NAME_WEAPON_ASSISTANT_SWORD01 = 20071;
        public const int LG_NAME_WEAPON_ASSISTANT_SWORD02 = 20072;
        public const int LG_NAME_WEAPON_ASSISTANT_SWORD03 = 20073;
        public const int LG_NAME_WEAPON_ASSISTANT_SWORD04 = 20074;
        public const int LG_NAME_WEAPON_WAND01 = 20075;
        public const int LG_NAME_WEAPON_WAND02 = 20076;
        public const int LG_NAME_TALENT_WAR01 = 30000;
        public const int LG_NAME_TALENT_WAR02 = 30001;
        public const int LG_NAME_TALENT_WAR03 = 30002;
        public const int LG_NAME_TALENT_WAR04 = 30003;
        public const int LG_NAME_TALENT_WAR05 = 30004;
        public const int LG_NAME_TALENT_WAR06 = 30005;
        public const int LG_NAME_TALENT_WAR07 = 30006;
        public const int LG_NAME_TALENT_WAR08 = 30007;
        public const int LG_NAME_TALENT_WAR09 = 30008;
        public const int LG_NAME_TALENT_WAR10 = 30009;
        public const int LG_NAME_TALENT_WAR11 = 30010;
        public const int LG_NAME_TALENT_WAR12 = 30011;
        public const int LG_NAME_TALENT_WAR13 = 30012;
        public const int LG_NAME_TALENT_WAR14 = 30013;
        public const int LG_NAME_TALENT_WAR15 = 30014;
        public const int LG_NAME_TALENT_WAR16 = 30015;
        public const int LG_NAME_TALENT_WAR17 = 30016;
        public const int LG_NAME_WARRIOR_SKILL01 = 40000;
        public const int LG_NAME_WARRIOR_SKILL02 = 40001;
        public const int LG_NAME_WARRIOR_SKILL03 = 40002;
        public const int LG_NAME_WARRIOR_SKILL04 = 40003;
        public const int LG_NAME_WARRIOR_SKILL05 = 40004;
        public const int LG_NAME_WARRIOR_SKILL06 = 40005;
        public const int LG_NAME_WARRIOR_SKILL07 = 40006;
        public const int LG_NAME_WARRIOR_SKILL08 = 40007;
        public const int LG_NAME_WARRIOR_SKILL01_DESC_LV01 = 40008;
        public const int LG_NAME_WARRIOR_SKILL01_DESC_LV02 = 40009;
        public const int LG_NAME_WARRIOR_SKILL01_DESC_LV03 = 40010;
        public const int LG_NAME_WARRIOR_SKILL01_DESC_LV04 = 40011;
        public const int LG_NAME_WARRIOR_SKILL01_DESC_LV05 = 40012;
        public const int LG_NAME_HUNTER_SKILL01 = 40013;
        public const int LG_NAME_HUNTER_SKILL02 = 40014;
        public const int LG_NAME_HUNTER_SKILL03 = 40015;
        public const int LG_NAME_HUNTER_SKILL04 = 40016;
        public const int LG_NAME_HUNTER_SKILL05 = 40017;
        public const int LG_NAME_ROBBERS_SKILL01 = 40018;
        public const int LG_NAME_ROBBERS_SKILL02 = 40019;
        public const int LG_NAME_ROBBERS_SKILL03 = 40020;
        public const int LG_NAME_ROBBERS_SKILL04 = 40021;
        public const int LG_NAME_ROBBERS_SKILL05 = 40022;
        public const int LG_NAME_ROBBERS_SKILL06 = 40023;
        public const int LG_NAME_ROBBERS_SKILL07 = 40024;
        public const int LG_NAME_MAGIC_SKILL01 = 40025;
        public const int LG_NAME_MAGIC_SKILL02 = 40026;
        public const int LG_NAME_MAGIC_SKILL03 = 40027;
        public const int LG_NAME_MAGIC_SKILL04 = 40028;
        public const int LG_NAME_MAGIC_SKILL05 = 40029;
        public const int LG_NAME_MAGIC_SKILL06 = 40030;
        public const int LG_NAME_PASTOR_SKILL01 = 40031;
        public const int LG_NAME_PASTOR_SKILL02 = 40032;
        public const int LG_NAME_PASTOR_SKILL03 = 40033;
        public const int LG_NAME_PASTOR_SKILL04 = 40034;
        public const int LG_COMMON_ATTR_STRENGTH = 50000;
        public const int LG_COMMON_ATTR_AGILITY = 50001;
        public const int LG_COMMON_ATTR_WIT = 50002;
        public const int LG_COMMON_ATTR_STAMINA = 50003;
        public const int LG_COMMON_ATTR_SPIRIT = 50004;
        public const int LG_COMMON_ATTR_HITRATE = 50005;
        public const int LG_COMMON_ATTR_DODGERATE = 50006;
        public const int LG_COMMON_ATTR_BLOCKRATE = 50007;
        public const int LG_COMMON_ATTR_LIGHT = 50008;
        public const int LG_COMMON_ATTR_FIRE = 50009;
        public const int LG_COMMON_ATTR_ICE = 50010;
        public const int LG_COMMON_ATTR_DARK = 50011;
        public const int LG_COMMON_ATTR_CRITICALRATE = 50012;
        public const int LG_COMMON_ATTR_CRITICALSTRIKERATE = 50013;
        public const int LG_COMMON_ITEM_LEVEL = 50014;
        public const int LG_COMMON_PROFESSION = 50015;
        public const int LG_COMMON_PLUS = 50016;
        public const int LG_COMMON_PARTTYPE = 50017;
        public const int LG_COMMON_ADD = 50018;
        public const int LG_COMMON_SUB = 50019;
        public const int LG_COMMON_HEAL = 50020;
        public const int LG_COMMON_EXERNAL_DAMAGE = 50021;
        public const int LG_COMMON_CLOSE = 50022;
        public const int LG_COMMON_OPENBAG = 50023;
        public const int LG_COMMON_FREE = 50024;
        public const int LG_COMMON_SLOT_WHITE = 50025;
        public const int LG_COMMON_SLOT_GREEN = 50026;
        public const int LG_COMMON_SLOT_BLUE = 50027;
        public const int LG_COMMON_SLOT_PURPLE = 50028;
        public const int LG_COMMON_SLOT_ORANGE = 50029;
        public const int LG_COMMON_SLOT_RED = 50030;
        public const int LG_COMMON_SLOT_COLORFUL = 50031;
        public const int LG_COMMON_LEVEL = 50032;
        public const int LG_COMMON_WEAPON_ATTACK = 50033;
        public const int LG_COMMON_PART_DEFENSE = 50034;
        public const int LG_NAME_GOLD = 60000;
        public const int LG_NAME_SPAR = 60001;
        public const int LG_NAME_DIAMOND = 60002;
        public const int LG_NAME_BELT = 60003;
        public const int LG_NAME_CLOTH = 60004;
        public const int LG_NAME_CROWN = 60005;
        public const int LG_NAME_FACE = 60006;
        public const int LG_NAME_GLOVE = 60007;
        public const int LG_NAME_HAIR = 60008;
        public const int LG_NAME_HALFHAIR = 60009;
        public const int LG_NAME_HAT = 60010;
        public const int LG_NAME_HELM = 60011;
        public const int LG_NAME_SHOE = 60012;
        public const int LG_NAME_SHOULDER = 60013;
        public const int LG_NAME_WEAPON = 60014;
        public const int LG_NAME_ASSISTANT = 60015;
        public const int LG_NAME_RING = 60016;
        public const int LG_NAME_ORNAMENTS = 60017;
        public const int LG_NAME_WARRIOR = 60018;
        public const int LG_NAME_HUNTER = 60019;
        public const int LG_NAME_ROBBERS = 60020;
        public const int LG_NAME_MAGIC = 60021;
        public const int LG_NAME_PASTOR = 60022;
        public const int LG_NAME_LEVEL_ELITE = 60023;
        public const int LG_NAME_LEVEL_BOSS = 60024;
        public const int LG_NAME_HEALSCROLL = 60025;
        public const int LG_NAME_MAGICSCROLL = 60026;
        public const int LG_NAME_DEFENSESCROLL = 60027;
        public const int LG_NAME_SPEEDSCROLL = 60028;
        public const int LG_NAME_ATTACKSCROLL = 60029;
        public const int LG_NAME_TARGETSCROLL = 60030;
        public const int LG_NAME_NOSKILLSCROLL = 60031;
        public const int LG_NAME_HPSCROLL = 60032;
        public const int LG_NAME_MPSCROLL = 60033;
        public const int LG_NAME_GOLDEN_SHIELD = 60034;
        public const int LG_NAME_PUPETSCROLL = 60035;
        public const int LG_VICE_ATTR = 70000;
        public const int LG_VICE_HITRATE = 70001;
        public const int LG_VICE_DODGE = 70002;
        public const int LG_VICE_BLOCKRATE = 70003;
        public const int LG_VICE_CRITICAL = 70004;
        public const int LG_VICE_STRIKERATE = 70005;
        public const int LG_VICE_LIGHT = 70006;
        public const int LG_VICE_FIRE = 70007;
        public const int LG_VICE_ICE = 70008;
        public const int LG_VICE_DARK = 70009;
        public const int LG_ENTRY_GROUP_1 = 80000;
        public const int LG_ENTRY_GROUP_2 = 80001;
        public const int LG_ENTRY_GROUP_3_1 = 80002;
        public const int LG_ENTRY_GROUP_3_2 = 80003;
        public const int LG_ENTRY_GROUP_3_3 = 80004;
        public const int LG_ENTRY_GROUP_3_4 = 80005;
        public const int LG_ENTRY_GROUP_3_5 = 80006;
        public const int LG_ENTRY_GROUP_3_6 = 80007;
        public const int LG_ENTRY_GROUP_3_7 = 80008;
        public const int LG_ENTRY_GROUP_4 = 80009;
        public const int LG_ENTRY_GROUP_5_1 = 80010;
        public const int LG_ENTRY_GROUP_5_2 = 80011;
        public const int LG_ENTRY_GROUP_5_3 = 80012;
        public const int LG_ENTRY_GROUP_5_4 = 80013;
        public const int LG_ENTRY_GROUP_5_5 = 80014;
        public const int LG_ENTRY_GROUP_5_6 = 80015;
        public const int LG_ENTRY_GROUP_5_7 = 80016;
        public const int LG_ENTRY_GROUP_6_1 = 80017;
        public const int LG_ENTRY_GROUP_6_2 = 80018;
        public const int LG_ENTRY_GROUP_6_3 = 80019;
        public const int LG_ENTRY_GROUP_6_4 = 80020;
        public const int LG_ENTRY_GROUP_6_5 = 80021;
        public const int LG_ENTRY_GROUP_6_6 = 80022;
        public const int LG_ENTRY_GROUP_6_7 = 80023;
        public const int LG_ENTRY_GROUP_7 = 80024;
        public const int LG_ENTRY_GROUP_8 = 80025;
        public const int LG_ENTRY_GROUP_9 = 80026;
        public const int LG_ENTRY_GROUP_10 = 80027;
        public const int LG_ENTRY_GROUP_11 = 80028;
        public const int LG_ENTRY_GROUP_12 = 80029;
        public const int LG_ENTRY_GROUP_13 = 80030;
        public const int LG_ENTRY_GROUP_14 = 80031;
        public const int LG_ENTRY_GROUP_15 = 80032;
        public const int LG_ENTRY_GROUP_16 = 80033;
        public const int LG_ENTRY_GROUP_17 = 80034;
        public const int LG_ENTRY_GROUP_18 = 80035;
        public const int LG_ENTRY_GROUP_19 = 80036;
        public const int LG_ENTRY_GROUP_20 = 80037;
        public const int LG_ENTRY_GROUP_21 = 80038;
        public const int LG_ENTRY_GROUP_22 = 80039;
        public const int LG_ENTRY_GROUP_23 = 80040;
        public const int LG_ENTRY_GROUP_24 = 80041;
        public const int LG_ENTRY_GROUP_25 = 80042;
        public const int LG_ENTRY_GROUP_26 = 80043;
        public const int LG_ENTRY_GROUP_27 = 80044;
        public const int LG_ENTRY_GROUP_28 = 80045;
        public const int LG_ENTRY_GROUP_29 = 80046;
        public const int LG_ENTRY_GROUP_30 = 80047;
        public const int LG_ENTRY_GROUP_31 = 80048;
        public const int LG_ENTRY_GROUP_32 = 80049;
        public const int LG_ENTRY_GROUP_33 = 80050;
        public const int LG_ENTRY_GROUP_34 = 80051;
        public const int LG_NAME_WARBAND_BANDWAGON = 61001;
        public const int LG_NAME_WARBAND_BERSERKER = 61002;
        public const int LG_NAME_WARBAND_DRAKE = 61003;
        public const int LG_NAME_WARBAND_GRUNT = 61004;
        public const int LG_NAME_WARBAND_HEAD_HUNTER = 61005;
        public const int LG_NAME_WARBAND_HOG_RIDER = 61006;
        public const int LG_NAME_WARBAND_MINION = 61007;
        public const int LG_NAME_WARBAND_WARLOCK = 61008;
        public const int LG_NAME_WARBAND_DRAKE_HATCHLING = 61009;
        public const int LG_NAME_WARBAND_DRAKE_ADULT = 61010;
        public const int LG_NAME_WARBAND_DRAKE_ANCIENT = 61011;
        public const int LG_NAME_WARRIOR_INTERVENE = 49003;
        public const int LG_NAME_MONSTER_WOLF = 61012;
        public const int LG_NAME_MONSTER_BEAR = 61013;
        public const int LG_NAME_MONSTER_BOAR = 61014;
        public const int LG_NAME_MONSTER_STAG = 61015;
        public const int LG_NAME_MONSTER_FOX = 61016;
        public const int LG_NAME_MONSTER_TIGER = 61017;
        public const int LG_NAME_MONSTER_LION = 61018;
        public const int LG_NAME_MONSTER_HYENA = 61019;
        public const int LG_NAME_MONSTER_GORILLA = 61020;
        public const int LG_NAME_MONSTER_RAM = 61021;
        public const int LG_NAME_MONSTER_SPIDER = 61022;
        public const int LG_NAME_MONSTER_SCORPION = 61023;
        public const int LG_NAME_MONSTER_BEETLE = 61024;
        public const int LG_NAME_MONSTER_WASP = 61025;
        public const int LG_NAME_MONSTER_CRAB = 61026;
        public const int LG_NAME_MONSTER_BAT = 61027;
        public const int LG_NAME_MONSTER_OWL = 61028;
        public const int LG_NAME_MONSTER_VULTURE = 61029;
        public const int LG_NAME_MONSTER_CROCOLISK = 61030;
        public const int LG_NAME_MONSTER_TURTLE = 61031;
        public const int LG_NAME_MONSTER_RAPTOR = 61032;
        public const int LG_NAME_MONSTER_BASILISK = 61033;
        public const int LG_NAME_MONSTER_HYDRA = 61034;
        public const int LG_NAME_MONSTER_WIND_SERPENT = 61035;
        public const int LG_NAME_MONSTER_HARPY = 61036;
        public const int LG_NAME_MONSTER_KOBOLD = 61037;
        public const int LG_NAME_MONSTER_GNOLL = 61038;
        public const int LG_NAME_MONSTER_OGRE = 61039;
        public const int LG_NAME_MONSTER_GRANITE = 61040;
        public const int LG_NAME_MONSTER_EMBER = 61041;
        /// <summary>
        /// config LegacyLanguageConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, LegacyLanguage> legacyLanguageConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static LegacyLanguage propLegacyLanguageById(int nId)
        {
            LegacyLanguage data;
            if (!legacyLanguageConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(LegacyLanguage).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}