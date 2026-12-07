using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class HomeTaxSetting
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// RequiredTaskID
        /// </summary>
        [JsonProperty]
        public int RequiredTaskID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (HomeTaxSetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class HomeTaxSettingConfig : Config<HomeTaxSetting>
    {
    }

    /// <summary>
    /// export excel HomeTaxSetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config HomeTaxSettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, HomeTaxSetting> homeTaxSettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static HomeTaxSetting propHomeTaxSettingById(int nId)
        {
            HomeTaxSetting data;
            if (!homeTaxSettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(HomeTaxSetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}