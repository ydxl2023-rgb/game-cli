using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ShopArea
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// QuickBuyNum
        /// </summary>
        [JsonProperty]
        public List<int> QuickBuyNum { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ShopArea exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ShopAreaConfig : Config<ShopArea>
    {
    }

    /// <summary>
    /// export excel ShopArea data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ShopAreaConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ShopArea> shopAreaConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ShopArea propShopAreaById(int nId)
        {
            ShopArea data;
            if (!shopAreaConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ShopArea).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}