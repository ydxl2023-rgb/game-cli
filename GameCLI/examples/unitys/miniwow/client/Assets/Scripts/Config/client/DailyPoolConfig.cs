using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class DailyPool
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// CreateDay
        /// </summary>
        [JsonProperty]
        public int CreateDay { get; private set; }

        /// <summary>
        /// TaskIDs
        /// </summary>
        [JsonProperty]
        public List<int> TaskIDs { get; private set; }

        /// <summary>
        /// StageIDs
        /// </summary>
        [JsonProperty]
        public List<int> StageIDs { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (DailyPool exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class DailyPoolConfig : Config<DailyPool>
    {
    }

    /// <summary>
    /// export excel DailyPool data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config DailyPoolConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, DailyPool> dailyPoolConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static DailyPool propDailyPoolById(int nId)
        {
            DailyPool data;
            if (!dailyPoolConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(DailyPool).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}