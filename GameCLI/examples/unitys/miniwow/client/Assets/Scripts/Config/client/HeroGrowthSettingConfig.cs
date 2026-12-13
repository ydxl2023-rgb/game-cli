using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class HeroGrowthSetting
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// HuntingExperienceVersion
        /// </summary>
        [JsonProperty]
        public int HuntingExperienceVersion { get; private set; }

        /// <summary>
        /// ZeroMonsterExperience
        /// </summary>
        [JsonProperty]
        public int ZeroMonsterExperience { get; private set; }

        /// <summary>
        /// NeedBuildingVillageType
        /// </summary>
        [JsonProperty]
        public int NeedBuildingVillageType { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (HeroGrowthSetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class HeroGrowthSettingConfig : Config<HeroGrowthSetting>
    {
    }

    /// <summary>
    /// export excel HeroGrowthSetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config HeroGrowthSettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, HeroGrowthSetting> heroGrowthSettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static HeroGrowthSetting propHeroGrowthSettingById(int nId)
        {
            HeroGrowthSetting data;
            if (!heroGrowthSettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(HeroGrowthSetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}