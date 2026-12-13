using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class HeroResource
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// BattleReady
        /// </summary>
        [JsonProperty]
        public bool BattleReady { get; private set; }

        /// <summary>
        /// WorldReady
        /// </summary>
        [JsonProperty]
        public bool WorldReady { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (HeroResource exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class HeroResourceConfig : Config<HeroResource>
    {
    }

    /// <summary>
    /// export excel HeroResource data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config HeroResourceConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, HeroResource> heroResourceConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static HeroResource propHeroResourceById(int nId)
        {
            HeroResource data;
            if (!heroResourceConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(HeroResource).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}