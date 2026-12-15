using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class GrowthTrialItem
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
        /// Quality
        /// </summary>
        [JsonProperty]
        public int Quality { get; private set; }

        /// <summary>
        /// Desc
        /// </summary>
        [JsonProperty]
        public string Desc { get; private set; }

        /// <summary>
        /// AutoUse
        /// </summary>
        [JsonProperty]
        public bool AutoUse { get; private set; }

        /// <summary>
        /// HeroID
        /// </summary>
        [JsonProperty]
        public int HeroID { get; private set; }

        /// <summary>
        /// JumpID
        /// </summary>
        [JsonProperty]
        public int JumpID { get; private set; }

        /// <summary>
        /// JumpTextID
        /// </summary>
        [JsonProperty]
        public int JumpTextID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (GrowthTrialItem exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class GrowthTrialItemConfig : Config<GrowthTrialItem>
    {
    }

    /// <summary>
    /// export excel GrowthTrialItem data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config GrowthTrialItemConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, GrowthTrialItem> growthTrialItemConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static GrowthTrialItem propGrowthTrialItemById(int nId)
        {
            GrowthTrialItem data;
            if (!growthTrialItemConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(GrowthTrialItem).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}