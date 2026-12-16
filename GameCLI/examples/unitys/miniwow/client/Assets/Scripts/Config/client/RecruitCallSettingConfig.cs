using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RecruitCallSetting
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
        /// CostCount
        /// </summary>
        [JsonProperty]
        public int CostCount { get; private set; }

        /// <summary>
        /// Multiple
        /// </summary>
        [JsonProperty]
        public int Multiple { get; private set; }

        /// <summary>
        /// DiamondID
        /// </summary>
        [JsonProperty]
        public int DiamondID { get; private set; }

        /// <summary>
        /// WhistleDiamondPrice
        /// </summary>
        [JsonProperty]
        public int WhistleDiamondPrice { get; private set; }

        /// <summary>
        /// SecondDiscount
        /// </summary>
        [JsonProperty]
        public int SecondDiscount { get; private set; }

        /// <summary>
        /// ThirdDiscount
        /// </summary>
        [JsonProperty]
        public int ThirdDiscount { get; private set; }

        /// <summary>
        /// FreeRefreshTimes
        /// </summary>
        [JsonProperty]
        public int FreeRefreshTimes { get; private set; }

        /// <summary>
        /// RefreshDiamondCount
        /// </summary>
        [JsonProperty]
        public int RefreshDiamondCount { get; private set; }

        /// <summary>
        /// SystemRefreshTimes
        /// </summary>
        [JsonProperty]
        public int SystemRefreshTimes { get; private set; }

        /// <summary>
        /// InvalidSeconds
        /// </summary>
        [JsonProperty]
        public int InvalidSeconds { get; private set; }

        /// <summary>
        /// AutoDeployedHeroes
        /// </summary>
        [JsonProperty]
        public int AutoDeployedHeroes { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (RecruitCallSetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RecruitCallSettingConfig : Config<RecruitCallSetting>
    {
    }

    /// <summary>
    /// export excel RecruitCallSetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RecruitCallSettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RecruitCallSetting> recruitCallSettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RecruitCallSetting propRecruitCallSettingById(int nId)
        {
            RecruitCallSetting data;
            if (!recruitCallSettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RecruitCallSetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}