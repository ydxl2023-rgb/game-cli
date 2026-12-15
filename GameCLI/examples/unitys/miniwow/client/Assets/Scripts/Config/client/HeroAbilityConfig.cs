using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class HeroAbility
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// UnlockStar
        /// </summary>
        [JsonProperty]
        public int UnlockStar { get; private set; }

        /// <summary>
        /// Slot
        /// </summary>
        [JsonProperty]
        public int Slot { get; private set; }

        /// <summary>
        /// Level
        /// </summary>
        [JsonProperty]
        public int Level { get; private set; }

        /// <summary>
        /// Order
        /// </summary>
        [JsonProperty]
        public int Order { get; private set; }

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
        /// Description
        /// </summary>
        [JsonProperty]
        public string Description { get; private set; }

        /// <summary>
        /// Quality
        /// </summary>
        [JsonProperty]
        public int Quality { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (HeroAbility exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class HeroAbilityConfig : Config<HeroAbility>
    {
    }

    /// <summary>
    /// export excel HeroAbility data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config HeroAbilityConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, HeroAbility> heroAbilityConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static HeroAbility propHeroAbilityById(int nId)
        {
            HeroAbility data;
            if (!heroAbilityConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(HeroAbility).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}