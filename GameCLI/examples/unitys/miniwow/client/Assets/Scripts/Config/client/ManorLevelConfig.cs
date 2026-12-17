using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ManorLevel
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// BuyWokerLimit
        /// </summary>
        [JsonProperty]
        public int BuyWokerLimit { get; private set; }

        /// <summary>
        /// BossLevelLimit
        /// </summary>
        [JsonProperty]
        public int BossLevelLimit { get; private set; }

        /// <summary>
        /// WorkerMaxLv
        /// </summary>
        [JsonProperty]
        public int WorkerMaxLv { get; private set; }

        /// <summary>
        /// SuperCard
        /// </summary>
        [JsonProperty]
        public int SuperCard { get; private set; }

        /// <summary>
        /// TalentLimit
        /// </summary>
        [JsonProperty]
        public float TalentLimit { get; private set; }

        /// <summary>
        /// NeedItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> NeedItemIDs { get; private set; }

        /// <summary>
        /// NeedAmounts
        /// </summary>
        [JsonProperty]
        public List<int> NeedAmounts { get; private set; }

        /// <summary>
        /// NeedItem2ID
        /// </summary>
        [JsonProperty]
        public int NeedItem2ID { get; private set; }

        /// <summary>
        /// NeedAmount2
        /// </summary>
        [JsonProperty]
        public int NeedAmount2 { get; private set; }

        /// <summary>
        /// ResourceTypes
        /// </summary>
        [JsonProperty]
        public List<int> ResourceTypes { get; private set; }

        /// <summary>
        /// MaxLevels
        /// </summary>
        [JsonProperty]
        public List<int> MaxLevels { get; private set; }

        /// <summary>
        /// Weights
        /// </summary>
        [JsonProperty]
        public List<int> Weights { get; private set; }

        /// <summary>
        /// SuperResourceIDs
        /// </summary>
        [JsonProperty]
        public List<int> SuperResourceIDs { get; private set; }

        /// <summary>
        /// SuperWeights
        /// </summary>
        [JsonProperty]
        public List<int> SuperWeights { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ManorLevel exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ManorLevelConfig : Config<ManorLevel>
    {
    }

    /// <summary>
    /// export excel ManorLevel data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ManorLevelConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ManorLevel> manorLevelConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ManorLevel propManorLevelById(int nId)
        {
            ManorLevel data;
            if (!manorLevelConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ManorLevel).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}