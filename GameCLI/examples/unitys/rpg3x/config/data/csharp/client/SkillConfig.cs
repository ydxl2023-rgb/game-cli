using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class Skill
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public int Name { get; private set; }

        /// <summary>
        /// Type
        /// </summary>
        [JsonProperty]
        public int Type { get; private set; }

        /// <summary>
        /// Attr
        /// </summary>
        [JsonProperty]
        public int Attr { get; private set; }

        /// <summary>
        /// Clip
        /// </summary>
        [JsonProperty]
        public string Clip { get; private set; }

        /// <summary>
        /// Priority
        /// </summary>
        [JsonProperty]
        public int Priority { get; private set; }

        /// <summary>
        /// Icon
        /// </summary>
        [JsonProperty]
        public string Icon { get; private set; }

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
        /// 释放条件
        /// </summary>
        [JsonProperty]
        public string CastCondition { get; private set; }

        /// <summary>
        /// 环境效果
        /// </summary>
        [JsonProperty]
        public string EnvironmentEffect { get; private set; }

        /// <summary>
        /// 自动释放
        /// </summary>
        [JsonProperty]
        public int AutoCast { get; private set; }

        /// <summary>
        /// 施法方式
        /// </summary>
        [JsonProperty]
        public string CastMode { get; private set; }

        /// <summary>
        /// 目标方式
        /// </summary>
        [JsonProperty]
        public string TargetMode { get; private set; }

        /// <summary>
        /// 仅开战施放
        /// </summary>
        [JsonProperty]
        public int OpenerOnly { get; private set; }

        /// <summary>
        /// 可自动救援
        /// </summary>
        [JsonProperty]
        public int RescueCast { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (Skill exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class SkillConfig : Config<Skill>
    {
    }

    /// <summary>
    /// export excel Skill data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config SkillConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Skill> skillConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static Skill propSkillById(int nId)
        {
            Skill data;
            if (!skillConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(Skill).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}