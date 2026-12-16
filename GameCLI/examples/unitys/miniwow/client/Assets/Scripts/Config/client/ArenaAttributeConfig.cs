using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ArenaAttribute
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// TypeID
        /// </summary>
        [JsonProperty]
        public int TypeID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ArenaAttribute exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ArenaAttributeConfig : Config<ArenaAttribute>
    {
    }

    /// <summary>
    /// export excel ArenaAttribute data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ArenaAttributeConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ArenaAttribute> arenaAttributeConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ArenaAttribute propArenaAttributeById(int nId)
        {
            ArenaAttribute data;
            if (!arenaAttributeConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ArenaAttribute).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}