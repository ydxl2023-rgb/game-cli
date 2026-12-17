using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ManorCampaignAttribute
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// AttributeType
        /// </summary>
        [JsonProperty]
        public int AttributeType { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// DataType
        /// </summary>
        [JsonProperty]
        public int DataType { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ManorCampaignAttribute exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ManorCampaignAttributeConfig : Config<ManorCampaignAttribute>
    {
    }

    /// <summary>
    /// export excel ManorCampaignAttribute data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ManorCampaignAttributeConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ManorCampaignAttribute> manorCampaignAttributeConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ManorCampaignAttribute propManorCampaignAttributeById(int nId)
        {
            ManorCampaignAttribute data;
            if (!manorCampaignAttributeConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ManorCampaignAttribute).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}