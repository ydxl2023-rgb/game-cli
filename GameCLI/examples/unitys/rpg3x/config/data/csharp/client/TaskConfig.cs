using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class TaskRewards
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
    public class Task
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
        /// Order
        /// </summary>
        [JsonProperty]
        public int Order { get; private set; }

        /// <summary>
        /// Description
        /// </summary>
        [JsonProperty]
        public string Description { get; private set; }

        /// <summary>
        /// Condition
        /// </summary>
        [JsonProperty]
        public string Condition { get; private set; }

        /// <summary>
        /// Target
        /// </summary>
        [JsonProperty]
        public int Target { get; private set; }

        /// <summary>
        /// Parameters
        /// </summary>
        [JsonProperty]
        public string Parameters { get; private set; }

        /// <summary>
        /// GuideID
        /// </summary>
        [JsonProperty]
        public int GuideID { get; private set; }

        /// <summary>
        /// Rewards
        /// </summary>
        [JsonProperty]
        public List<TaskRewards> Rewards { get; private set; }

        /// <summary>
        /// AutoReceive
        /// </summary>
        [JsonProperty]
        public int AutoReceive { get; private set; }

        /// <summary>
        /// TaskType
        /// </summary>
        [JsonProperty]
        public string TaskType { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (Task exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class TaskConfig : Config<Task>
    {
    }

    /// <summary>
    /// export excel Task data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config TaskConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Task> taskConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static Task propTaskById(int nId)
        {
            Task data;
            if (!taskConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(Task).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}