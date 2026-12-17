using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ManorCampaignGlobal
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// InitManorBattleID
        /// </summary>
        [JsonProperty]
        public int InitManorBattleID { get; private set; }

        /// <summary>
        /// BattlePlayerNum
        /// </summary>
        [JsonProperty]
        public int BattlePlayerNum { get; private set; }

        /// <summary>
        /// BattleWaitTime
        /// </summary>
        [JsonProperty]
        public int BattleWaitTime { get; private set; }

        /// <summary>
        /// BattleMaxRound
        /// </summary>
        [JsonProperty]
        public int BattleMaxRound { get; private set; }

        /// <summary>
        /// BattleHelpTimesLimit
        /// </summary>
        [JsonProperty]
        public int BattleHelpTimesLimit { get; private set; }

        /// <summary>
        /// BattleRecordLimit
        /// </summary>
        [JsonProperty]
        public int BattleRecordLimit { get; private set; }

        /// <summary>
        /// BattleLevelRankMinReq
        /// </summary>
        [JsonProperty]
        public int BattleLevelRankMinReq { get; private set; }

        /// <summary>
        /// BattleCardRate
        /// </summary>
        [JsonProperty]
        public int BattleCardRate { get; private set; }

        /// <summary>
        /// BattleCardLimit
        /// </summary>
        [JsonProperty]
        public int BattleCardLimit { get; private set; }

        /// <summary>
        /// PowerCard
        /// </summary>
        [JsonProperty]
        public int PowerCard { get; private set; }

        /// <summary>
        /// WarCard
        /// </summary>
        [JsonProperty]
        public int WarCard { get; private set; }

        /// <summary>
        /// FightRuleID
        /// </summary>
        [JsonProperty]
        public int FightRuleID { get; private set; }

        /// <summary>
        /// TeamSize
        /// </summary>
        [JsonProperty]
        public int TeamSize { get; private set; }

        /// <summary>
        /// WaveMonsters
        /// </summary>
        [JsonProperty]
        public List<int> WaveMonsters { get; private set; }

        /// <summary>
        /// ActionGap
        /// </summary>
        [JsonProperty]
        public float ActionGap { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ManorCampaignGlobal exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ManorCampaignGlobalConfig : Config<ManorCampaignGlobal>
    {
    }

    /// <summary>
    /// export excel ManorCampaignGlobal data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ManorCampaignGlobalConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ManorCampaignGlobal> manorCampaignGlobalConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ManorCampaignGlobal propManorCampaignGlobalById(int nId)
        {
            ManorCampaignGlobal data;
            if (!manorCampaignGlobalConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ManorCampaignGlobal).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}