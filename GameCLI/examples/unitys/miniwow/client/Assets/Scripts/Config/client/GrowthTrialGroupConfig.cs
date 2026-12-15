using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class GrowthTrialGroup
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
        /// TitleTextID
        /// </summary>
        [JsonProperty]
        public int TitleTextID { get; private set; }

        /// <summary>
        /// TaskIDs
        /// </summary>
        [JsonProperty]
        public List<int> TaskIDs { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (GrowthTrialGroup exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class GrowthTrialGroupConfig : Config<GrowthTrialGroup>
    {
    }

    /// <summary>
    /// export excel GrowthTrialGroup data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config GrowthTrialGroupConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, GrowthTrialGroup> growthTrialGroupConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static GrowthTrialGroup propGrowthTrialGroupById(int nId)
        {
            GrowthTrialGroup data;
            if (!growthTrialGroupConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(GrowthTrialGroup).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}