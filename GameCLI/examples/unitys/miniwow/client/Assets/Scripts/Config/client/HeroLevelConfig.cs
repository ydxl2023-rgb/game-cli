using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class HeroLevel
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// LevelGroup
        /// </summary>
        [JsonProperty]
        public int LevelGroup { get; private set; }

        /// <summary>
        /// Level
        /// </summary>
        [JsonProperty]
        public int Level { get; private set; }

        /// <summary>
        /// CostValue
        /// </summary>
        [JsonProperty]
        public int CostValue { get; private set; }

        /// <summary>
        /// AttributeIDs
        /// </summary>
        [JsonProperty]
        public List<int> AttributeIDs { get; private set; }

        /// <summary>
        /// Values
        /// </summary>
        [JsonProperty]
        public List<int> Values { get; private set; }

        /// <summary>
        /// CostID
        /// </summary>
        [JsonProperty]
        public int CostID { get; private set; }

        /// <summary>
        /// NeedBuildingType
        /// </summary>
        [JsonProperty]
        public int NeedBuildingType { get; private set; }

        /// <summary>
        /// NeedBuildingLevel
        /// </summary>
        [JsonProperty]
        public int NeedBuildingLevel { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (HeroLevel exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class HeroLevelConfig : Config<HeroLevel>
    {
    }

    /// <summary>
    /// export excel HeroLevel data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config HeroLevelConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, HeroLevel> heroLevelConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static HeroLevel propHeroLevelById(int nId)
        {
            HeroLevel data;
            if (!heroLevelConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(HeroLevel).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}