using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ArenaShop
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// ItemID
        /// </summary>
        [JsonProperty]
        public int ItemID { get; private set; }

        /// <summary>
        /// Amount
        /// </summary>
        [JsonProperty]
        public int Amount { get; private set; }

        /// <summary>
        /// PriceItemID
        /// </summary>
        [JsonProperty]
        public int PriceItemID { get; private set; }

        /// <summary>
        /// PriceAmount
        /// </summary>
        [JsonProperty]
        public int PriceAmount { get; private set; }

        /// <summary>
        /// Limit
        /// </summary>
        [JsonProperty]
        public int Limit { get; private set; }

        /// <summary>
        /// RepeatType
        /// </summary>
        [JsonProperty]
        public int RepeatType { get; private set; }

        /// <summary>
        /// Sort
        /// </summary>
        [JsonProperty]
        public int Sort { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ArenaShop exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ArenaShopConfig : Config<ArenaShop>
    {
    }

    /// <summary>
    /// export excel ArenaShop data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ArenaShopConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ArenaShop> arenaShopConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ArenaShop propArenaShopById(int nId)
        {
            ArenaShop data;
            if (!arenaShopConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ArenaShop).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}