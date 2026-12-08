using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ExploreLevel
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// AreaID
        /// </summary>
        [JsonProperty]
        public int AreaID { get; private set; }

        /// <summary>
        /// Level
        /// </summary>
        [JsonProperty]
        public int Level { get; private set; }

        /// <summary>
        /// NextID
        /// </summary>
        [JsonProperty]
        public int NextID { get; private set; }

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
        /// QualityWeights
        /// </summary>
        [JsonProperty]
        public List<int> QualityWeights { get; private set; }

        /// <summary>
        /// RewardItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> RewardItemIDs { get; private set; }

        /// <summary>
        /// RewardAmounts
        /// </summary>
        [JsonProperty]
        public List<int> RewardAmounts { get; private set; }

        /// <summary>
        /// AllowUpgrade
        /// </summary>
        [JsonProperty]
        public bool AllowUpgrade { get; private set; }

        /// <summary>
        /// RequiredTaskID
        /// </summary>
        [JsonProperty]
        public int RequiredTaskID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ExploreLevel exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ExploreLevelConfig : Config<ExploreLevel>
    {
    }

    /// <summary>
    /// export excel ExploreLevel data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ExploreLevelConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ExploreLevel> exploreLevelConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ExploreLevel propExploreLevelById(int nId)
        {
            ExploreLevel data;
            if (!exploreLevelConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ExploreLevel).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}