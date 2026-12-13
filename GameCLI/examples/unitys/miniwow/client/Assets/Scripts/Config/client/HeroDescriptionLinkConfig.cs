using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class HeroDescriptionLink
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Href
        /// </summary>
        [JsonProperty]
        public string Href { get; private set; }

        /// <summary>
        /// Description
        /// </summary>
        [JsonProperty]
        public string Description { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (HeroDescriptionLink exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class HeroDescriptionLinkConfig : Config<HeroDescriptionLink>
    {
    }

    /// <summary>
    /// export excel HeroDescriptionLink data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config HeroDescriptionLinkConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, HeroDescriptionLink> heroDescriptionLinkConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static HeroDescriptionLink propHeroDescriptionLinkById(int nId)
        {
            HeroDescriptionLink data;
            if (!heroDescriptionLinkConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(HeroDescriptionLink).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}