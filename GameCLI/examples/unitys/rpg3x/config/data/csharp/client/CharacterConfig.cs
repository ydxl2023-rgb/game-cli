using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class Character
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
        /// Name
        /// </summary>
        [JsonProperty]
        public int Name { get; private set; }

        /// <summary>
        /// Attr
        /// </summary>
        [JsonProperty]
        public int Attr { get; private set; }

        /// <summary>
        /// AttrFactor
        /// </summary>
        [JsonProperty]
        public int AttrFactor { get; private set; }

        /// <summary>
        /// Type
        /// </summary>
        [JsonProperty]
        public int Type { get; private set; }

        /// <summary>
        /// ProfessionType
        /// </summary>
        [JsonProperty]
        public int ProfessionType { get; private set; }

        /// <summary>
        /// AI
        /// </summary>
        [JsonProperty]
        public string AI { get; private set; }

        /// <summary>
        /// Scale
        /// </summary>
        [JsonProperty]
        public double Scale { get; private set; }

        /// <summary>
        /// Skeleton
        /// </summary>
        [JsonProperty]
        public string Skeleton { get; private set; }

        /// <summary>
        /// OverrideController
        /// </summary>
        [JsonProperty]
        public string OverrideController { get; private set; }

        /// <summary>
        /// Equips
        /// </summary>
        [JsonProperty]
        public List<int> Equips { get; private set; }

        /// <summary>
        /// Talents (JSON)
        /// </summary>
        [JsonProperty]
        public string Talents { get; private set; }

        /// <summary>
        /// TalentLinks (JSON)
        /// </summary>
        [JsonProperty]
        public string TalentLinks { get; private set; }

        /// <summary>
        /// Skills
        /// </summary>
        [JsonProperty]
        public List<int> Skills { get; private set; }

        /// <summary>
        /// SkillList
        /// </summary>
        [JsonProperty]
        public List<int> SkillList { get; private set; }

        /// <summary>
        /// Healthbar
        /// </summary>
        [JsonProperty]
        public string Healthbar { get; private set; }

        /// <summary>
        /// Shadow
        /// </summary>
        [JsonProperty]
        public string Shadow { get; private set; }

        /// <summary>
        /// Dissolve
        /// </summary>
        [JsonProperty]
        public string Dissolve { get; private set; }

        /// <summary>
        /// HeadUrl
        /// </summary>
        [JsonProperty]
        public string HeadUrl { get; private set; }

        /// <summary>
        /// MissingFields
        /// </summary>
        [JsonProperty]
        public string MissingFields { get; private set; }

        /// <summary>
        /// 掉落组ID（0无掉落）
        /// </summary>
        [JsonProperty]
        public int DropId { get; private set; }

        /// <summary>
        /// Body radius (Unity units)
        /// </summary>
        [JsonProperty]
        public double BodyRadius { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (Character exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class CharacterConfig : Config<Character>
    {
    }

    /// <summary>
    /// export excel Character data
    /// </summary>
    public sealed partial class Excel
    {
        public const int CHAR_WARRIOR = 10001;
        public const int CHAR_MAGIC = 10002;
        public const int CHAR_PASTOR = 10003;
        public const int CHAR_ROBBERS = 10004;
        public const int CHAR_HUNTER = 10005;
        public const int CHAR_MONSTER_WARRIOR01 = 21001;
        public const int CHAR_MONSTER_MAGIC01 = 22001;
        public const int CHAR_MONSTER_PASTOR01 = 23001;
        public const int CHAR_MONSTER_ROBBERS01 = 24001;
        public const int CHAR_MONSTER_HUNTER01 = 25001;
        public const int CHAR_BOSS_CACTUSNAILS01 = 26001;
        public const int CHAR_MONSTER_FLYING_GOLEM = 27001;
        public const int CHAR_MONSTER_MONSTER0601 = 28001;
        public const int CHAR_MONSTER_MONSTER0602 = 28002;
        public const int CHAR_MONSTER_MONSTER0603 = 28003;
        public const int CHAR_MONSTER_MONSTER0604 = 28004;
        public const int CHAR_MONSTER_MONSTER0605 = 28005;
        public const int CHAR_MONSTER_MONSTER0606 = 28006;
        public const int CHAR_MONSTER_MONSTER0607 = 28007;
        public const int CHAR_MONSTER_MONSTER0608 = 28008;
        public const int CHAR_MONSTER_MONSTER0801 = 28009;
        public const int CHAR_MONSTER_MONSTER0802 = 28010;
        public const int CHAR_MONSTER_MONSTER0803 = 28011;
        public const int CHAR_MONSTER_MONSTER0804 = 28012;
        public const int CHAR_BOSS_CACTUSBOSSY01 = 30001;
        public const int CHAR_BOSS_MONSTER0801 = 30101;
        public const int CHAR_BOSS_MONSTER0802 = 30102;
        public const int CHAR_BOSS_MONSTER0803 = 30103;
        public const int CHAR_BOSS_MONSTER0804 = 30104;
        public const int INTERACTIVE_FIRERAIN01 = 40001;
        public const int CHAR_PET_FLYING_GOLEM = 50001;
        public const int CHAR_MONSTER_WARBAND_BANDWAGON = 28013;
        public const int CHAR_MONSTER_WARBAND_BERSERKER = 28014;
        public const int CHAR_MONSTER_WARBAND_DRAKE = 28015;
        public const int CHAR_MONSTER_WARBAND_GRUNT = 28016;
        public const int CHAR_MONSTER_WARBAND_HEAD_HUNTER = 28017;
        public const int CHAR_MONSTER_WARBAND_HOG_RIDER = 28018;
        public const int CHAR_MONSTER_WARBAND_MINION = 28019;
        public const int CHAR_MONSTER_WARBAND_WARLOCK = 28020;
        public const int CHAR_MONSTER_WARBAND_DRAKE_HATCHLING = 28021;
        public const int CHAR_MONSTER_WARBAND_DRAKE_ADULT = 28022;
        public const int CHAR_MONSTER_WARBAND_DRAKE_ANCIENT = 28023;
        public const int CHAR_SPEC_10101 = 10101;
        public const int CHAR_SPEC_10102 = 10102;
        public const int CHAR_SPEC_10103 = 10103;
        public const int CHAR_SPEC_10104 = 10104;
        public const int CHAR_SPEC_10106 = 10106;
        public const int CHAR_SPEC_10108 = 10108;
        public const int CHAR_SPEC_10109 = 10109;
        public const int CHAR_SPEC_10110 = 10110;
        public const int CHAR_SPEC_10111 = 10111;
        public const int CHAR_SPEC_10112 = 10112;
        public const int CHAR_SPEC_10113 = 10113;
        public const int CHAR_SPEC_10114 = 10114;
        public const int CHAR_SPEC_10115 = 10115;
        public const int CHAR_SPEC_10116 = 10116;
        public const int CHAR_SPEC_10117 = 10117;
        public const int CHAR_SPEC_10118 = 10118;
        public const int CHAR_SPEC_10119 = 10119;
        public const int CHAR_SPEC_10120 = 10120;
        public const int CHAR_SPEC_10121 = 10121;
        public const int CHAR_MONSTER_WOLF = 28024;
        public const int CHAR_MONSTER_BEAR = 28025;
        public const int CHAR_MONSTER_BOAR = 28026;
        public const int CHAR_MONSTER_STAG = 28027;
        public const int CHAR_MONSTER_FOX = 28028;
        public const int CHAR_MONSTER_TIGER = 28029;
        public const int CHAR_MONSTER_LION = 28030;
        public const int CHAR_MONSTER_HYENA = 28031;
        public const int CHAR_MONSTER_GORILLA = 28032;
        public const int CHAR_MONSTER_RAM = 28033;
        public const int CHAR_MONSTER_SPIDER = 28034;
        public const int CHAR_MONSTER_SCORPION = 28035;
        public const int CHAR_MONSTER_BEETLE = 28036;
        public const int CHAR_MONSTER_WASP = 28037;
        public const int CHAR_MONSTER_CRAB = 28038;
        public const int CHAR_MONSTER_BAT = 28039;
        public const int CHAR_MONSTER_OWL = 28040;
        public const int CHAR_MONSTER_VULTURE = 28041;
        public const int CHAR_MONSTER_CROCOLISK = 28042;
        public const int CHAR_MONSTER_TURTLE = 28043;
        public const int CHAR_MONSTER_RAPTOR = 28044;
        public const int CHAR_MONSTER_BASILISK = 28045;
        public const int CHAR_MONSTER_HYDRA = 28046;
        public const int CHAR_MONSTER_WIND_SERPENT = 28047;
        public const int CHAR_MONSTER_HARPY = 28048;
        public const int CHAR_MONSTER_KOBOLD = 28049;
        public const int CHAR_MONSTER_GNOLL = 28050;
        public const int CHAR_MONSTER_OGRE = 28051;
        public const int CHAR_MONSTER_GRANITE = 28052;
        public const int CHAR_MONSTER_EMBER = 28053;
        /// <summary>
        /// config CharacterConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Character> characterConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static Character propCharacterById(int nId)
        {
            Character data;
            if (!characterConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(Character).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}