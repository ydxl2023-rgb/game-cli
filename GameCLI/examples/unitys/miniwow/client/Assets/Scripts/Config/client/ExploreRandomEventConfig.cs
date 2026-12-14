using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ExploreRandomEvent
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// BattleID
        /// </summary>
        [JsonProperty]
        public int BattleID { get; private set; }

        /// <summary>
        /// RequiredTaskID
        /// </summary>
        [JsonProperty]
        public int RequiredTaskID { get; private set; }

        /// <summary>
        /// AreaID
        /// </summary>
        [JsonProperty]
        public int AreaID { get; private set; }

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
        /// IconPath
        /// </summary>
        [JsonProperty]
        public string IconPath { get; private set; }

        /// <summary>
        /// Quality
        /// </summary>
        [JsonProperty]
        public int Quality { get; private set; }

        /// <summary>
        /// ConsumerAvailable
        /// </summary>
        [JsonProperty]
        public bool ConsumerAvailable { get; private set; }

        /// <summary>
        /// MaterialItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> MaterialItemIDs { get; private set; }

        /// <summary>
        /// MaterialWeights
        /// </summary>
        [JsonProperty]
        public List<int> MaterialWeights { get; private set; }

        /// <summary>
        /// BonusDraws
        /// </summary>
        [JsonProperty]
        public int BonusDraws { get; private set; }

        /// <summary>
        /// DropID
        /// </summary>
        [JsonProperty]
        public int DropID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ExploreRandomEvent exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ExploreRandomEventConfig : Config<ExploreRandomEvent>
    {
    }

    /// <summary>
    /// export excel ExploreRandomEvent data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ExploreRandomEventConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ExploreRandomEvent> exploreRandomEventConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ExploreRandomEvent propExploreRandomEventById(int nId)
        {
            ExploreRandomEvent data;
            if (!exploreRandomEventConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ExploreRandomEvent).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}