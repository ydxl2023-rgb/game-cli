using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class TaskRewardDisplay
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// IconPath
        /// </summary>
        [JsonProperty]
        public string IconPath { get; private set; }

        /// <summary>
        /// QualityFramePath
        /// </summary>
        [JsonProperty]
        public string QualityFramePath { get; private set; }

        /// <summary>
        /// Tier
        /// </summary>
        [JsonProperty]
        public int Tier { get; private set; }

        /// <summary>
        /// Star
        /// </summary>
        [JsonProperty]
        public int Star { get; private set; }

        /// <summary>
        /// ShowType
        /// </summary>
        [JsonProperty]
        public int ShowType { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// DescriptionTextID
        /// </summary>
        [JsonProperty]
        public int DescriptionTextID { get; private set; }

        /// <summary>
        /// HeroID
        /// </summary>
        [JsonProperty]
        public int HeroID { get; private set; }

        /// <summary>
        /// MaxAttack
        /// </summary>
        [JsonProperty]
        public int MaxAttack { get; private set; }

        /// <summary>
        /// MaxArmor
        /// </summary>
        [JsonProperty]
        public int MaxArmor { get; private set; }

        /// <summary>
        /// MaxLife
        /// </summary>
        [JsonProperty]
        public int MaxLife { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (TaskRewardDisplay exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class TaskRewardDisplayConfig : Config<TaskRewardDisplay>
    {
    }

    /// <summary>
    /// export excel TaskRewardDisplay data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config TaskRewardDisplayConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, TaskRewardDisplay> taskRewardDisplayConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static TaskRewardDisplay propTaskRewardDisplayById(int nId)
        {
            TaskRewardDisplay data;
            if (!taskRewardDisplayConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(TaskRewardDisplay).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}