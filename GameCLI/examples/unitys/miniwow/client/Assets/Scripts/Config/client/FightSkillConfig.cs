using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FightSkill
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// SkillType
        /// </summary>
        [JsonProperty]
        public int SkillType { get; private set; }

        /// <summary>
        /// Cooldown
        /// </summary>
        [JsonProperty]
        public int Cooldown { get; private set; }

        /// <summary>
        /// InitCooldown
        /// </summary>
        [JsonProperty]
        public int InitCooldown { get; private set; }

        /// <summary>
        /// Order
        /// </summary>
        [JsonProperty]
        public int Order { get; private set; }

        /// <summary>
        /// AddAct
        /// </summary>
        [JsonProperty]
        public int AddAct { get; private set; }

        /// <summary>
        /// TriggerType
        /// </summary>
        [JsonProperty]
        public int TriggerType { get; private set; }

        /// <summary>
        /// TriggerNum
        /// </summary>
        [JsonProperty]
        public int TriggerNum { get; private set; }

        /// <summary>
        /// TargetType
        /// </summary>
        [JsonProperty]
        public int TargetType { get; private set; }

        /// <summary>
        /// TargetNum
        /// </summary>
        [JsonProperty]
        public int TargetNum { get; private set; }

        /// <summary>
        /// PlayID
        /// </summary>
        [JsonProperty]
        public int PlayID { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// TriggerPercent
        /// </summary>
        [JsonProperty]
        public bool TriggerPercent { get; private set; }

        /// <summary>
        /// TargetIDs
        /// </summary>
        [JsonProperty]
        public List<int> TargetIDs { get; private set; }

        /// <summary>
        /// EffectIDs
        /// </summary>
        [JsonProperty]
        public List<int> EffectIDs { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FightSkill exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FightSkillConfig : Config<FightSkill>
    {
    }

    /// <summary>
    /// export excel FightSkill data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FightSkillConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FightSkill> fightSkillConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FightSkill propFightSkillById(int nId)
        {
            FightSkill data;
            if (!fightSkillConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FightSkill).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}