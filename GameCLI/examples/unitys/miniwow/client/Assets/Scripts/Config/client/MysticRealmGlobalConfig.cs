using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class MysticRealmGlobal
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// UnlockTaskID
        /// </summary>
        [JsonProperty]
        public int UnlockTaskID { get; private set; }

        /// <summary>
        /// FeatureID
        /// </summary>
        [JsonProperty]
        public int FeatureID { get; private set; }

        /// <summary>
        /// FunctionID
        /// </summary>
        [JsonProperty]
        public int FunctionID { get; private set; }

        /// <summary>
        /// APBadgeId
        /// </summary>
        [JsonProperty]
        public int APBadgeId { get; private set; }

        /// <summary>
        /// ApItemId
        /// </summary>
        [JsonProperty]
        public int ApItemId { get; private set; }

        /// <summary>
        /// InitAp
        /// </summary>
        [JsonProperty]
        public int InitAp { get; private set; }

        /// <summary>
        /// CostAp
        /// </summary>
        [JsonProperty]
        public int CostAp { get; private set; }

        /// <summary>
        /// DailyExploreLimit
        /// </summary>
        [JsonProperty]
        public int DailyExploreLimit { get; private set; }

        /// <summary>
        /// TicketId
        /// </summary>
        [JsonProperty]
        public int TicketId { get; private set; }

        /// <summary>
        /// SweepRecordValidTime
        /// </summary>
        [JsonProperty]
        public int SweepRecordValidTime { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (MysticRealmGlobal exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class MysticRealmGlobalConfig : Config<MysticRealmGlobal>
    {
    }

    /// <summary>
    /// export excel MysticRealmGlobal data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config MysticRealmGlobalConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, MysticRealmGlobal> mysticRealmGlobalConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static MysticRealmGlobal propMysticRealmGlobalById(int nId)
        {
            MysticRealmGlobal data;
            if (!mysticRealmGlobalConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(MysticRealmGlobal).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}