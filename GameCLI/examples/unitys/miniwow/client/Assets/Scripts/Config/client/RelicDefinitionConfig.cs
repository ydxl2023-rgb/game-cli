using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RelicDefinition
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// PoolID
        /// </summary>
        [JsonProperty]
        public int PoolID { get; private set; }

        /// <summary>
        /// Weight
        /// </summary>
        [JsonProperty]
        public int Weight { get; private set; }

        /// <summary>
        /// Quality
        /// </summary>
        [JsonProperty]
        public int Quality { get; private set; }

        /// <summary>
        /// FragmentID
        /// </summary>
        [JsonProperty]
        public int FragmentID { get; private set; }

        /// <summary>
        /// Synthesis
        /// </summary>
        [JsonProperty]
        public int Synthesis { get; private set; }

        /// <summary>
        /// MaxLevel
        /// </summary>
        [JsonProperty]
        public int MaxLevel { get; private set; }

        /// <summary>
        /// MaxStar
        /// </summary>
        [JsonProperty]
        public int MaxStar { get; private set; }

        /// <summary>
        /// ConvertID
        /// </summary>
        [JsonProperty]
        public int ConvertID { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// FragmentNameTextID
        /// </summary>
        [JsonProperty]
        public int FragmentNameTextID { get; private set; }

        /// <summary>
        /// ConvertNameTextID
        /// </summary>
        [JsonProperty]
        public int ConvertNameTextID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (RelicDefinition exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RelicDefinitionConfig : Config<RelicDefinition>
    {
    }

    /// <summary>
    /// export excel RelicDefinition data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RelicDefinitionConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RelicDefinition> relicDefinitionConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RelicDefinition propRelicDefinitionById(int nId)
        {
            RelicDefinition data;
            if (!relicDefinitionConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RelicDefinition).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}