using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class HeroSkillMap
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// HeroID
        /// </summary>
        [JsonProperty]
        public int HeroID { get; private set; }

        /// <summary>
        /// Star
        /// </summary>
        [JsonProperty]
        public int Star { get; private set; }

        /// <summary>
        /// Skills
        /// </summary>
        [JsonProperty]
        public List<int> Skills { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (HeroSkillMap exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class HeroSkillMapConfig : Config<HeroSkillMap>
    {
    }

    /// <summary>
    /// export excel HeroSkillMap data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config HeroSkillMapConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, HeroSkillMap> heroSkillMapConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static HeroSkillMap propHeroSkillMapById(int nId)
        {
            HeroSkillMap data;
            if (!heroSkillMapConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(HeroSkillMap).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}