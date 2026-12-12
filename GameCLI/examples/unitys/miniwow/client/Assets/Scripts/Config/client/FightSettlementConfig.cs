using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FightSettlement
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// AreaID
        /// </summary>
        [JsonProperty]
        public int AreaID { get; private set; }

        /// <summary>
        /// FinalBossID
        /// </summary>
        [JsonProperty]
        public int FinalBossID { get; private set; }

        /// <summary>
        /// MapNameTextID
        /// </summary>
        [JsonProperty]
        public int MapNameTextID { get; private set; }

        /// <summary>
        /// StageNameTextID
        /// </summary>
        [JsonProperty]
        public int StageNameTextID { get; private set; }

        /// <summary>
        /// DefeatGuideID
        /// </summary>
        [JsonProperty]
        public int DefeatGuideID { get; private set; }

        /// <summary>
        /// FailTipIDs
        /// </summary>
        [JsonProperty]
        public List<int> FailTipIDs { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FightSettlement exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FightSettlementConfig : Config<FightSettlement>
    {
    }

    /// <summary>
    /// export excel FightSettlement data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FightSettlementConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FightSettlement> fightSettlementConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FightSettlement propFightSettlementById(int nId)
        {
            FightSettlement data;
            if (!fightSettlementConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FightSettlement).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}