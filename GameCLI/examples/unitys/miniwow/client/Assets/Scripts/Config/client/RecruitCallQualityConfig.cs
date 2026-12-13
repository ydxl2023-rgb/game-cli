using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RecruitCallQuality
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Weight
        /// </summary>
        [JsonProperty]
        public int Weight { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (RecruitCallQuality exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RecruitCallQualityConfig : Config<RecruitCallQuality>
    {
    }

    /// <summary>
    /// export excel RecruitCallQuality data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RecruitCallQualityConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RecruitCallQuality> recruitCallQualityConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RecruitCallQuality propRecruitCallQualityById(int nId)
        {
            RecruitCallQuality data;
            if (!recruitCallQualityConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RecruitCallQuality).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}