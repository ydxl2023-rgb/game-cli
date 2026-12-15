using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class GrowthTrialSetting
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
        /// EntryID
        /// </summary>
        [JsonProperty]
        public int EntryID { get; private set; }

        /// <summary>
        /// MainActivityID
        /// </summary>
        [JsonProperty]
        public int MainActivityID { get; private set; }

        /// <summary>
        /// ActivityBaseID
        /// </summary>
        [JsonProperty]
        public int ActivityBaseID { get; private set; }

        /// <summary>
        /// ActivityType
        /// </summary>
        [JsonProperty]
        public int ActivityType { get; private set; }

        /// <summary>
        /// ShowHero
        /// </summary>
        [JsonProperty]
        public int ShowHero { get; private set; }

        /// <summary>
        /// ShowRelic
        /// </summary>
        [JsonProperty]
        public int ShowRelic { get; private set; }

        /// <summary>
        /// TitleBG
        /// </summary>
        [JsonProperty]
        public string TitleBG { get; private set; }

        /// <summary>
        /// BG
        /// </summary>
        [JsonProperty]
        public string BG { get; private set; }

        /// <summary>
        /// ProgressIDs
        /// </summary>
        [JsonProperty]
        public List<int> ProgressIDs { get; private set; }

        /// <summary>
        /// ProgressBarDescriptionTextID
        /// </summary>
        [JsonProperty]
        public int ProgressBarDescriptionTextID { get; private set; }

        /// <summary>
        /// ScoreItemID
        /// </summary>
        [JsonProperty]
        public int ScoreItemID { get; private set; }

        /// <summary>
        /// DayIDs
        /// </summary>
        [JsonProperty]
        public List<int> DayIDs { get; private set; }

        /// <summary>
        /// TitleTextID
        /// </summary>
        [JsonProperty]
        public int TitleTextID { get; private set; }

        /// <summary>
        /// InfoTextID
        /// </summary>
        [JsonProperty]
        public int InfoTextID { get; private set; }

        /// <summary>
        /// Icon
        /// </summary>
        [JsonProperty]
        public string Icon { get; private set; }

        /// <summary>
        /// DurationDays
        /// </summary>
        [JsonProperty]
        public int DurationDays { get; private set; }

        /// <summary>
        /// HeadIconPath
        /// </summary>
        [JsonProperty]
        public string HeadIconPath { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (GrowthTrialSetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class GrowthTrialSettingConfig : Config<GrowthTrialSetting>
    {
    }

    /// <summary>
    /// export excel GrowthTrialSetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config GrowthTrialSettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, GrowthTrialSetting> growthTrialSettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static GrowthTrialSetting propGrowthTrialSettingById(int nId)
        {
            GrowthTrialSetting data;
            if (!growthTrialSettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(GrowthTrialSetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}