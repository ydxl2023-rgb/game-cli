using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RecruitResult
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// InitialStar
        /// </summary>
        [JsonProperty]
        public int InitialStar { get; private set; }

        /// <summary>
        /// ChipID
        /// </summary>
        [JsonProperty]
        public int ChipID { get; private set; }

        /// <summary>
        /// StarCost
        /// </summary>
        [JsonProperty]
        public int StarCost { get; private set; }

        /// <summary>
        /// Approved local fixed-pool weight; not recovered server pool algorithm
        /// </summary>
        [JsonProperty]
        public int RepeatWeight { get; private set; }

        /// <summary>
        /// Approved local duplicate fragment amount from source TranslateChip
        /// </summary>
        [JsonProperty]
        public int DuplicateFragments { get; private set; }

        /// <summary>
        /// Original fragment icon for the actual result hero
        /// </summary>
        [JsonProperty]
        public string ChipIconPath { get; private set; }

        /// <summary>
        /// Original HeroTrade controller icon for the actual result hero
        /// </summary>
        [JsonProperty]
        public string TradeIconPath { get; private set; }

        /// <summary>
        /// Original AutoUse HeroActiveEffect item; 0 means no item mapping
        /// </summary>
        [JsonProperty]
        public int AutoUseItemID { get; private set; }

        /// <summary>
        /// RewardTradeTextID
        /// </summary>
        [JsonProperty]
        public int RewardTradeTextID { get; private set; }

        /// <summary>
        /// RewardQualityIconPath
        /// </summary>
        [JsonProperty]
        public string RewardQualityIconPath { get; private set; }

        /// <summary>
        /// RewardSkillTextIDs
        /// </summary>
        [JsonProperty]
        public List<int> RewardSkillTextIDs { get; private set; }

        /// <summary>
        /// RewardSkillIconPaths
        /// </summary>
        [JsonProperty]
        public List<string> RewardSkillIconPaths { get; private set; }

        /// <summary>
        /// RewardSkillUnlockStars
        /// </summary>
        [JsonProperty]
        public List<int> RewardSkillUnlockStars { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (RecruitResult exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RecruitResultConfig : Config<RecruitResult>
    {
    }

    /// <summary>
    /// export excel RecruitResult data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RecruitResultConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RecruitResult> recruitResultConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RecruitResult propRecruitResultById(int nId)
        {
            RecruitResult data;
            if (!recruitResultConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RecruitResult).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}