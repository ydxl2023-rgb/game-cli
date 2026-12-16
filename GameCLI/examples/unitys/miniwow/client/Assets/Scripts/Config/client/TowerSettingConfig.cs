using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class TowerSetting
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
        /// KeyItemID
        /// </summary>
        [JsonProperty]
        public int KeyItemID { get; private set; }

        /// <summary>
        /// KeyCost
        /// </summary>
        [JsonProperty]
        public int KeyCost { get; private set; }

        /// <summary>
        /// Limit
        /// </summary>
        [JsonProperty]
        public int Limit { get; private set; }

        /// <summary>
        /// RefreshTime
        /// </summary>
        [JsonProperty]
        public int RefreshTime { get; private set; }

        /// <summary>
        /// RefreshNum
        /// </summary>
        [JsonProperty]
        public int RefreshNum { get; private set; }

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
        /// TeamSize
        /// </summary>
        [JsonProperty]
        public int TeamSize { get; private set; }

        /// <summary>
        /// FightRuleID
        /// </summary>
        [JsonProperty]
        public int FightRuleID { get; private set; }

        /// <summary>
        /// MaxRound
        /// </summary>
        [JsonProperty]
        public int MaxRound { get; private set; }

        /// <summary>
        /// DailyResetTime
        /// </summary>
        [JsonProperty]
        public int DailyResetTime { get; private set; }

        /// <summary>
        /// PreviewItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> PreviewItemIDs { get; private set; }

        /// <summary>
        /// WinDraws
        /// </summary>
        [JsonProperty]
        public int WinDraws { get; private set; }

        /// <summary>
        /// SweepDraws
        /// </summary>
        [JsonProperty]
        public int SweepDraws { get; private set; }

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
        /// FirstDungeonID
        /// </summary>
        [JsonProperty]
        public int FirstDungeonID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (TowerSetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class TowerSettingConfig : Config<TowerSetting>
    {
    }

    /// <summary>
    /// export excel TowerSetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config TowerSettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, TowerSetting> towerSettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static TowerSetting propTowerSettingById(int nId)
        {
            TowerSetting data;
            if (!towerSettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(TowerSetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}