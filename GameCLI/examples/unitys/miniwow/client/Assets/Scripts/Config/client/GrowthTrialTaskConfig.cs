using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class GrowthTrialTask
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// TaskIDs
        /// </summary>
        [JsonProperty]
        public List<int> TaskIDs { get; private set; }

        /// <summary>
        /// GroupIDs
        /// </summary>
        [JsonProperty]
        public List<int> GroupIDs { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (GrowthTrialTask exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class GrowthTrialTaskConfig : Config<GrowthTrialTask>
    {
    }

    /// <summary>
    /// export excel GrowthTrialTask data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config GrowthTrialTaskConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, GrowthTrialTask> growthTrialTaskConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static GrowthTrialTask propGrowthTrialTaskById(int nId)
        {
            GrowthTrialTask data;
            if (!growthTrialTaskConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(GrowthTrialTask).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}