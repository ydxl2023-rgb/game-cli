using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ArenaSetting
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// UnlockTaskID
        /// </summary>
        [JsonProperty]
        public int UnlockTaskID { get; private set; }

        /// <summary>
        /// TicketItemID
        /// </summary>
        [JsonProperty]
        public int TicketItemID { get; private set; }

        /// <summary>
        /// TokenItemID
        /// </summary>
        [JsonProperty]
        public int TokenItemID { get; private set; }

        /// <summary>
        /// RefreshItemID
        /// </summary>
        [JsonProperty]
        public int RefreshItemID { get; private set; }

        /// <summary>
        /// RefreshItemNum
        /// </summary>
        [JsonProperty]
        public int RefreshItemNum { get; private set; }

        /// <summary>
        /// InitialPoints
        /// </summary>
        [JsonProperty]
        public int InitialPoints { get; private set; }

        /// <summary>
        /// LockSeconds
        /// </summary>
        [JsonProperty]
        public int LockSeconds { get; private set; }

        /// <summary>
        /// TeamSize
        /// </summary>
        [JsonProperty]
        public int TeamSize { get; private set; }

        /// <summary>
        /// OpponentCount
        /// </summary>
        [JsonProperty]
        public int OpponentCount { get; private set; }

        /// <summary>
        /// FightRuleID
        /// </summary>
        [JsonProperty]
        public int FightRuleID { get; private set; }

        /// <summary>
        /// ActionGap
        /// </summary>
        [JsonProperty]
        public float ActionGap { get; private set; }

        /// <summary>
        /// WalkSeconds
        /// </summary>
        [JsonProperty]
        public float WalkSeconds { get; private set; }

        /// <summary>
        /// WaitSeconds
        /// </summary>
        [JsonProperty]
        public float WaitSeconds { get; private set; }

        /// <summary>
        /// Speedup
        /// </summary>
        [JsonProperty]
        public float Speedup { get; private set; }

        /// <summary>
        /// PreviewItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> PreviewItemIDs { get; private set; }

        /// <summary>
        /// Limit
        /// </summary>
        [JsonProperty]
        public int Limit { get; private set; }

        /// <summary>
        /// DayBuyLimit
        /// </summary>
        [JsonProperty]
        public int DayBuyLimit { get; private set; }

        /// <summary>
        /// OnceBuyNum
        /// </summary>
        [JsonProperty]
        public int OnceBuyNum { get; private set; }

        /// <summary>
        /// CostItemID
        /// </summary>
        [JsonProperty]
        public int CostItemID { get; private set; }

        /// <summary>
        /// CostItemNum
        /// </summary>
        [JsonProperty]
        public int CostItemNum { get; private set; }

        /// <summary>
        /// VictoryBasePoints
        /// </summary>
        [JsonProperty]
        public int VictoryBasePoints { get; private set; }

        /// <summary>
        /// DefeatBasePoints
        /// </summary>
        [JsonProperty]
        public int DefeatBasePoints { get; private set; }

        /// <summary>
        /// MaxRound
        /// </summary>
        [JsonProperty]
        public int MaxRound { get; private set; }

        /// <summary>
        /// VictoryItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> VictoryItemIDs { get; private set; }

        /// <summary>
        /// VictoryAmounts
        /// </summary>
        [JsonProperty]
        public List<int> VictoryAmounts { get; private set; }

        /// <summary>
        /// DefeatItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> DefeatItemIDs { get; private set; }

        /// <summary>
        /// DefeatAmounts
        /// </summary>
        [JsonProperty]
        public List<int> DefeatAmounts { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ArenaSetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ArenaSettingConfig : Config<ArenaSetting>
    {
    }

    /// <summary>
    /// export excel ArenaSetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ArenaSettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ArenaSetting> arenaSettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ArenaSetting propArenaSettingById(int nId)
        {
            ArenaSetting data;
            if (!arenaSettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ArenaSetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}