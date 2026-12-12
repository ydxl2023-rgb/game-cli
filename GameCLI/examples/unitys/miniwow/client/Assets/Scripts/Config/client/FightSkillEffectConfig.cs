using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FightSkillEffect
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
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FightSkillEffect exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FightSkillEffectConfig : Config<FightSkillEffect>
    {
    }

    /// <summary>
    /// export excel FightSkillEffect data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FightSkillEffectConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FightSkillEffect> fightSkillEffectConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FightSkillEffect propFightSkillEffectById(int nId)
        {
            FightSkillEffect data;
            if (!fightSkillEffectConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FightSkillEffect).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}