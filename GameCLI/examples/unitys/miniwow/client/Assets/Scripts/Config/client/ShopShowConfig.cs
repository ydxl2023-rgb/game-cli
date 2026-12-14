using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ShopShow
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// SourceID
        /// </summary>
        [JsonProperty]
        public int SourceID { get; private set; }

        /// <summary>
        /// Order
        /// </summary>
        [JsonProperty]
        public int Order { get; private set; }

        /// <summary>
        /// Feature
        /// </summary>
        [JsonProperty]
        public int Feature { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// TitleTextID
        /// </summary>
        [JsonProperty]
        public int TitleTextID { get; private set; }

        /// <summary>
        /// InfoTextID
        /// </summary>
        [JsonProperty]
        public int InfoTextID { get; private set; }

        /// <summary>
        /// IconPath
        /// </summary>
        [JsonProperty]
        public string IconPath { get; private set; }

        /// <summary>
        /// ResourceIcons
        /// </summary>
        [JsonProperty]
        public List<string> ResourceIcons { get; private set; }

        /// <summary>
        /// Resources
        /// </summary>
        [JsonProperty]
        public List<int> Resources { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ShopShow exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ShopShowConfig : Config<ShopShow>
    {
    }

    /// <summary>
    /// export excel ShopShow data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ShopShowConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ShopShow> shopShowConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ShopShow propShopShowById(int nId)
        {
            ShopShow data;
            if (!shopShowConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ShopShow).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}