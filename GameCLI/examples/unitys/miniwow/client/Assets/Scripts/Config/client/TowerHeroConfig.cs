using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class TowerHero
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
        public static implicit operator bool (TowerHero exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class TowerHeroConfig : Config<TowerHero>
    {
    }

    /// <summary>
    /// export excel TowerHero data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config TowerHeroConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, TowerHero> towerHeroConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static TowerHero propTowerHeroById(int nId)
        {
            TowerHero data;
            if (!towerHeroConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(TowerHero).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}