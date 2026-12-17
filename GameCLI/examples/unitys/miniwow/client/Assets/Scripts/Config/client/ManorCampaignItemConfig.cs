using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ManorCampaignItem
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// Icon
        /// </summary>
        [JsonProperty]
        public string Icon { get; private set; }

        /// <summary>
        /// SmallIcon
        /// </summary>
        [JsonProperty]
        public string SmallIcon { get; private set; }

        /// <summary>
        /// Quality
        /// </summary>
        [JsonProperty]
        public int Quality { get; private set; }

        /// <summary>
        /// AutoUse
        /// </summary>
        [JsonProperty]
        public int AutoUse { get; private set; }

        /// <summary>
        /// WorkerID
        /// </summary>
        [JsonProperty]
        public int WorkerID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ManorCampaignItem exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ManorCampaignItemConfig : Config<ManorCampaignItem>
    {
    }

    /// <summary>
    /// export excel ManorCampaignItem data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ManorCampaignItemConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ManorCampaignItem> manorCampaignItemConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ManorCampaignItem propManorCampaignItemById(int nId)
        {
            ManorCampaignItem data;
            if (!manorCampaignItemConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ManorCampaignItem).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}