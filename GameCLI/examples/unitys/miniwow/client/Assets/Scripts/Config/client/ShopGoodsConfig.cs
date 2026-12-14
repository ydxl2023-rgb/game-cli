using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ShopGoods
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
        /// CurrencyID
        /// </summary>
        [JsonProperty]
        public int CurrencyID { get; private set; }

        /// <summary>
        /// Price
        /// </summary>
        [JsonProperty]
        public int Price { get; private set; }

        /// <summary>
        /// Order
        /// </summary>
        [JsonProperty]
        public int Order { get; private set; }

        /// <summary>
        /// Limit
        /// </summary>
        [JsonProperty]
        public int Limit { get; private set; }

        /// <summary>
        /// Tier
        /// </summary>
        [JsonProperty]
        public int Tier { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// DescriptionTextID
        /// </summary>
        [JsonProperty]
        public int DescriptionTextID { get; private set; }

        /// <summary>
        /// IconPath
        /// </summary>
        [JsonProperty]
        public string IconPath { get; private set; }

        /// <summary>
        /// ShopType
        /// </summary>
        [JsonProperty]
        public int ShopType { get; private set; }

        /// <summary>
        /// Group
        /// </summary>
        [JsonProperty]
        public int Group { get; private set; }

        /// <summary>
        /// RequiredLevel
        /// </summary>
        [JsonProperty]
        public int RequiredLevel { get; private set; }

        /// <summary>
        /// RepeatType
        /// </summary>
        [JsonProperty]
        public int RepeatType { get; private set; }

        /// <summary>
        /// LockHide
        /// </summary>
        [JsonProperty]
        public int LockHide { get; private set; }

        /// <summary>
        /// Discount
        /// </summary>
        [JsonProperty]
        public int Discount { get; private set; }

        /// <summary>
        /// CurrencyIDs
        /// </summary>
        [JsonProperty]
        public List<int> CurrencyIDs { get; private set; }

        /// <summary>
        /// Prices
        /// </summary>
        [JsonProperty]
        public List<int> Prices { get; private set; }

        /// <summary>
        /// CurrencyIconPath
        /// </summary>
        [JsonProperty]
        public string CurrencyIconPath { get; private set; }

        /// <summary>
        /// Quality
        /// </summary>
        [JsonProperty]
        public int Quality { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ShopGoods exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ShopGoodsConfig : Config<ShopGoods>
    {
    }

    /// <summary>
    /// export excel ShopGoods data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ShopGoodsConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ShopGoods> shopGoodsConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ShopGoods propShopGoodsById(int nId)
        {
            ShopGoods data;
            if (!shopGoodsConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ShopGoods).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}