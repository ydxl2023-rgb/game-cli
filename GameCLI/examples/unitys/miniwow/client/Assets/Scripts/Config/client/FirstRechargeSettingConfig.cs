using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FirstRechargeSetting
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
        /// HeroID
        /// </summary>
        [JsonProperty]
        public int HeroID { get; private set; }

        /// <summary>
        /// GoodsID
        /// </summary>
        [JsonProperty]
        public int GoodsID { get; private set; }

        /// <summary>
        /// PriceInCents
        /// </summary>
        [JsonProperty]
        public int PriceInCents { get; private set; }

        /// <summary>
        /// OpenSystem
        /// </summary>
        [JsonProperty]
        public int OpenSystem { get; private set; }

        /// <summary>
        /// ShineItems
        /// </summary>
        [JsonProperty]
        public List<int> ShineItems { get; private set; }

        /// <summary>
        /// TotemAttributeTexts
        /// </summary>
        [JsonProperty]
        public List<int> TotemAttributeTexts { get; private set; }

        /// <summary>
        /// TotemValues
        /// </summary>
        [JsonProperty]
        public List<int> TotemValues { get; private set; }

        /// <summary>
        /// TotemUnknownCount
        /// </summary>
        [JsonProperty]
        public int TotemUnknownCount { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FirstRechargeSetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FirstRechargeSettingConfig : Config<FirstRechargeSetting>
    {
    }

    /// <summary>
    /// export excel FirstRechargeSetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FirstRechargeSettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FirstRechargeSetting> firstRechargeSettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FirstRechargeSetting propFirstRechargeSettingById(int nId)
        {
            FirstRechargeSetting data;
            if (!firstRechargeSettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FirstRechargeSetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}