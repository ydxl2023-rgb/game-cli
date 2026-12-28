using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class AI
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// DetectionRadius
        /// </summary>
        [JsonProperty]
        public int DetectionRadius { get; private set; }

        /// <summary>
        /// FollowRadius
        /// </summary>
        [JsonProperty]
        public int FollowRadius { get; private set; }

        /// <summary>
        /// PursuitDuration
        /// </summary>
        [JsonProperty]
        public int PursuitDuration { get; private set; }

        /// <summary>
        /// ThinkTime
        /// </summary>
        [JsonProperty]
        public List<double> ThinkTime { get; private set; }

        /// <summary>
        /// Version
        /// </summary>
        [JsonProperty]
        public string Version { get; private set; }

        /// <summary>
        /// MissingFields
        /// </summary>
        [JsonProperty]
        public string MissingFields { get; private set; }

        /// <summary>
        /// 队友支援半径（单位）
        /// </summary>
        [JsonProperty]
        public double AssistRadius { get; private set; }

        /// <summary>
        /// 支援警报持续时间（秒）
        /// </summary>
        [JsonProperty]
        public double AssistDuration { get; private set; }

        /// <summary>
        /// 开启支援（1开启，0关闭）
        /// </summary>
        [JsonProperty]
        public int AssistEnable { get; private set; }

        /// <summary>
        /// 保护权重
        /// </summary>
        [JsonProperty]
        public int ProtectPriority { get; private set; }

        /// <summary>
        /// 远程职业
        /// </summary>
        [JsonProperty]
        public int RangedThreat { get; private set; }

        /// <summary>
        /// 精英威胁
        /// </summary>
        [JsonProperty]
        public int EliteThreat { get; private set; }

        /// <summary>
        /// 主坦策略(JSON)
        /// </summary>
        [JsonProperty]
        public string GuardPolicy { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (AI exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class AIConfig : Config<AI>
    {
    }

    /// <summary>
    /// export excel AI data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config AIConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, AI> aIConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static AI propAIById(int nId)
        {
            AI data;
            if (!aIConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(AI).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}