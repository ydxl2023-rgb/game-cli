using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RelicSetting
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// RequiredTask
        /// </summary>
        [JsonProperty]
        public int RequiredTask { get; private set; }

        /// <summary>
        /// RequiredDay
        /// </summary>
        [JsonProperty]
        public int RequiredDay { get; private set; }

        /// <summary>
        /// FreeLimit
        /// </summary>
        [JsonProperty]
        public int FreeLimit { get; private set; }

        /// <summary>
        /// ResetItem
        /// </summary>
        [JsonProperty]
        public int ResetItem { get; private set; }

        /// <summary>
        /// ResetCost
        /// </summary>
        [JsonProperty]
        public int ResetCost { get; private set; }

        /// <summary>
        /// ResetSeconds
        /// </summary>
        [JsonProperty]
        public int ResetSeconds { get; private set; }

        /// <summary>
        /// FragmentAmount
        /// </summary>
        [JsonProperty]
        public int FragmentAmount { get; private set; }

        /// <summary>
        /// MaterialAmount
        /// </summary>
        [JsonProperty]
        public int MaterialAmount { get; private set; }

        /// <summary>
        /// ConvertCost
        /// </summary>
        [JsonProperty]
        public int ConvertCost { get; private set; }

        /// <summary>
        /// ConvertAmount
        /// </summary>
        [JsonProperty]
        public int ConvertAmount { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (RelicSetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RelicSettingConfig : Config<RelicSetting>
    {
    }

    /// <summary>
    /// export excel RelicSetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RelicSettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RelicSetting> relicSettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RelicSetting propRelicSettingById(int nId)
        {
            RelicSetting data;
            if (!relicSettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RelicSetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}