using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RelicAttribute
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Trade
        /// </summary>
        [JsonProperty]
        public int Trade { get; private set; }

        /// <summary>
        /// TypeID
        /// </summary>
        [JsonProperty]
        public int TypeID { get; private set; }

        /// <summary>
        /// CommonID
        /// </summary>
        [JsonProperty]
        public int CommonID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (RelicAttribute exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RelicAttributeConfig : Config<RelicAttribute>
    {
    }

    /// <summary>
    /// export excel RelicAttribute data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RelicAttributeConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RelicAttribute> relicAttributeConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RelicAttribute propRelicAttributeById(int nId)
        {
            RelicAttribute data;
            if (!relicAttributeConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RelicAttribute).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}