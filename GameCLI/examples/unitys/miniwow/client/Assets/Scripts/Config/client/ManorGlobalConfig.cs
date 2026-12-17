using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ManorGlobal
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
        /// AuraUnlockTaskID
        /// </summary>
        [JsonProperty]
        public int AuraUnlockTaskID { get; private set; }

        /// <summary>
        /// ResMax
        /// </summary>
        [JsonProperty]
        public int ResMax { get; private set; }

        /// <summary>
        /// ResProtect
        /// </summary>
        [JsonProperty]
        public int ResProtect { get; private set; }

        /// <summary>
        /// RefreshItem
        /// </summary>
        [JsonProperty]
        public int RefreshItem { get; private set; }

        /// <summary>
        /// RefreshCostA
        /// </summary>
        [JsonProperty]
        public float RefreshCostA { get; private set; }

        /// <summary>
        /// RefreshItemPrice
        /// </summary>
        [JsonProperty]
        public int RefreshItemPrice { get; private set; }

        /// <summary>
        /// FreeRefreshInterval
        /// </summary>
        [JsonProperty]
        public int FreeRefreshInterval { get; private set; }

        /// <summary>
        /// StopRefreshOfflineTime
        /// </summary>
        [JsonProperty]
        public int StopRefreshOfflineTime { get; private set; }

        /// <summary>
        /// Resources
        /// </summary>
        [JsonProperty]
        public List<int> Resources { get; private set; }

        /// <summary>
        /// LvResources
        /// </summary>
        [JsonProperty]
        public List<int> LvResources { get; private set; }

        /// <summary>
        /// Fatigue
        /// </summary>
        [JsonProperty]
        public int Fatigue { get; private set; }

        /// <summary>
        /// ResAutoRefresh
        /// </summary>
        [JsonProperty]
        public int ResAutoRefresh { get; private set; }

        /// <summary>
        /// DefaultWorkerTemplate
        /// </summary>
        [JsonProperty]
        public int DefaultWorkerTemplate { get; private set; }

        /// <summary>
        /// MaxPullSpeedParameter
        /// </summary>
        [JsonProperty]
        public int MaxPullSpeedParameter { get; private set; }

        /// <summary>
        /// SpeedMax
        /// </summary>
        [JsonProperty]
        public int SpeedMax { get; private set; }

        /// <summary>
        /// SpeedMin
        /// </summary>
        [JsonProperty]
        public float SpeedMin { get; private set; }

        /// <summary>
        /// CarryResourceTrapTime
        /// </summary>
        [JsonProperty]
        public int CarryResourceTrapTime { get; private set; }

        /// <summary>
        /// WorkerDefaultMaxLevel
        /// </summary>
        [JsonProperty]
        public int WorkerDefaultMaxLevel { get; private set; }

        /// <summary>
        /// CancelMinNumOfWorker
        /// </summary>
        [JsonProperty]
        public int CancelMinNumOfWorker { get; private set; }

        /// <summary>
        /// TalentBaseCoe
        /// </summary>
        [JsonProperty]
        public float TalentBaseCoe { get; private set; }

        /// <summary>
        /// InitWorkerNum
        /// </summary>
        [JsonProperty]
        public int InitWorkerNum { get; private set; }

        /// <summary>
        /// WokerExpItem
        /// </summary>
        [JsonProperty]
        public int WokerExpItem { get; private set; }

        /// <summary>
        /// EqualPowerSpeed
        /// </summary>
        [JsonProperty]
        public int EqualPowerSpeed { get; private set; }

        /// <summary>
        /// StoneOutputLvLimit
        /// </summary>
        [JsonProperty]
        public int StoneOutputLvLimit { get; private set; }

        /// <summary>
        /// StoneThresholds
        /// </summary>
        [JsonProperty]
        public List<int> StoneThresholds { get; private set; }

        /// <summary>
        /// StoneRates
        /// </summary>
        [JsonProperty]
        public List<int> StoneRates { get; private set; }

        /// <summary>
        /// StoneType
        /// </summary>
        [JsonProperty]
        public int StoneType { get; private set; }

        /// <summary>
        /// WoodItems
        /// </summary>
        [JsonProperty]
        public List<int> WoodItems { get; private set; }

        /// <summary>
        /// InitResourceIDs
        /// </summary>
        [JsonProperty]
        public List<int> InitResourceIDs { get; private set; }

        /// <summary>
        /// InitPositions
        /// </summary>
        [JsonProperty]
        public List<int> InitPositions { get; private set; }

        /// <summary>
        /// FatigueThresholds
        /// </summary>
        [JsonProperty]
        public List<int> FatigueThresholds { get; private set; }

        /// <summary>
        /// FatigueRates
        /// </summary>
        [JsonProperty]
        public List<int> FatigueRates { get; private set; }

        /// <summary>
        /// BuyItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> BuyItemIDs { get; private set; }

        /// <summary>
        /// BuyCosts
        /// </summary>
        [JsonProperty]
        public List<int> BuyCosts { get; private set; }

        /// <summary>
        /// BuyAdds
        /// </summary>
        [JsonProperty]
        public List<int> BuyAdds { get; private set; }

        /// <summary>
        /// FatigueItemID
        /// </summary>
        [JsonProperty]
        public int FatigueItemID { get; private set; }

        /// <summary>
        /// FatigueCost
        /// </summary>
        [JsonProperty]
        public int FatigueCost { get; private set; }

        /// <summary>
        /// FatigueAdd
        /// </summary>
        [JsonProperty]
        public int FatigueAdd { get; private set; }

        /// <summary>
        /// AuraAttrs
        /// </summary>
        [JsonProperty]
        public List<int> AuraAttrs { get; private set; }

        /// <summary>
        /// AuraTotalResources
        /// </summary>
        [JsonProperty]
        public List<int> AuraTotalResources { get; private set; }

        /// <summary>
        /// AuraShowResources
        /// </summary>
        [JsonProperty]
        public List<int> AuraShowResources { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ManorGlobal exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ManorGlobalConfig : Config<ManorGlobal>
    {
    }

    /// <summary>
    /// export excel ManorGlobal data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ManorGlobalConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ManorGlobal> manorGlobalConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ManorGlobal propManorGlobalById(int nId)
        {
            ManorGlobal data;
            if (!manorGlobalConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ManorGlobal).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}