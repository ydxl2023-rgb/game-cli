using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RelicStar
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Star
        /// </summary>
        [JsonProperty]
        public int Star { get; private set; }

        /// <summary>
        /// CostIDs
        /// </summary>
        [JsonProperty]
        public List<int> CostIDs { get; private set; }

        /// <summary>
        /// CostAmounts
        /// </summary>
        [JsonProperty]
        public List<int> CostAmounts { get; private set; }

        /// <summary>
        /// AttributeIDs
        /// </summary>
        [JsonProperty]
        public List<int> AttributeIDs { get; private set; }

        /// <summary>
        /// AttributeValues
        /// </summary>
        [JsonProperty]
        public List<int> AttributeValues { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (RelicStar exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RelicStarConfig : Config<RelicStar>
    {
    }

    /// <summary>
    /// export excel RelicStar data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RelicStarConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RelicStar> relicStarConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RelicStar propRelicStarById(int nId)
        {
            RelicStar data;
            if (!relicStarConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RelicStar).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}