using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class BlacksmithAffixPack
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Pack
        /// </summary>
        [JsonProperty]
        public int Pack { get; private set; }

        /// <summary>
        /// AttributeID
        /// </summary>
        [JsonProperty]
        public int AttributeID { get; private set; }

        /// <summary>
        /// Weight
        /// </summary>
        [JsonProperty]
        public int Weight { get; private set; }

        /// <summary>
        /// UpgradeNeed
        /// </summary>
        [JsonProperty]
        public int UpgradeNeed { get; private set; }

        /// <summary>
        /// AttributeValue
        /// </summary>
        [JsonProperty]
        public int AttributeValue { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (BlacksmithAffixPack exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class BlacksmithAffixPackConfig : Config<BlacksmithAffixPack>
    {
    }

    /// <summary>
    /// export excel BlacksmithAffixPack data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config BlacksmithAffixPackConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, BlacksmithAffixPack> blacksmithAffixPackConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static BlacksmithAffixPack propBlacksmithAffixPackById(int nId)
        {
            BlacksmithAffixPack data;
            if (!blacksmithAffixPackConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(BlacksmithAffixPack).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}