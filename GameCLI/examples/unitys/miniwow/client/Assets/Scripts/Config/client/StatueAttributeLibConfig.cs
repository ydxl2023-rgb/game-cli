using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class StatueAttributeLib
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// AttributeID
        /// </summary>
        [JsonProperty]
        public int AttributeID { get; private set; }

        /// <summary>
        /// Tier
        /// </summary>
        [JsonProperty]
        public int Tier { get; private set; }

        /// <summary>
        /// QualityIDs
        /// </summary>
        [JsonProperty]
        public List<int> QualityIDs { get; private set; }

        /// <summary>
        /// QualityWeights
        /// </summary>
        [JsonProperty]
        public List<int> QualityWeights { get; private set; }

        /// <summary>
        /// QualityValues
        /// </summary>
        [JsonProperty]
        public List<int> QualityValues { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (StatueAttributeLib exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class StatueAttributeLibConfig : Config<StatueAttributeLib>
    {
    }

    /// <summary>
    /// export excel StatueAttributeLib data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config StatueAttributeLibConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, StatueAttributeLib> statueAttributeLibConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static StatueAttributeLib propStatueAttributeLibById(int nId)
        {
            StatueAttributeLib data;
            if (!statueAttributeLibConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(StatueAttributeLib).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}