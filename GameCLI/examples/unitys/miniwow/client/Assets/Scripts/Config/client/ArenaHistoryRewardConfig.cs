using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ArenaHistoryReward
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// HistoryRank
        /// </summary>
        [JsonProperty]
        public int HistoryRank { get; private set; }

        /// <summary>
        /// ItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> ItemIDs { get; private set; }

        /// <summary>
        /// Amounts
        /// </summary>
        [JsonProperty]
        public List<int> Amounts { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ArenaHistoryReward exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ArenaHistoryRewardConfig : Config<ArenaHistoryReward>
    {
    }

    /// <summary>
    /// export excel ArenaHistoryReward data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ArenaHistoryRewardConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ArenaHistoryReward> arenaHistoryRewardConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ArenaHistoryReward propArenaHistoryRewardById(int nId)
        {
            ArenaHistoryReward data;
            if (!arenaHistoryRewardConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ArenaHistoryReward).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}