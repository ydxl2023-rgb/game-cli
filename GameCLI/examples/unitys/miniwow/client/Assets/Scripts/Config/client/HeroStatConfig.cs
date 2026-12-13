using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class HeroStat
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Section
        /// </summary>
        [JsonProperty]
        public int Section { get; private set; }

        /// <summary>
        /// Position
        /// </summary>
        [JsonProperty]
        public int Position { get; private set; }

        /// <summary>
        /// SourceID
        /// </summary>
        [JsonProperty]
        public int SourceID { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// Description
        /// </summary>
        [JsonProperty]
        public string Description { get; private set; }

        /// <summary>
        /// Icon
        /// </summary>
        [JsonProperty]
        public string Icon { get; private set; }

        /// <summary>
        /// DataType
        /// </summary>
        [JsonProperty]
        public int DataType { get; private set; }

        /// <summary>
        /// Addition
        /// </summary>
        [JsonProperty]
        public int Addition { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (HeroStat exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class HeroStatConfig : Config<HeroStat>
    {
    }

    /// <summary>
    /// export excel HeroStat data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config HeroStatConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, HeroStat> heroStatConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static HeroStat propHeroStatById(int nId)
        {
            HeroStat data;
            if (!heroStatConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(HeroStat).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}