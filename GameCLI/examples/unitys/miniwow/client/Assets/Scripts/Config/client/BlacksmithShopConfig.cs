using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class BlacksmithShop
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Slot
        /// </summary>
        [JsonProperty]
        public int Slot { get; private set; }

        /// <summary>
        /// TierFormula
        /// </summary>
        [JsonProperty]
        public List<int> TierFormula { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (BlacksmithShop exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class BlacksmithShopConfig : Config<BlacksmithShop>
    {
    }

    /// <summary>
    /// export excel BlacksmithShop data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config BlacksmithShopConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, BlacksmithShop> blacksmithShopConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static BlacksmithShop propBlacksmithShopById(int nId)
        {
            BlacksmithShop data;
            if (!blacksmithShopConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(BlacksmithShop).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}