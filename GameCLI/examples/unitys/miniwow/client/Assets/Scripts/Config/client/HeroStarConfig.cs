using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class HeroStar
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// StarGroup
        /// </summary>
        [JsonProperty]
        public int StarGroup { get; private set; }

        /// <summary>
        /// Star
        /// </summary>
        [JsonProperty]
        public int Star { get; private set; }

        /// <summary>
        /// CostValue
        /// </summary>
        [JsonProperty]
        public int CostValue { get; private set; }

        /// <summary>
        /// Attack
        /// </summary>
        [JsonProperty]
        public int Attack { get; private set; }

        /// <summary>
        /// Health
        /// </summary>
        [JsonProperty]
        public int Health { get; private set; }

        /// <summary>
        /// Armor
        /// </summary>
        [JsonProperty]
        public int Armor { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (HeroStar exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class HeroStarConfig : Config<HeroStar>
    {
    }

    /// <summary>
    /// export excel HeroStar data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config HeroStarConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, HeroStar> heroStarConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static HeroStar propHeroStarById(int nId)
        {
            HeroStar data;
            if (!heroStarConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(HeroStar).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}