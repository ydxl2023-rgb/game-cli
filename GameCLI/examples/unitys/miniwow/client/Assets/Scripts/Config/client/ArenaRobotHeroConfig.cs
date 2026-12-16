using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ArenaRobotHero
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Hero
        /// </summary>
        [JsonProperty]
        public int Hero { get; private set; }

        /// <summary>
        /// Lv
        /// </summary>
        [JsonProperty]
        public int Lv { get; private set; }

        /// <summary>
        /// Star
        /// </summary>
        [JsonProperty]
        public int Star { get; private set; }

        /// <summary>
        /// Power
        /// </summary>
        [JsonProperty]
        public int Power { get; private set; }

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
        public static implicit operator bool (ArenaRobotHero exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ArenaRobotHeroConfig : Config<ArenaRobotHero>
    {
    }

    /// <summary>
    /// export excel ArenaRobotHero data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ArenaRobotHeroConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ArenaRobotHero> arenaRobotHeroConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ArenaRobotHero propArenaRobotHeroById(int nId)
        {
            ArenaRobotHero data;
            if (!arenaRobotHeroConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ArenaRobotHero).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}