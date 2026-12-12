using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FightBuff
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// EffectType
        /// </summary>
        [JsonProperty]
        public int EffectType { get; private set; }

        /// <summary>
        /// Value
        /// </summary>
        [JsonProperty]
        public int Value { get; private set; }

        /// <summary>
        /// AttributeID
        /// </summary>
        [JsonProperty]
        public int AttributeID { get; private set; }

        /// <summary>
        /// BuffID
        /// </summary>
        [JsonProperty]
        public int BuffID { get; private set; }

        /// <summary>
        /// Round
        /// </summary>
        [JsonProperty]
        public int Round { get; private set; }

        /// <summary>
        /// Rate
        /// </summary>
        [JsonProperty]
        public int Rate { get; private set; }

        /// <summary>
        /// Stack
        /// </summary>
        [JsonProperty]
        public int Stack { get; private set; }

        /// <summary>
        /// DmgFactor
        /// </summary>
        [JsonProperty]
        public int DmgFactor { get; private set; }

        /// <summary>
        /// Factor
        /// </summary>
        [JsonProperty]
        public int Factor { get; private set; }

        /// <summary>
        /// Factor1
        /// </summary>
        [JsonProperty]
        public int Factor1 { get; private set; }

        /// <summary>
        /// Factor2
        /// </summary>
        [JsonProperty]
        public int Factor2 { get; private set; }

        /// <summary>
        /// HpPctLimit
        /// </summary>
        [JsonProperty]
        public int HpPctLimit { get; private set; }

        /// <summary>
        /// UpFactor
        /// </summary>
        [JsonProperty]
        public int UpFactor { get; private set; }

        /// <summary>
        /// UpFactorCount
        /// </summary>
        [JsonProperty]
        public int UpFactorCount { get; private set; }

        /// <summary>
        /// Limit
        /// </summary>
        [JsonProperty]
        public int Limit { get; private set; }

        /// <summary>
        /// FactorValues
        /// </summary>
        [JsonProperty]
        public List<int> FactorValues { get; private set; }

        /// <summary>
        /// BuffType
        /// </summary>
        [JsonProperty]
        public int BuffType { get; private set; }

        /// <summary>
        /// BuffState
        /// </summary>
        [JsonProperty]
        public int BuffState { get; private set; }

        /// <summary>
        /// FinishType
        /// </summary>
        [JsonProperty]
        public int FinishType { get; private set; }

        /// <summary>
        /// FinishNum
        /// </summary>
        [JsonProperty]
        public int FinishNum { get; private set; }

        /// <summary>
        /// MutexGroup
        /// </summary>
        [JsonProperty]
        public int MutexGroup { get; private set; }

        /// <summary>
        /// MutexPriority
        /// </summary>
        [JsonProperty]
        public int MutexPriority { get; private set; }

        /// <summary>
        /// TriggerType
        /// </summary>
        [JsonProperty]
        public int TriggerType { get; private set; }

        /// <summary>
        /// TriggerCondition
        /// </summary>
        [JsonProperty]
        public int TriggerCondition { get; private set; }

        /// <summary>
        /// TriggerValue
        /// </summary>
        [JsonProperty]
        public int TriggerValue { get; private set; }

        /// <summary>
        /// TriggerState
        /// </summary>
        [JsonProperty]
        public int TriggerState { get; private set; }

        /// <summary>
        /// MaxStack
        /// </summary>
        [JsonProperty]
        public int MaxStack { get; private set; }

        /// <summary>
        /// AddType
        /// </summary>
        [JsonProperty]
        public int AddType { get; private set; }

        /// <summary>
        /// RoundReduce
        /// </summary>
        [JsonProperty]
        public int RoundReduce { get; private set; }

        /// <summary>
        /// PlayID
        /// </summary>
        [JsonProperty]
        public int PlayID { get; private set; }

        /// <summary>
        /// ShowID
        /// </summary>
        [JsonProperty]
        public int ShowID { get; private set; }

        /// <summary>
        /// EffectStack
        /// </summary>
        [JsonProperty]
        public int EffectStack { get; private set; }

        /// <summary>
        /// TargetBuffID
        /// </summary>
        [JsonProperty]
        public int TargetBuffID { get; private set; }

        /// <summary>
        /// AddBuffID
        /// </summary>
        [JsonProperty]
        public int AddBuffID { get; private set; }

        /// <summary>
        /// Mutex
        /// </summary>
        [JsonProperty]
        public bool Mutex { get; private set; }

        /// <summary>
        /// CanAddStack
        /// </summary>
        [JsonProperty]
        public bool CanAddStack { get; private set; }

        /// <summary>
        /// CanDispel
        /// </summary>
        [JsonProperty]
        public bool CanDispel { get; private set; }

        /// <summary>
        /// BuffIDs
        /// </summary>
        [JsonProperty]
        public List<int> BuffIDs { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FightBuff exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FightBuffConfig : Config<FightBuff>
    {
    }

    /// <summary>
    /// export excel FightBuff data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FightBuffConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FightBuff> fightBuffConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FightBuff propFightBuffById(int nId)
        {
            FightBuff data;
            if (!fightBuffConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FightBuff).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}