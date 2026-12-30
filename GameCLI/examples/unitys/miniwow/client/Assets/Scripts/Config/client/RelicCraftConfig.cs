using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RelicCraft
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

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
        /// override bool operator
        /// </summary>
        public static implicit operator bool (RelicCraft exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RelicCraftConfig : Config<RelicCraft>
    {
    }

    /// <summary>
    /// export excel RelicCraft data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RelicCraftConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RelicCraft> relicCraftConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RelicCraft propRelicCraftById(int nId)
        {
            RelicCraft data;
            if (!relicCraftConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RelicCraft).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}