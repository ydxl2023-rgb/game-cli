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
        public const int BOOK_SKILL = 79000;
        public const int BOOK_TALENT = 79001;
        public const int BOOK_KNOWN = 79002;
        public const int BOOK_HERO = 79003;
        public const int BOOK_CD = 79004;
        public const int BOOK_RANGE = 79005;
        public const int BOOK_SELF = 79006;
        public const int BOOK_LEARNED = 79007;
        public const int BOOK_AVAILABLE = 79008;
        public const int BOOK_STUDY = 79009;
        public const int BOOK_LEVEL = 79010;
        public const int BOOK_STAFF = 79011;
        public const int BOOK_FREE = 79012;
        public const int BOOK_POINTS = 79013;
        public const int BOOK_RESET = 79014;
        public const int BOOK_LEARN = 79015;
        public const int BOOK_UP = 79016;
        public const int BOOK_FULL = 79017;
        public const int BOOK_PRE = 79018;
        public const int BOOK_NEED = 79019;
        public const int BOOK_COST = 79020;
        public const int BOOK_NEXT = 79021;
        public const int BOOK_NOW = 79022;
        public const int BOOK_CONFIRM = 79023;
        public const int BOOK_CANCEL = 79024;
        public const int BOOK_LOCKED = 79025;
        public const int BOOK_LIMIT = 79026;
        public const int BOOK_REFUND = 79027;
        public const int BOOK_CLASS_0 = 79100;
        public const int BOOK_BRANCH_0_0 = 79110;
        public const int BOOK_NODE_20001 = 80000;
        public const int BOOK_NODE_20002 = 80001;
        public const int BOOK_NODE_20003 = 80002;
        public const int BOOK_NODE_20004 = 80003;
        public const int BOOK_NODE_20005 = 80004;
        public const int BOOK_NODE_20006 = 80005;
        public const int BOOK_NODE_20007 = 80006;
        public const int BOOK_NODE_20008 = 80007;
        public const int BOOK_NODE_20009 = 80008;
        public const int BOOK_NODE_20010 = 80009;
        public const int BOOK_NODE_20011 = 80010;
        public const int BOOK_NODE_20012 = 80011;
        public const int BOOK_NODE_20013 = 80012;
        public const int BOOK_NODE_20014 = 80013;
        public const int BOOK_NODE_20015 = 80014;
        public const int BOOK_BRANCH_0_1 = 79111;
        public const int BOOK_NODE_20101 = 80015;
        public const int BOOK_NODE_20102 = 80016;
        public const int BOOK_NODE_20103 = 80017;
        public const int BOOK_NODE_20104 = 80018;
        public const int BOOK_NODE_20105 = 80019;
        public const int BOOK_NODE_20106 = 80020;
        public const int BOOK_NODE_20107 = 80021;
        public const int BOOK_NODE_20108 = 80022;
        public const int BOOK_NODE_20109 = 80023;
        public const int BOOK_NODE_20110 = 80024;
        public const int BOOK_NODE_20111 = 80025;
        public const int BOOK_NODE_20112 = 80026;
        public const int BOOK_NODE_20113 = 80027;
        public const int BOOK_NODE_20114 = 80028;
        public const int BOOK_NODE_20115 = 80029;
        public const int BOOK_BRANCH_0_2 = 79112;
        public const int BOOK_NODE_20201 = 80030;
        public const int BOOK_NODE_20202 = 80031;
        public const int BOOK_NODE_20203 = 80032;
        public const int BOOK_NODE_20204 = 80033;
        public const int BOOK_NODE_20205 = 80034;
        public const int BOOK_NODE_20206 = 80035;
        public const int BOOK_NODE_20207 = 80036;
        public const int BOOK_NODE_20208 = 80037;
        public const int BOOK_NODE_20209 = 80038;
        public const int BOOK_NODE_20210 = 80039;
        public const int BOOK_NODE_20211 = 80040;
        public const int BOOK_NODE_20212 = 80041;
        public const int BOOK_NODE_20213 = 80042;
        public const int BOOK_NODE_20214 = 80043;
        public const int BOOK_NODE_20215 = 80044;
        public const int BOOK_CLASS_1 = 79101;
        public const int BOOK_BRANCH_1_0 = 79113;
        public const int BOOK_NODE_21001 = 80045;
        public const int BOOK_NODE_21002 = 80046;
        public const int BOOK_NODE_21003 = 80047;
        public const int BOOK_NODE_21004 = 80048;
        public const int BOOK_NODE_21005 = 80049;
        public const int BOOK_NODE_21006 = 80050;
        public const int BOOK_NODE_21007 = 80051;
        public const int BOOK_NODE_21008 = 80052;
        public const int BOOK_NODE_21009 = 80053;
        public const int BOOK_NODE_21010 = 80054;
        public const int BOOK_NODE_21011 = 80055;
        public const int BOOK_NODE_21012 = 80056;
        public const int BOOK_NODE_21013 = 80057;
        public const int BOOK_NODE_21014 = 80058;
        public const int BOOK_NODE_21015 = 80059;
        public const int BOOK_BRANCH_1_1 = 79114;
        public const int BOOK_NODE_21101 = 80060;
        public const int BOOK_NODE_21102 = 80061;
        public const int BOOK_NODE_21103 = 80062;
        public const int BOOK_NODE_21104 = 80063;
        public const int BOOK_NODE_21105 = 80064;
        public const int BOOK_NODE_21106 = 80065;
        public const int BOOK_NODE_21107 = 80066;
        public const int BOOK_NODE_21108 = 80067;
        public const int BOOK_NODE_21109 = 80068;
        public const int BOOK_NODE_21110 = 80069;
        public const int BOOK_NODE_21111 = 80070;
        public const int BOOK_NODE_21112 = 80071;
        public const int BOOK_NODE_21113 = 80072;
        public const int BOOK_NODE_21114 = 80073;
        public const int BOOK_NODE_21115 = 80074;
        public const int BOOK_BRANCH_1_2 = 79115;
        public const int BOOK_NODE_21201 = 80075;
        public const int BOOK_NODE_21202 = 80076;
        public const int BOOK_NODE_21203 = 80077;
        public const int BOOK_NODE_21204 = 80078;
        public const int BOOK_NODE_21205 = 80079;
        public const int BOOK_NODE_21206 = 80080;
        public const int BOOK_NODE_21207 = 80081;
        public const int BOOK_NODE_21208 = 80082;
        public const int BOOK_NODE_21209 = 80083;
        public const int BOOK_NODE_21210 = 80084;
        public const int BOOK_NODE_21211 = 80085;
        public const int BOOK_NODE_21212 = 80086;
        public const int BOOK_NODE_21213 = 80087;
        public const int BOOK_NODE_21214 = 80088;
        public const int BOOK_NODE_21215 = 80089;
        public const int BOOK_CLASS_2 = 79102;
        public const int BOOK_BRANCH_2_0 = 79116;
        public const int BOOK_NODE_22001 = 80090;
        public const int BOOK_NODE_22002 = 80091;
        public const int BOOK_NODE_22003 = 80092;
        public const int BOOK_NODE_22004 = 80093;
        public const int BOOK_NODE_22005 = 80094;
        public const int BOOK_NODE_22006 = 80095;
        public const int BOOK_NODE_22007 = 80096;
        public const int BOOK_NODE_22008 = 80097;
        public const int BOOK_NODE_22009 = 80098;
        public const int BOOK_NODE_22010 = 80099;
        public const int BOOK_NODE_22011 = 80100;
        public const int BOOK_NODE_22012 = 80101;
        public const int BOOK_NODE_22013 = 80102;
        public const int BOOK_NODE_22014 = 80103;
        public const int BOOK_NODE_22015 = 80104;
        public const int BOOK_BRANCH_2_1 = 79117;
        public const int BOOK_NODE_22101 = 80105;
        public const int BOOK_NODE_22102 = 80106;
        public const int BOOK_NODE_22103 = 80107;
        public const int BOOK_NODE_22104 = 80108;
        public const int BOOK_NODE_22105 = 80109;
        public const int BOOK_NODE_22106 = 80110;
        public const int BOOK_NODE_22107 = 80111;
        public const int BOOK_NODE_22108 = 80112;
        public const int BOOK_NODE_22109 = 80113;
        public const int BOOK_NODE_22110 = 80114;
        public const int BOOK_NODE_22111 = 80115;
        public const int BOOK_NODE_22112 = 80116;
        public const int BOOK_NODE_22113 = 80117;
        public const int BOOK_NODE_22114 = 80118;
        public const int BOOK_NODE_22115 = 80119;
        public const int BOOK_BRANCH_2_2 = 79118;
        public const int BOOK_NODE_22201 = 80120;
        public const int BOOK_NODE_22202 = 80121;
        public const int BOOK_NODE_22203 = 80122;
        public const int BOOK_NODE_22204 = 80123;
        public const int BOOK_NODE_22205 = 80124;
        public const int BOOK_NODE_22206 = 80125;
        public const int BOOK_NODE_22207 = 80126;
        public const int BOOK_NODE_22208 = 80127;
        public const int BOOK_NODE_22209 = 80128;
        public const int BOOK_NODE_22210 = 80129;
        public const int BOOK_NODE_22211 = 80130;
        public const int BOOK_NODE_22212 = 80131;
        public const int BOOK_NODE_22213 = 80132;
        public const int BOOK_NODE_22214 = 80133;
        public const int BOOK_NODE_22215 = 80134;
        public const int BOOK_CLASS_3 = 79103;
        public const int BOOK_BRANCH_3_0 = 79119;
        public const int BOOK_NODE_23001 = 80135;
        public const int BOOK_NODE_23002 = 80136;
        public const int BOOK_NODE_23003 = 80137;
        public const int BOOK_NODE_23004 = 80138;
        public const int BOOK_NODE_23005 = 80139;
        public const int BOOK_NODE_23006 = 80140;
        public const int BOOK_NODE_23007 = 80141;
        public const int BOOK_NODE_23008 = 80142;
        public const int BOOK_NODE_23009 = 80143;
        public const int BOOK_NODE_23010 = 80144;
        public const int BOOK_NODE_23011 = 80145;
        public const int BOOK_NODE_23012 = 80146;
        public const int BOOK_NODE_23013 = 80147;
        public const int BOOK_NODE_23014 = 80148;
        public const int BOOK_NODE_23015 = 80149;
        public const int BOOK_BRANCH_3_1 = 79120;
        public const int BOOK_NODE_23101 = 80150;
        public const int BOOK_NODE_23102 = 80151;
        public const int BOOK_NODE_23103 = 80152;
        public const int BOOK_NODE_23104 = 80153;
        public const int BOOK_NODE_23105 = 80154;
        public const int BOOK_NODE_23106 = 80155;
        public const int BOOK_NODE_23107 = 80156;
        public const int BOOK_NODE_23108 = 80157;
        public const int BOOK_NODE_23109 = 80158;
        public const int BOOK_NODE_23110 = 80159;
        public const int BOOK_NODE_23111 = 80160;
        public const int BOOK_NODE_23112 = 80161;
        public const int BOOK_NODE_23113 = 80162;
        public const int BOOK_NODE_23114 = 80163;
        public const int BOOK_NODE_23115 = 80164;
        public const int BOOK_BRANCH_3_2 = 79121;
        public const int BOOK_NODE_23201 = 80165;
        public const int BOOK_NODE_23202 = 80166;
        public const int BOOK_NODE_23203 = 80167;
        public const int BOOK_NODE_23204 = 80168;
        public const int BOOK_NODE_23205 = 80169;
        public const int BOOK_NODE_23206 = 80170;
        public const int BOOK_NODE_23207 = 80171;
        public const int BOOK_NODE_23208 = 80172;
        public const int BOOK_NODE_23209 = 80173;
        public const int BOOK_NODE_23210 = 80174;
        public const int BOOK_NODE_23211 = 80175;
        public const int BOOK_NODE_23212 = 80176;
        public const int BOOK_NODE_23213 = 80177;
        public const int BOOK_NODE_23214 = 80178;
        public const int BOOK_NODE_23215 = 80179;
        public const int BOOK_CLASS_4 = 79104;
        public const int BOOK_BRANCH_4_0 = 79122;
        public const int BOOK_NODE_24001 = 80180;
        public const int BOOK_NODE_24002 = 80181;
        public const int BOOK_NODE_24003 = 80182;
        public const int BOOK_NODE_24004 = 80183;
        public const int BOOK_NODE_24005 = 80184;
        public const int BOOK_NODE_24006 = 80185;
        public const int BOOK_NODE_24007 = 80186;
        public const int BOOK_NODE_24008 = 80187;
        public const int BOOK_NODE_24009 = 80188;
        public const int BOOK_NODE_24010 = 80189;
        public const int BOOK_NODE_24011 = 80190;
        public const int BOOK_NODE_24012 = 80191;
        public const int BOOK_NODE_24013 = 80192;
        public const int BOOK_NODE_24014 = 80193;
        public const int BOOK_NODE_24015 = 80194;
        public const int BOOK_BRANCH_4_1 = 79123;
        public const int BOOK_NODE_24101 = 80195;
        public const int BOOK_NODE_24102 = 80196;
        public const int BOOK_NODE_24103 = 80197;
        public const int BOOK_NODE_24104 = 80198;
        public const int BOOK_NODE_24105 = 80199;
        public const int BOOK_NODE_24106 = 80200;
        public const int BOOK_NODE_24107 = 80201;
        public const int BOOK_NODE_24108 = 80202;
        public const int BOOK_NODE_24109 = 80203;
        public const int BOOK_NODE_24110 = 80204;
        public const int BOOK_NODE_24111 = 80205;
        public const int BOOK_NODE_24112 = 80206;
        public const int BOOK_NODE_24113 = 80207;
        public const int BOOK_NODE_24114 = 80208;
        public const int BOOK_NODE_24115 = 80209;
        public const int BOOK_BRANCH_4_2 = 79124;
        public const int BOOK_NODE_24201 = 80210;
        public const int BOOK_NODE_24202 = 80211;
        public const int BOOK_NODE_24203 = 80212;
        public const int BOOK_NODE_24204 = 80213;
        public const int BOOK_NODE_24205 = 80214;
        public const int BOOK_NODE_24206 = 80215;
        public const int BOOK_NODE_24207 = 80216;
        public const int BOOK_NODE_24208 = 80217;
        public const int BOOK_NODE_24209 = 80218;
        public const int BOOK_NODE_24210 = 80219;
        public const int BOOK_NODE_24211 = 80220;
        public const int BOOK_NODE_24212 = 80221;
        public const int BOOK_NODE_24213 = 80222;
        public const int BOOK_NODE_24214 = 80223;
        public const int BOOK_NODE_24215 = 80224;
        public const int RESOURCE_WOOD = 70002;
        public const int RESOURCE_DIAMOND = 70008;
        public const int HOME_CHIEF = 80300;
        public const int HOME_CHIEF_FORMATION = 80301;
        public const int HOME_HERO_DEPLOY = 80302;
        public const int HOME_TEAM_REVIVED = 80303;
        public const int HOME_TEAM_NO_DEAD = 80304;
        public const int GUARD_NODE_25001 = 85001;
        public const int GUARD_NODE_25002 = 85002;
        public const int GUARD_NODE_25003 = 85003;
        public const int GUARD_NODE_25004 = 85004;
        public const int GUARD_NODE_25005 = 85005;
        public const int GUARD_NODE_25006 = 85006;
        public const int GUARD_NODE_25007 = 85007;
        public const int GUARD_NODE_25008 = 85008;
        public const int GUARD_NODE_25009 = 85009;
        public const int GUARD_NODE_25010 = 85010;
        public const int GUARD_NODE_25011 = 85011;
        public const int GUARD_NODE_25012 = 85012;
        public const int GUARD_NODE_25013 = 85013;
        public const int GUARD_NODE_25014 = 85014;
        public const int GUARD_NODE_25015 = 85015;
        public const int GUARD_NODE_25016 = 85016;
        public const int GUARD_NODE_25017 = 85017;
        public const int GUARD_NODE_25018 = 85018;
        public const int GUARD_NODE_25019 = 85019;
        public const int GUARD_NODE_25020 = 85020;
        public const int GUARD_TITLE = 85000;
        public const int GUARD_POINTS = 85021;
        public const int GUARD_RECOMMEND = 85022;
        public const int GUARD_BACK = 85023;
        public const int GUARD_MANUAL = 85024;
        public const int GUARD_TIP = 85025;
        public const int GUARD_DONE = 85026;
        public const int GUARD_PLAN = 85027;
        public const int GUARD_GUIDE = 85028;
        public const int ROGUE_TITLE = 86000;
        public const int ROGUE_NODE_26001 = 86001;
        public const int ROGUE_NODE_26002 = 86002;
        public const int ROGUE_NODE_26003 = 86003;
        public const int ROGUE_NODE_26004 = 86004;
        public const int ROGUE_NODE_26005 = 86005;
        public const int ROGUE_NODE_26006 = 86006;
        public const int ROGUE_NODE_26007 = 86007;
        public const int ROGUE_NODE_26008 = 86008;
        public const int ROGUE_NODE_26009 = 86009;
        public const int ROGUE_NODE_26010 = 86010;
        public const int ROGUE_NODE_26011 = 86011;
        public const int ROGUE_NODE_26012 = 86012;
        public const int ROGUE_NODE_26013 = 86013;
        public const int ROGUE_NODE_26014 = 86014;
        public const int ROGUE_NODE_26015 = 86015;
        public const int ROGUE_NODE_26016 = 86016;
        public const int ROGUE_NODE_26017 = 86017;
        public const int ROGUE_NODE_26018 = 86018;
        public const int ROGUE_NODE_26019 = 86019;
        public const int ROGUE_NODE_26020 = 86020;
        public const int PRIEST_TITLE = 87000;
        public const int PRIEST_NODE_27001 = 87001;
        public const int PRIEST_NODE_27002 = 87002;
        public const int PRIEST_NODE_27003 = 87003;
        public const int PRIEST_NODE_27004 = 87004;
        public const int PRIEST_NODE_27005 = 87005;
        public const int PRIEST_NODE_27006 = 87006;
        public const int PRIEST_NODE_27007 = 87007;
        public const int PRIEST_NODE_27008 = 87008;
        public const int PRIEST_NODE_27009 = 87009;
        public const int PRIEST_NODE_27010 = 87010;
        public const int PRIEST_NODE_27011 = 87011;
        public const int PRIEST_NODE_27012 = 87012;
        public const int PRIEST_NODE_27013 = 87013;
        public const int PRIEST_NODE_27014 = 87014;
        public const int PRIEST_NODE_27015 = 87015;
        public const int PRIEST_NODE_27016 = 87016;
        public const int PRIEST_NODE_27017 = 87017;
        public const int PRIEST_NODE_27018 = 87018;
        public const int PRIEST_NODE_27019 = 87019;
        public const int PRIEST_NODE_27020 = 87020;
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