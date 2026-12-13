using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FightRule
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Version
        /// </summary>
        [JsonProperty]
        public int Version { get; private set; }

        /// <summary>
        /// WinsNeeded
        /// </summary>
        [JsonProperty]
        public int WinsNeeded { get; private set; }

        /// <summary>
        /// RewardItemID
        /// </summary>
        [JsonProperty]
        public int RewardItemID { get; private set; }

        /// <summary>
        /// RewardAmount
        /// </summary>
        [JsonProperty]
        public int RewardAmount { get; private set; }

        /// <summary>
        /// ExtraRewardItemID
        /// </summary>
        [JsonProperty]
        public int ExtraRewardItemID { get; private set; }

        /// <summary>
        /// ExtraRewardAmount
        /// </summary>
        [JsonProperty]
        public int ExtraRewardAmount { get; private set; }

        /// <summary>
        /// HealthInput
        /// </summary>
        [JsonProperty]
        public int HealthInput { get; private set; }

        /// <summary>
        /// HealthOutput
        /// </summary>
        [JsonProperty]
        public int HealthOutput { get; private set; }

        /// <summary>
        /// AttackInput
        /// </summary>
        [JsonProperty]
        public int AttackInput { get; private set; }

        /// <summary>
        /// AttackOutput
        /// </summary>
        [JsonProperty]
        public int AttackOutput { get; private set; }

        /// <summary>
        /// ArmorInput
        /// </summary>
        [JsonProperty]
        public int ArmorInput { get; private set; }

        /// <summary>
        /// ArmorOutput
        /// </summary>
        [JsonProperty]
        public int ArmorOutput { get; private set; }

        /// <summary>
        /// ArmorDenominator
        /// </summary>
        [JsonProperty]
        public int ArmorDenominator { get; private set; }

        /// <summary>
        /// BasisPoints
        /// </summary>
        [JsonProperty]
        public int BasisPoints { get; private set; }

        /// <summary>
        /// MaxRounds
        /// </summary>
        [JsonProperty]
        public int MaxRounds { get; private set; }

        /// <summary>
        /// BlockDamageBps
        /// </summary>
        [JsonProperty]
        public int BlockDamageBps { get; private set; }

        /// <summary>
        /// RegularRewardPolicy
        /// </summary>
        [JsonProperty]
        public int RegularRewardPolicy { get; private set; }

        /// <summary>
        /// RoomPath
        /// </summary>
        [JsonProperty]
        public string RoomPath { get; private set; }

        /// <summary>
        /// RewardItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> RewardItemIDs { get; private set; }

        /// <summary>
        /// RewardAmounts
        /// </summary>
        [JsonProperty]
        public List<int> RewardAmounts { get; private set; }

        /// <summary>
        /// OrderVersion
        /// </summary>
        [JsonProperty]
        public int OrderVersion { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FightRule exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FightRuleConfig : Config<FightRule>
    {
    }

    /// <summary>
    /// export excel FightRule data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FightRuleConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FightRule> fightRuleConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FightRule propFightRuleById(int nId)
        {
            FightRule data;
            if (!fightRuleConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FightRule).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}