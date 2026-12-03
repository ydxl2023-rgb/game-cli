using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class DropOut
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// PlayMode
        /// </summary>
        [JsonProperty]
        public int PlayMode { get; private set; }

        /// <summary>
        /// Exp
        /// </summary>
        [JsonProperty]
        public List<int> Exp { get; private set; }

        /// <summary>
        /// Fixeds (JSON)
        /// </summary>
        [JsonProperty]
        public string Fixeds { get; private set; }

        /// <summary>
        /// Types (JSON)
        /// </summary>
        [JsonProperty]
        public string Types { get; private set; }

        /// <summary>
        /// EquipQualityWeights (JSON)
        /// </summary>
        [JsonProperty]
        public string EquipQualityWeights { get; private set; }

        /// <summary>
        /// EquipPartWeights (JSON)
        /// </summary>
        [JsonProperty]
        public string EquipPartWeights { get; private set; }

        /// <summary>
        /// Version
        /// </summary>
        [JsonProperty]
        public int Version { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (DropOut exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class DropOutConfig : Config<DropOut>
    {
    }

    /// <summary>
    /// export excel DropOut data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config DropOutConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, DropOut> dropOutConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static DropOut propDropOutById(int nId)
        {
            DropOut data;
            if (!dropOutConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(DropOut).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}