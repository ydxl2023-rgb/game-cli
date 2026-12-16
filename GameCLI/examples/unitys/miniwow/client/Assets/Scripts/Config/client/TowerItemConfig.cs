using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class TowerItem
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
        public string Name { get; private set; }

        /// <summary>
        /// IconPath
        /// </summary>
        [JsonProperty]
        public string IconPath { get; private set; }

        /// <summary>
        /// SmallIconPath
        /// </summary>
        [JsonProperty]
        public string SmallIconPath { get; private set; }

        /// <summary>
        /// Tier
        /// </summary>
        [JsonProperty]
        public int Tier { get; private set; }

        /// <summary>
        /// Quality
        /// </summary>
        [JsonProperty]
        public int Quality { get; private set; }

        /// <summary>
        /// DefID
        /// </summary>
        [JsonProperty]
        public int DefID { get; private set; }

        /// <summary>
        /// Amount
        /// </summary>
        [JsonProperty]
        public int Amount { get; private set; }

        /// <summary>
        /// AutoUse
        /// </summary>
        [JsonProperty]
        public int AutoUse { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (TowerItem exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class TowerItemConfig : Config<TowerItem>
    {
    }

    /// <summary>
    /// export excel TowerItem data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config TowerItemConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, TowerItem> towerItemConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static TowerItem propTowerItemById(int nId)
        {
            TowerItem data;
            if (!towerItemConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(TowerItem).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}