using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RelicLevel
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Level
        /// </summary>
        [JsonProperty]
        public int Level { get; private set; }

        /// <summary>
        /// RequiredMap
        /// </summary>
        [JsonProperty]
        public int RequiredMap { get; private set; }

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
        /// RefundIDs
        /// </summary>
        [JsonProperty]
        public List<int> RefundIDs { get; private set; }

        /// <summary>
        /// RefundAmounts
        /// </summary>
        [JsonProperty]
        public List<int> RefundAmounts { get; private set; }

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
        public static implicit operator bool (RelicLevel exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RelicLevelConfig : Config<RelicLevel>
    {
    }

    /// <summary>
    /// export excel RelicLevel data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RelicLevelConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RelicLevel> relicLevelConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RelicLevel propRelicLevelById(int nId)
        {
            RelicLevel data;
            if (!relicLevelConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RelicLevel).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}