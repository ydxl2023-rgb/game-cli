using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FightModelSkill
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// SkillIDs
        /// </summary>
        [JsonProperty]
        public List<int> SkillIDs { get; private set; }

        /// <summary>
        /// BasicSkillID
        /// </summary>
        [JsonProperty]
        public int BasicSkillID { get; private set; }

        /// <summary>
        /// InitialBuffIDs
        /// </summary>
        [JsonProperty]
        public List<int> InitialBuffIDs { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FightModelSkill exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FightModelSkillConfig : Config<FightModelSkill>
    {
    }

    /// <summary>
    /// export excel FightModelSkill data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FightModelSkillConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FightModelSkill> fightModelSkillConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FightModelSkill propFightModelSkillById(int nId)
        {
            FightModelSkill data;
            if (!fightModelSkillConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FightModelSkill).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}