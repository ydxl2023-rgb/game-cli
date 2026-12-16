using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ExploreSearch
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// TicketID
        /// </summary>
        [JsonProperty]
        public int TicketID { get; private set; }

        /// <summary>
        /// Cost
        /// </summary>
        [JsonProperty]
        public int Cost { get; private set; }

        /// <summary>
        /// Capacity
        /// </summary>
        [JsonProperty]
        public int Capacity { get; private set; }

        /// <summary>
        /// AliveSeconds
        /// </summary>
        [JsonProperty]
        public int AliveSeconds { get; private set; }

        /// <summary>
        /// Hours
        /// </summary>
        [JsonProperty]
        public List<int> Hours { get; private set; }

        /// <summary>
        /// RequiredTaskID
        /// </summary>
        [JsonProperty]
        public int RequiredTaskID { get; private set; }

        /// <summary>
        /// FeatureID
        /// </summary>
        [JsonProperty]
        public int FeatureID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ExploreSearch exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ExploreSearchConfig : Config<ExploreSearch>
    {
    }

    /// <summary>
    /// export excel ExploreSearch data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ExploreSearchConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ExploreSearch> exploreSearchConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ExploreSearch propExploreSearchById(int nId)
        {
            ExploreSearch data;
            if (!exploreSearchConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ExploreSearch).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}