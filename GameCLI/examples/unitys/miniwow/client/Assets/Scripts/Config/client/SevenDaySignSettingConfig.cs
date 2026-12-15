using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class SevenDaySignSetting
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
        /// EntryID
        /// </summary>
        [JsonProperty]
        public int EntryID { get; private set; }

        /// <summary>
        /// ActivityID
        /// </summary>
        [JsonProperty]
        public int ActivityID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (SevenDaySignSetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class SevenDaySignSettingConfig : Config<SevenDaySignSetting>
    {
    }

    /// <summary>
    /// export excel SevenDaySignSetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config SevenDaySignSettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, SevenDaySignSetting> sevenDaySignSettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static SevenDaySignSetting propSevenDaySignSettingById(int nId)
        {
            SevenDaySignSetting data;
            if (!sevenDaySignSettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(SevenDaySignSetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}