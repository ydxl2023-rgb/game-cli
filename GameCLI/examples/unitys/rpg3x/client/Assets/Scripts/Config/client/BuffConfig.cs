using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class Buff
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
        /// GroupId
        /// </summary>
        [JsonProperty]
        public int GroupId { get; private set; }

        /// <summary>
        /// Type
        /// </summary>
        [JsonProperty]
        public int Type { get; private set; }

        /// <summary>
        /// Quality
        /// </summary>
        [JsonProperty]
        public int Quality { get; private set; }

        /// <summary>
        /// Cost
        /// </summary>
        [JsonProperty]
        public string Cost { get; private set; }

        /// <summary>
        /// GroupType
        /// </summary>
        [JsonProperty]
        public int GroupType { get; private set; }

        /// <summary>
        /// CombineType
        /// </summary>
        [JsonProperty]
        public int CombineType { get; private set; }

        /// <summary>
        /// Layer
        /// </summary>
        [JsonProperty]
        public int Layer { get; private set; }

        /// <summary>
        /// MutexId
        /// </summary>
        [JsonProperty]
        public string MutexId { get; private set; }

        /// <summary>
        /// Dispels
        /// </summary>
        [JsonProperty]
        public string Dispels { get; private set; }

        /// <summary>
        /// Tooltip
        /// </summary>
        [JsonProperty]
        public string Tooltip { get; private set; }

        /// <summary>
        /// Duration
        /// </summary>
        [JsonProperty]
        public int Duration { get; private set; }

        /// <summary>
        /// Effects (JSON)
        /// </summary>
        [JsonProperty]
        public string Effects { get; private set; }

        /// <summary>
        /// Icon
        /// </summary>
        [JsonProperty]
        public string Icon { get; private set; }

        /// <summary>
        /// Skin
        /// </summary>
        [JsonProperty]
        public string Skin { get; private set; }

        /// <summary>
        /// AcquireSfx (JSON)
        /// </summary>
        [JsonProperty]
        public string AcquireSfx { get; private set; }

        /// <summary>
        /// VanishSfx
        /// </summary>
        [JsonProperty]
        public string VanishSfx { get; private set; }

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
        /// override bool operator
        /// </summary>
        public static implicit operator bool (Buff exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class BuffConfig : Config<Buff>
    {
    }

    /// <summary>
    /// export excel Buff data
    /// </summary>
    public sealed partial class Excel
    {
        public const int BUFF_NR_ADDHP01 = 10001;
        public const int BUFF_TM_ADDHP01 = 10002;
        public const int BUFF_NR_ADDMP01 = 10003;
        public const int BUFF_TM_ADDMP01 = 10004;
        public const int BUFF_SUB_SPEED_50 = 10005;
        public const int BUFF_ADD_SPEED_50 = 10006;
        public const int BUFF_ADD_DEFENSE_50 = 10007;
        public const int BUFF_ADD_ATTACK_50 = 10008;
        public const int BUFF_ADD_DODGE_50 = 10009;
        public const int BUFF_ADD_SHIELD_10 = 10010;
        public const int BUFF_ADD_SHIELD_50 = 10011;
        public const int BUFF_SILENCE_10 = 10012;
        public const int BUFF_GOLDEN_SHIELD = 10013;
        public const int BUFF_URGENT_TRAVEL = 30001;
        public const int BUFF_CHARGE_STUN = 30002;
        /// <summary>
        /// config BuffConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Buff> buffConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static Buff propBuffById(int nId)
        {
            Buff data;
            if (!buffConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(Buff).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}