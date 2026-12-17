using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ManorItem
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Description
        /// </summary>
        [JsonProperty]
        public string Description { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// Icon
        /// </summary>
        [JsonProperty]
        public string Icon { get; private set; }

        /// <summary>
        /// SmallIcon
        /// </summary>
        [JsonProperty]
        public string SmallIcon { get; private set; }

        /// <summary>
        /// Quality
        /// </summary>
        [JsonProperty]
        public int Quality { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ManorItem exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ManorItemConfig : Config<ManorItem>
    {
    }

    /// <summary>
    /// export excel ManorItem data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ManorItemConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ManorItem> manorItemConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ManorItem propManorItemById(int nId)
        {
            ManorItem data;
            if (!manorItemConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ManorItem).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}