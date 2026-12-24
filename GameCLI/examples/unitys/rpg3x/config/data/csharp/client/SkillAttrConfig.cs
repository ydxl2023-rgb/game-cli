using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class SkillAttr
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Level
        /// </summary>
        [JsonProperty]
        public int Level { get; private set; }

        /// <summary>
        /// GroupId
        /// </summary>
        [JsonProperty]
        public int GroupId { get; private set; }

        /// <summary>
        /// Desc
        /// </summary>
        [JsonProperty]
        public int Desc { get; private set; }

        /// <summary>
        /// UpgradeConds
        /// </summary>
        [JsonProperty]
        public string UpgradeConds { get; private set; }

        /// <summary>
        /// Passives (JSON)
        /// </summary>
        [JsonProperty]
        public string Passives { get; private set; }

        /// <summary>
        /// Cost (JSON)
        /// </summary>
        [JsonProperty]
        public string Cost { get; private set; }

        /// <summary>
        /// Target
        /// </summary>
        [JsonProperty]
        public int Target { get; private set; }

        /// <summary>
        /// cd
        /// </summary>
        [JsonProperty]
        public double cd { get; private set; }

        /// <summary>
        /// Gcd
        /// </summary>
        [JsonProperty]
        public string Gcd { get; private set; }

        /// <summary>
        /// CastTime
        /// </summary>
        [JsonProperty]
        public string CastTime { get; private set; }

        /// <summary>
        /// MinCastDistance
        /// </summary>
        [JsonProperty]
        public int MinCastDistance { get; private set; }

        /// <summary>
        /// MaxCastDistance
        /// </summary>
        [JsonProperty]
        public int MaxCastDistance { get; private set; }

        /// <summary>
        /// CheckType
        /// </summary>
        [JsonProperty]
        public int CheckType { get; private set; }

        /// <summary>
        /// Angle
        /// </summary>
        [JsonProperty]
        public int Angle { get; private set; }

        /// <summary>
        /// CheckCount
        /// </summary>
        [JsonProperty]
        public int CheckCount { get; private set; }

        /// <summary>
        /// SubSkillIds
        /// </summary>
        [JsonProperty]
        public string SubSkillIds { get; private set; }

        /// <summary>
        /// DamageRate
        /// </summary>
        [JsonProperty]
        public double DamageRate { get; private set; }

        /// <summary>
        /// Value
        /// </summary>
        [JsonProperty]
        public string Value { get; private set; }

        /// <summary>
        /// Momentarys (JSON)
        /// </summary>
        [JsonProperty]
        public string Momentarys { get; private set; }

        /// <summary>
        /// FrameEffects (JSON)
        /// </summary>
        [JsonProperty]
        public string FrameEffects { get; private set; }

        /// <summary>
        /// Effects (JSON)
        /// </summary>
        [JsonProperty]
        public string Effects { get; private set; }

        /// <summary>
        /// Version
        /// </summary>
        [JsonProperty]
        public string Version { get; private set; }

        /// <summary>
        /// MissingFields
        /// </summary>
        [JsonProperty]
        public string MissingFields { get; private set; }

        /// <summary>
        /// 坦克伤害仇恨百分比
        /// </summary>
        [JsonProperty]
        public int GuardThreat { get; private set; }

        /// <summary>
        /// 抢回仇恨攻击力倍数
        /// </summary>
        [JsonProperty]
        public int LeadAttack { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (SkillAttr exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class SkillAttrConfig : Config<SkillAttr>
    {
    }

    /// <summary>
    /// export excel SkillAttr data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config SkillAttrConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, SkillAttr> skillAttrConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static SkillAttr propSkillAttrById(int nId)
        {
            SkillAttr data;
            if (!skillAttrConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(SkillAttr).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}