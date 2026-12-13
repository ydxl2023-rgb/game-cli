using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RecruitCallLevel
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// NeedExp
        /// </summary>
        [JsonProperty]
        public int NeedExp { get; private set; }

        /// <summary>
        /// PoolIDs
        /// </summary>
        [JsonProperty]
        public List<int> PoolIDs { get; private set; }

        /// <summary>
        /// Weights
        /// </summary>
        [JsonProperty]
        public List<int> Weights { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (RecruitCallLevel exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RecruitCallLevelConfig : Config<RecruitCallLevel>
    {
    }

    /// <summary>
    /// export excel RecruitCallLevel data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RecruitCallLevelConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RecruitCallLevel> recruitCallLevelConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RecruitCallLevel propRecruitCallLevelById(int nId)
        {
            RecruitCallLevel data;
            if (!recruitCallLevelConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RecruitCallLevel).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}