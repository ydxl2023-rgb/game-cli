using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ArenaItem
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// Icon
        /// </summary>
        [JsonProperty]
        public string Icon { get; private set; }

        /// <summary>
        /// SmallIcon
        /// </summary>
        [JsonProperty]
        public string SmallIcon { get; private set; }

        /// <summary>
        /// IconPath
        /// </summary>
        [JsonProperty]
        public string IconPath { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ArenaItem exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ArenaItemConfig : Config<ArenaItem>
    {
    }

    /// <summary>
    /// export excel ArenaItem data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ArenaItemConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ArenaItem> arenaItemConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ArenaItem propArenaItemById(int nId)
        {
            ArenaItem data;
            if (!arenaItemConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ArenaItem).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}