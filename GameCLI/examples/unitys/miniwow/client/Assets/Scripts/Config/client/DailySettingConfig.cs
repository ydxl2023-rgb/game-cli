using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class DailySetting
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// FeatureID
        /// </summary>
        [JsonProperty]
        public int FeatureID { get; private set; }

        /// <summary>
        /// RequiredTaskID
        /// </summary>
        [JsonProperty]
        public int RequiredTaskID { get; private set; }

        /// <summary>
        /// FunctionID
        /// </summary>
        [JsonProperty]
        public int FunctionID { get; private set; }

        /// <summary>
        /// OpenSystem
        /// </summary>
        [JsonProperty]
        public int OpenSystem { get; private set; }

        /// <summary>
        /// OffsetHours
        /// </summary>
        [JsonProperty]
        public int OffsetHours { get; private set; }

        /// <summary>
        /// EntryID
        /// </summary>
        [JsonProperty]
        public int EntryID { get; private set; }

        /// <summary>
        /// MarketRequiredTaskID
        /// </summary>
        [JsonProperty]
        public int MarketRequiredTaskID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (DailySetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class DailySettingConfig : Config<DailySetting>
    {
    }

    /// <summary>
    /// export excel DailySetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config DailySettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, DailySetting> dailySettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static DailySetting propDailySettingById(int nId)
        {
            DailySetting data;
            if (!dailySettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(DailySetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}