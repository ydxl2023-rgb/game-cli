using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ArenaRankReward
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// RepeatType
        /// </summary>
        [JsonProperty]
        public int RepeatType { get; private set; }

        /// <summary>
        /// Min
        /// </summary>
        [JsonProperty]
        public int Min { get; private set; }

        /// <summary>
        /// Max
        /// </summary>
        [JsonProperty]
        public int Max { get; private set; }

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
        public static implicit operator bool (ArenaRankReward exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ArenaRankRewardConfig : Config<ArenaRankReward>
    {
    }

    /// <summary>
    /// export excel ArenaRankReward data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ArenaRankRewardConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ArenaRankReward> arenaRankRewardConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ArenaRankReward propArenaRankRewardById(int nId)
        {
            ArenaRankReward data;
            if (!arenaRankRewardConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ArenaRankReward).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}