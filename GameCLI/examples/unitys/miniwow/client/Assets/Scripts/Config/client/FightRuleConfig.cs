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