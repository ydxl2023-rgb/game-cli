using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class CommonText
    {
        /// <summary>
        /// 别名ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// 数字ID
        /// </summary>
        [JsonProperty]
        public int NumID { get; private set; }

        /// <summary>
        /// 文本内容
        /// </summary>
        [JsonProperty]
        public string Context { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (CommonText exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class CommonTextConfig : Config<CommonText>
    {
    }

    /// <summary>
    /// export excel CommonText data
    /// </summary>
    public sealed partial class Excel
    {
        public const int ERR_DODGE = 101;
        public const int ERR_BLOCK = 102;
        public const int ERR_NOHIT = 103;
        public const int LOGIN_RECENT_SERVER = 1001;
        public const int LOGIN_RECOMMENDED_SERVER = 1002;
        public const int LOGIN_SERVER_RANGE = 1003;
        public const int LOGIN_LOCAL_SERVER_NAME = 1004;
        public const int LOGIN_SERVER_NORMAL = 1005;
        public const int LOGIN_SERVER_BUSY = 1006;
        public const int LOGIN_SERVER_MAINTENANCE = 1007;
        public const int LOGIN_AUTH_PENDING = 1008;
        public const int LOGIN_FEATURE_PENDING = 1009;
        public const int LOGIN_PREVIEW = 1010;
        public const int LOGIN_NOTICE_PENDING = 1011;
        public const int LOGIN_HOME_LOADING = 1012;
        public const int LOGIN_HOME_FAILED = 1013;
        public const int LOGIN_CONNECTING = 1014;
        public const int LOGIN_AUTHENTICATING = 1015;
        public const int LOGIN_AUTH_FAILED = 1016;
        public const int HOME_TASK_GO = 1017;
        public const int HOME_TASK_RECEIVE = 1018;
        public const int HOME_PLAYER_ID = 1019;
        public const int SKILL_LEVEL = 1020;
        public const int SKILL_LEARNED = 1021;
        public const int SKILL_LEARN_SUCCESS = 1022;
        public const int SKILL_LEARN_FAILED = 1023;
        public const int SKILL_NAME_LEVEL = 1024;
        public const int SKILL_SHORTCUT_EMPTY = 1025;
        public const int SKILL_CAST_ACCEPTED = 1026;
        public const int SKILL_CAST_NOT_LEARNED = 1027;
        public const int SKILL_CAST_COOLDOWN = 1028;
        public const int SKILL_CAST_NO_TARGET = 1029;
        public const int SKILL_CAST_UNAVAILABLE = 1030;
        public const int HOME_WORLD_TIME = 1031;
        public const int HOME_SEASON_SPRING = 1032;
        public const int HOME_SEASON_SUMMER = 1033;
        public const int HOME_SEASON_AUTUMN = 1034;
        public const int HOME_SEASON_WINTER = 1035;
        public const int HOME_PHASE_DAY = 1036;
        public const int HOME_PHASE_DUSK = 1037;
        public const int HOME_PHASE_NIGHT = 1038;
        public const int FIRE_SWITCH_STAFF = 70101;
        public const int FIRE_CAST = 70102;
        public const int FIRE_INSTRUCTION = 70103;
        public const int SKILL_CAST_CONDITION = 70104;
        public const int ITEM_CALM_FLOWER = 77001;
        public const int ITEM_MINOR_POTION = 77101;
        public const int ITEM_TASTY_FISH = 77011;
        public const int ITEM_FRIED_FISH = 77111;
        public const int TALENT_POINTS = 78001;
        public const int TALENT_NONE = 78002;
        public const int TALENT_FULL = 78003;
        public const int TALENT_LOCKED = 78004;
        public const int TALENT_LACK = 78005;
        public const int TALENT_RETRY = 78006;
        public const int TALENT_CLEAR = 78007;
        public const int TALENT_OK = 78008;
        public const int TALENT_BACK = 78009;
        public const int TALENT_EMPTY = 78010;
        public const int TALENT_REQUIRE = 78011;
        /// <summary>
        /// config CommonTextConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, CommonText> commonTextConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static CommonText propCommonTextById(int nId)
        {
            CommonText data;
            if (!commonTextConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(CommonText).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}