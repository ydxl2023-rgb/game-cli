using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FightModel
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// AttackPlayID
        /// </summary>
        [JsonProperty]
        public int AttackPlayID { get; private set; }

        /// <summary>
        /// SkillPlayID
        /// </summary>
        [JsonProperty]
        public int SkillPlayID { get; private set; }

        /// <summary>
        /// Power
        /// </summary>
        [JsonProperty]
        public int Power { get; private set; }

        /// <summary>
        /// SkillRounds
        /// </summary>
        [JsonProperty]
        public int SkillRounds { get; private set; }

        /// <summary>
        /// InitialSkillRound
        /// </summary>
        [JsonProperty]
        public int InitialSkillRound { get; private set; }

        /// <summary>
        /// TradeType
        /// </summary>
        [JsonProperty]
        public int TradeType { get; private set; }

        /// <summary>
        /// SkillSelf
        /// </summary>
        [JsonProperty]
        public int SkillSelf { get; private set; }

        /// <summary>
        /// DisplayHeight
        /// </summary>
        [JsonProperty]
        public float DisplayHeight { get; private set; }

        /// <summary>
        /// Level
        /// </summary>
        [JsonProperty]
        public int Level { get; private set; }

        /// <summary>
        /// IsBoss
        /// </summary>
        [JsonProperty]
        public bool IsBoss { get; private set; }

        /// <summary>
        /// Column
        /// </summary>
        [JsonProperty]
        public int Column { get; private set; }

        /// <summary>
        /// IsElite
        /// </summary>
        [JsonProperty]
        public bool IsElite { get; private set; }

        /// <summary>
        /// SkillID
        /// </summary>
        [JsonProperty]
        public int SkillID { get; private set; }

        /// <summary>
        /// SkillTargetCount
        /// </summary>
        [JsonProperty]
        public int SkillTargetCount { get; private set; }

        /// <summary>
        /// SkillDamageBps
        /// </summary>
        [JsonProperty]
        public int SkillDamageBps { get; private set; }

        /// <summary>
        /// SkillHits
        /// </summary>
        [JsonProperty]
        public int SkillHits { get; private set; }

        /// <summary>
        /// SkillHeals
        /// </summary>
        [JsonProperty]
        public bool SkillHeals { get; private set; }

        /// <summary>
        /// SkillAddAttack
        /// </summary>
        [JsonProperty]
        public bool SkillAddAttack { get; private set; }

        /// <summary>
        /// ComboRateBps
        /// </summary>
        [JsonProperty]
        public int ComboRateBps { get; private set; }

        /// <summary>
        /// BlockRateBps
        /// </summary>
        [JsonProperty]
        public int BlockRateBps { get; private set; }

        /// <summary>
        /// CounterRateBps
        /// </summary>
        [JsonProperty]
        public int CounterRateBps { get; private set; }

        /// <summary>
        /// SkillBuffRounds
        /// </summary>
        [JsonProperty]
        public int SkillBuffRounds { get; private set; }

        /// <summary>
        /// LifeStealBps
        /// </summary>
        [JsonProperty]
        public int LifeStealBps { get; private set; }

        /// <summary>
        /// LifeStealRounds
        /// </summary>
        [JsonProperty]
        public int LifeStealRounds { get; private set; }

        /// <summary>
        /// EnemyAttack
        /// </summary>
        [JsonProperty]
        public int EnemyAttack { get; private set; }

        /// <summary>
        /// EnemyHealth
        /// </summary>
        [JsonProperty]
        public int EnemyHealth { get; private set; }

        /// <summary>
        /// EnemyArmor
        /// </summary>
        [JsonProperty]
        public int EnemyArmor { get; private set; }

        /// <summary>
        /// Select distinct living random enemies once per configured cast
        /// </summary>
        [JsonProperty]
        public bool SkillRandomTargets { get; private set; }

        /// <summary>
        /// Gold
        /// </summary>
        [JsonProperty]
        public int Gold { get; private set; }

        /// <summary>
        /// RebirthPlayID
        /// </summary>
        [JsonProperty]
        public int RebirthPlayID { get; private set; }

        /// <summary>
        /// Speed
        /// </summary>
        [JsonProperty]
        public int Speed { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FightModel exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FightModelConfig : Config<FightModel>
    {
    }

    /// <summary>
    /// export excel FightModel data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FightModelConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FightModel> fightModelConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FightModel propFightModelById(int nId)
        {
            FightModel data;
            if (!fightModelConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FightModel).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}