using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class TaskDirector
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// NumID
        /// </summary>
        [JsonProperty]
        public int NumID { get; private set; }

        /// <summary>
        /// TaskId
        /// </summary>
        [JsonProperty]
        public int TaskId { get; private set; }

        /// <summary>
        /// Priority
        /// </summary>
        [JsonProperty]
        public int Priority { get; private set; }

        /// <summary>
        /// Condition
        /// </summary>
        [JsonProperty]
        public string Condition { get; private set; }

        /// <summary>
        /// Mode
        /// </summary>
        [JsonProperty]
        public string Mode { get; private set; }

        /// <summary>
        /// CooldownMinutes
        /// </summary>
        [JsonProperty]
        public int CooldownMinutes { get; private set; }

        /// <summary>
        /// DailyLimit
        /// </summary>
        [JsonProperty]
        public int DailyLimit { get; private set; }

        /// <summary>
        /// Interrupt
        /// </summary>
        [JsonProperty]
        public int Interrupt { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (TaskDirector exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class TaskDirectorConfig : Config<TaskDirector>
    {
    }

    /// <summary>
    /// export excel TaskDirector data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config TaskDirectorConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, TaskDirector> taskDirectorConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static TaskDirector propTaskDirectorById(int nId)
        {
            TaskDirector data;
            if (!taskDirectorConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(TaskDirector).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}