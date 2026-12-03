using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FightLane
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// StageID
        /// </summary>
        [JsonProperty]
        public int StageID { get; private set; }

        /// <summary>
        /// Lane
        /// </summary>
        [JsonProperty]
        public int Lane { get; private set; }

        /// <summary>
        /// HeroID
        /// </summary>
        [JsonProperty]
        public int HeroID { get; private set; }

        /// <summary>
        /// MonsterID
        /// </summary>
        [JsonProperty]
        public int MonsterID { get; private set; }

        /// <summary>
        /// HeroDamage
        /// </summary>
        [JsonProperty]
        public int HeroDamage { get; private set; }

        /// <summary>
        /// EnemyHP
        /// </summary>
        [JsonProperty]
        public int EnemyHP { get; private set; }

        /// <summary>
        /// EnemyDamage
        /// </summary>
        [JsonProperty]
        public int EnemyDamage { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// DisplayOrder
        /// </summary>
        [JsonProperty]
        public int DisplayOrder { get; private set; }

        /// <summary>
        /// ActionGap
        /// </summary>
        [JsonProperty]
        public float ActionGap { get; private set; }

        /// <summary>
        /// BossActionGap
        /// </summary>
        [JsonProperty]
        public float BossActionGap { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FightLane exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FightLaneConfig : Config<FightLane>
    {
    }

    /// <summary>
    /// export excel FightLane data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FightLaneConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FightLane> fightLaneConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FightLane propFightLaneById(int nId)
        {
            FightLane data;
            if (!fightLaneConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FightLane).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}