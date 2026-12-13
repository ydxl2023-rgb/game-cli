using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ExploreDispatchEvent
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
        /// EventType
        /// </summary>
        [JsonProperty]
        public int EventType { get; private set; }

        /// <summary>
        /// Weight
        /// </summary>
        [JsonProperty]
        public int Weight { get; private set; }

        /// <summary>
        /// ExecuteSeconds
        /// </summary>
        [JsonProperty]
        public float ExecuteSeconds { get; private set; }

        /// <summary>
        /// RewardItemID
        /// </summary>
        [JsonProperty]
        public int RewardItemID { get; private set; }

        /// <summary>
        /// RewardAmount
        /// </summary>
        [JsonProperty]
        public int RewardAmount { get; private set; }

        /// <summary>
        /// MonsterID
        /// </summary>
        [JsonProperty]
        public int MonsterID { get; private set; }

        /// <summary>
        /// MonsterExp
        /// </summary>
        [JsonProperty]
        public int MonsterExp { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ExploreDispatchEvent exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ExploreDispatchEventConfig : Config<ExploreDispatchEvent>
    {
    }

    /// <summary>
    /// export excel ExploreDispatchEvent data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ExploreDispatchEventConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ExploreDispatchEvent> exploreDispatchEventConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ExploreDispatchEvent propExploreDispatchEventById(int nId)
        {
            ExploreDispatchEvent data;
            if (!exploreDispatchEventConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ExploreDispatchEvent).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}