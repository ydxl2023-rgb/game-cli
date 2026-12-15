using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class GrowthTrialProgressRewards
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
    public class GrowthTrialProgressHightRewards
    {
        /// <summary>
        /// HightRewards
        /// </summary>
        [JsonProperty]
        public int Id { get; private set; }

        /// <summary>
        /// HightRewards
        /// </summary>
        [JsonProperty]
        public long Num { get; private set; }
    }

    [System.Serializable]
    public class GrowthTrialProgress
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// ProgressItemID
        /// </summary>
        [JsonProperty]
        public int ProgressItemID { get; private set; }

        /// <summary>
        /// ProgressValue
        /// </summary>
        [JsonProperty]
        public int ProgressValue { get; private set; }

        /// <summary>
        /// Rewards
        /// </summary>
        [JsonProperty]
        public List<GrowthTrialProgressRewards> Rewards { get; private set; }

        /// <summary>
        /// BoxIcon
        /// </summary>
        [JsonProperty]
        public string BoxIcon { get; private set; }

        /// <summary>
        /// HightConditionType
        /// </summary>
        [JsonProperty]
        public int HightConditionType { get; private set; }

        /// <summary>
        /// HightConditionValue
        /// </summary>
        [JsonProperty]
        public int HightConditionValue { get; private set; }

        /// <summary>
        /// HightRewards
        /// </summary>
        [JsonProperty]
        public List<GrowthTrialProgressHightRewards> HightRewards { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (GrowthTrialProgress exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class GrowthTrialProgressConfig : Config<GrowthTrialProgress>
    {
    }

    /// <summary>
    /// export excel GrowthTrialProgress data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config GrowthTrialProgressConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, GrowthTrialProgress> growthTrialProgressConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static GrowthTrialProgress propGrowthTrialProgressById(int nId)
        {
            GrowthTrialProgress data;
            if (!growthTrialProgressConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(GrowthTrialProgress).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}