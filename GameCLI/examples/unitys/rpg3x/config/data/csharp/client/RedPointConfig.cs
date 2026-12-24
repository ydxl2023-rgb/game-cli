using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RedPoint
    {
        /// <summary>
        /// 红点编号
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// 节点名
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// 父节点（0 为根）
        /// </summary>
        [JsonProperty]
        public int ParentId { get; private set; }

        /// <summary>
        /// 显示条件（空白汇总子节点）
        /// </summary>
        [JsonProperty]
        public string Condition { get; private set; }

        /// <summary>
        /// 窗口类名
        /// </summary>
        [JsonProperty]
        public string Widget { get; private set; }

        /// <summary>
        /// 按钮绑定名
        /// </summary>
        [JsonProperty]
        public string Binding { get; private set; }

        /// <summary>
        /// 样式
        /// </summary>
        [JsonProperty]
        public string Style { get; private set; }

        /// <summary>
        /// 数量表达式
        /// </summary>
        [JsonProperty]
        public string Amount { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (RedPoint exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RedPointConfig : Config<RedPoint>
    {
    }

    /// <summary>
    /// export excel RedPoint data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RedPointConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RedPoint> redPointConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RedPoint propRedPointById(int nId)
        {
            RedPoint data;
            if (!redPointConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RedPoint).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}