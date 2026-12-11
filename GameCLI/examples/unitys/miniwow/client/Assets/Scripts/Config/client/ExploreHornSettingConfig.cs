using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ExploreHornSetting
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// CostItemID
        /// </summary>
        [JsonProperty]
        public int CostItemID { get; private set; }

        /// <summary>
        /// CostAmount
        /// </summary>
        [JsonProperty]
        public int CostAmount { get; private set; }

        /// <summary>
        /// DayBuyLimit
        /// </summary>
        [JsonProperty]
        public int DayBuyLimit { get; private set; }

        /// <summary>
        /// OnceBuyNum
        /// </summary>
        [JsonProperty]
        public int OnceBuyNum { get; private set; }

        /// <summary>
        /// ItemID
        /// </summary>
        [JsonProperty]
        public int ItemID { get; private set; }

        /// <summary>
        /// Capacity
        /// </summary>
        [JsonProperty]
        public int Capacity { get; private set; }

        /// <summary>
        /// RefreshSeconds
        /// </summary>
        [JsonProperty]
        public int RefreshSeconds { get; private set; }

        /// <summary>
        /// RefreshAmount
        /// </summary>
        [JsonProperty]
        public int RefreshAmount { get; private set; }

        /// <summary>
        /// ResetUtcOffsetHours
        /// </summary>
        [JsonProperty]
        public int ResetUtcOffsetHours { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ExploreHornSetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ExploreHornSettingConfig : Config<ExploreHornSetting>
    {
    }

    /// <summary>
    /// export excel ExploreHornSetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ExploreHornSettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ExploreHornSetting> exploreHornSettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ExploreHornSetting propExploreHornSettingById(int nId)
        {
            ExploreHornSetting data;
            if (!exploreHornSettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ExploreHornSetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}