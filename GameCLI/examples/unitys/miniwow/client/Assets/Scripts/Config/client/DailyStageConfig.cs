using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class DailyStageRewards
    {
        /// <summary>
        /// Rewards
        /// </summary>
        [JsonProperty]
        public int Id { get; private set; }

        /// <summary>
        /// Rewards
        /// </summary>
        [JsonProperty]
        public long Num { get; private set; }
    }

    [System.Serializable]
    public class DailyStage
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// ItemID
        /// </summary>
        [JsonProperty]
        public int ItemID { get; private set; }

        /// <summary>
        /// Threshold
        /// </summary>
        [JsonProperty]
        public int Threshold { get; private set; }

        /// <summary>
        /// Rewards
        /// </summary>
        [JsonProperty]
        public List<DailyStageRewards> Rewards { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (DailyStage exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class DailyStageConfig : Config<DailyStage>
    {
    }

    /// <summary>
    /// export excel DailyStage data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config DailyStageConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, DailyStage> dailyStageConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static DailyStage propDailyStageById(int nId)
        {
            DailyStage data;
            if (!dailyStageConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(DailyStage).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}