using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class StatueAttribute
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
        /// BaseID
        /// </summary>
        [JsonProperty]
        public int BaseID { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (StatueAttribute exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class StatueAttributeConfig : Config<StatueAttribute>
    {
    }

    /// <summary>
    /// export excel StatueAttribute data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config StatueAttributeConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, StatueAttribute> statueAttributeConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static StatueAttribute propStatueAttributeById(int nId)
        {
            StatueAttribute data;
            if (!statueAttributeConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(StatueAttribute).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}