using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ManorPlunder
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// DiamondId
        /// </summary>
        [JsonProperty]
        public int DiamondId { get; private set; }

        /// <summary>
        /// KickPrice
        /// </summary>
        [JsonProperty]
        public int KickPrice { get; private set; }

        /// <summary>
        /// InsertPrice
        /// </summary>
        [JsonProperty]
        public int InsertPrice { get; private set; }

        /// <summary>
        /// PowerPrice
        /// </summary>
        [JsonProperty]
        public int PowerPrice { get; private set; }

        /// <summary>
        /// LootOpenLevelLimit
        /// </summary>
        [JsonProperty]
        public int LootOpenLevelLimit { get; private set; }

        /// <summary>
        /// StrangerRange
        /// </summary>
        [JsonProperty]
        public int StrangerRange { get; private set; }

        /// <summary>
        /// SearchTimes
        /// </summary>
        [JsonProperty]
        public int SearchTimes { get; private set; }

        /// <summary>
        /// TopEnemyQuantitativeLimitation
        /// </summary>
        [JsonProperty]
        public int TopEnemyQuantitativeLimitation { get; private set; }

        /// <summary>
        /// EnemyExpired
        /// </summary>
        [JsonProperty]
        public int EnemyExpired { get; private set; }

        /// <summary>
        /// RecordMax
        /// </summary>
        [JsonProperty]
        public int RecordMax { get; private set; }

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
        /// HelpLimitTime
        /// </summary>
        [JsonProperty]
        public int HelpLimitTime { get; private set; }

        /// <summary>
        /// ResHelpMax
        /// </summary>
        [JsonProperty]
        public int ResHelpMax { get; private set; }

        /// <summary>
        /// HelperLimit
        /// </summary>
        [JsonProperty]
        public int HelperLimit { get; private set; }

        /// <summary>
        /// KickCardProtect
        /// </summary>
        [JsonProperty]
        public int KickCardProtect { get; private set; }

        /// <summary>
        /// InsertCardProtect
        /// </summary>
        [JsonProperty]
        public int InsertCardProtect { get; private set; }

        /// <summary>
        /// InsertNoProtectTime
        /// </summary>
        [JsonProperty]
        public int InsertNoProtectTime { get; private set; }

        /// <summary>
        /// InsertCardRestLimit
        /// </summary>
        [JsonProperty]
        public int InsertCardRestLimit { get; private set; }

        /// <summary>
        /// KickCardRestLimit
        /// </summary>
        [JsonProperty]
        public int KickCardRestLimit { get; private set; }

        /// <summary>
        /// PowerCard
        /// </summary>
        [JsonProperty]
        public int PowerCard { get; private set; }

        /// <summary>
        /// KickCard
        /// </summary>
        [JsonProperty]
        public int KickCard { get; private set; }

        /// <summary>
        /// InsertCard
        /// </summary>
        [JsonProperty]
        public int InsertCard { get; private set; }

        /// <summary>
        /// ResChallengeDuration
        /// </summary>
        [JsonProperty]
        public int ResChallengeDuration { get; private set; }

        /// <summary>
        /// ResChallengeDefaultPosition
        /// </summary>
        [JsonProperty]
        public int ResChallengeDefaultPosition { get; private set; }

        /// <summary>
        /// StrangerMins
        /// </summary>
        [JsonProperty]
        public List<int> StrangerMins { get; private set; }

        /// <summary>
        /// StrangerMaxs
        /// </summary>
        [JsonProperty]
        public List<int> StrangerMaxs { get; private set; }

        /// <summary>
        /// RobMins
        /// </summary>
        [JsonProperty]
        public List<int> RobMins { get; private set; }

        /// <summary>
        /// RobMaxs
        /// </summary>
        [JsonProperty]
        public List<int> RobMaxs { get; private set; }

        /// <summary>
        /// RobRates
        /// </summary>
        [JsonProperty]
        public List<int> RobRates { get; private set; }

        /// <summary>
        /// NoDiffYieldTypes
        /// </summary>
        [JsonProperty]
        public List<int> NoDiffYieldTypes { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ManorPlunder exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ManorPlunderConfig : Config<ManorPlunder>
    {
    }

    /// <summary>
    /// export excel ManorPlunder data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ManorPlunderConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ManorPlunder> manorPlunderConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ManorPlunder propManorPlunderById(int nId)
        {
            ManorPlunder data;
            if (!manorPlunderConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ManorPlunder).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}