using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RelicPool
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
        /// Price
        /// </summary>
        [JsonProperty]
        public int Price { get; private set; }

        /// <summary>
        /// RequiredDay
        /// </summary>
        [JsonProperty]
        public int RequiredDay { get; private set; }

        /// <summary>
        /// Qualities
        /// </summary>
        [JsonProperty]
        public List<int> Qualities { get; private set; }

        /// <summary>
        /// WholeWeights
        /// </summary>
        [JsonProperty]
        public List<int> WholeWeights { get; private set; }

        /// <summary>
        /// FragmentWeights
        /// </summary>
        [JsonProperty]
        public List<int> FragmentWeights { get; private set; }

        /// <summary>
        /// MaterialIDs
        /// </summary>
        [JsonProperty]
        public List<int> MaterialIDs { get; private set; }

        /// <summary>
        /// MaterialWeights
        /// </summary>
        [JsonProperty]
        public List<int> MaterialWeights { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (RelicPool exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RelicPoolConfig : Config<RelicPool>
    {
    }

    /// <summary>
    /// export excel RelicPool data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RelicPoolConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RelicPool> relicPoolConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RelicPool propRelicPoolById(int nId)
        {
            RelicPool data;
            if (!relicPoolConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RelicPool).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}