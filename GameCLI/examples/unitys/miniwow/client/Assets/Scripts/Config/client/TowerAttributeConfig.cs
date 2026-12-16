using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class TowerAttribute
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// TypeID
        /// </summary>
        [JsonProperty]
        public int TypeID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (TowerAttribute exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class TowerAttributeConfig : Config<TowerAttribute>
    {
    }

    /// <summary>
    /// export excel TowerAttribute data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config TowerAttributeConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, TowerAttribute> towerAttributeConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static TowerAttribute propTowerAttributeById(int nId)
        {
            TowerAttribute data;
            if (!towerAttributeConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(TowerAttribute).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}