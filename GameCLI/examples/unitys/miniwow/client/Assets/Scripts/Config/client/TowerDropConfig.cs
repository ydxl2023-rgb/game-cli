using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class TowerDrop
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// DefIDs
        /// </summary>
        [JsonProperty]
        public List<int> DefIDs { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (TowerDrop exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class TowerDropConfig : Config<TowerDrop>
    {
    }

    /// <summary>
    /// export excel TowerDrop data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config TowerDropConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, TowerDrop> towerDropConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static TowerDrop propTowerDropById(int nId)
        {
            TowerDrop data;
            if (!towerDropConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(TowerDrop).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}