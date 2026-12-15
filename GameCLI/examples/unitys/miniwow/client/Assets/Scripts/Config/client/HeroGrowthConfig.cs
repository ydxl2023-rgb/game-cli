using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class HeroGrowth
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Quality
        /// </summary>
        [JsonProperty]
        public int Quality { get; private set; }

        /// <summary>
        /// Sort
        /// </summary>
        [JsonProperty]
        public int Sort { get; private set; }

        /// <summary>
        /// ChipID
        /// </summary>
        [JsonProperty]
        public int ChipID { get; private set; }

        /// <summary>
        /// GeneralFragment
        /// </summary>
        [JsonProperty]
        public int GeneralFragment { get; private set; }

        /// <summary>
        /// UnlockChip
        /// </summary>
        [JsonProperty]
        public int UnlockChip { get; private set; }

        /// <summary>
        /// TranslateChip
        /// </summary>
        [JsonProperty]
        public int TranslateChip { get; private set; }

        /// <summary>
        /// InitStar
        /// </summary>
        [JsonProperty]
        public int InitStar { get; private set; }

        /// <summary>
        /// MaxStar
        /// </summary>
        [JsonProperty]
        public int MaxStar { get; private set; }

        /// <summary>
        /// StarGroup
        /// </summary>
        [JsonProperty]
        public int StarGroup { get; private set; }

        /// <summary>
        /// LevelGroup
        /// </summary>
        [JsonProperty]
        public int LevelGroup { get; private set; }

        /// <summary>
        /// MaxLevel
        /// </summary>
        [JsonProperty]
        public int MaxLevel { get; private set; }

        /// <summary>
        /// Portrait
        /// </summary>
        [JsonProperty]
        public string Portrait { get; private set; }

        /// <summary>
        /// BodyPortrait
        /// </summary>
        [JsonProperty]
        public string BodyPortrait { get; private set; }

        /// <summary>
        /// ChipIcon
        /// </summary>
        [JsonProperty]
        public string ChipIcon { get; private set; }

        /// <summary>
        /// Limit
        /// </summary>
        [JsonProperty]
        public bool Limit { get; private set; }

        /// <summary>
        /// MaxAttribute
        /// </summary>
        [JsonProperty]
        public List<int> MaxAttribute { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (HeroGrowth exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class HeroGrowthConfig : Config<HeroGrowth>
    {
    }

    /// <summary>
    /// export excel HeroGrowth data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config HeroGrowthConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, HeroGrowth> heroGrowthConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static HeroGrowth propHeroGrowthById(int nId)
        {
            HeroGrowth data;
            if (!heroGrowthConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(HeroGrowth).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}