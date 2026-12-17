using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class MysticRealmResource
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// NodeIds
        /// </summary>
        [JsonProperty]
        public List<int> NodeIds { get; private set; }

        /// <summary>
        /// Weights
        /// </summary>
        [JsonProperty]
        public List<int> Weights { get; private set; }

        /// <summary>
        /// ItemIds
        /// </summary>
        [JsonProperty]
        public List<int> ItemIds { get; private set; }

        /// <summary>
        /// Amounts
        /// </summary>
        [JsonProperty]
        public List<int> Amounts { get; private set; }

        /// <summary>
        /// ItemWeights
        /// </summary>
        [JsonProperty]
        public List<int> ItemWeights { get; private set; }

        /// <summary>
        /// TrapMin
        /// </summary>
        [JsonProperty]
        public int TrapMin { get; private set; }

        /// <summary>
        /// TrapMax
        /// </summary>
        [JsonProperty]
        public int TrapMax { get; private set; }

        /// <summary>
        /// SpringMin
        /// </summary>
        [JsonProperty]
        public int SpringMin { get; private set; }

        /// <summary>
        /// SpringMax
        /// </summary>
        [JsonProperty]
        public int SpringMax { get; private set; }

        /// <summary>
        /// WorkerIds
        /// </summary>
        [JsonProperty]
        public List<int> WorkerIds { get; private set; }

        /// <summary>
        /// WorkerWeights
        /// </summary>
        [JsonProperty]
        public List<int> WorkerWeights { get; private set; }

        /// <summary>
        /// BattleId
        /// </summary>
        [JsonProperty]
        public int BattleId { get; private set; }

        /// <summary>
        /// EmptyItemId
        /// </summary>
        [JsonProperty]
        public int EmptyItemId { get; private set; }

        /// <summary>
        /// EmptyMin
        /// </summary>
        [JsonProperty]
        public int EmptyMin { get; private set; }

        /// <summary>
        /// EmptyMax
        /// </summary>
        [JsonProperty]
        public int EmptyMax { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (MysticRealmResource exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class MysticRealmResourceConfig : Config<MysticRealmResource>
    {
    }

    /// <summary>
    /// export excel MysticRealmResource data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config MysticRealmResourceConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, MysticRealmResource> mysticRealmResourceConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static MysticRealmResource propMysticRealmResourceById(int nId)
        {
            MysticRealmResource data;
            if (!mysticRealmResourceConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(MysticRealmResource).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}