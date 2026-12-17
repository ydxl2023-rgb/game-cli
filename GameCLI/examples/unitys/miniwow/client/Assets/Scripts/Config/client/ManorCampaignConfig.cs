using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ManorCampaign
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// ShortName
        /// </summary>
        [JsonProperty]
        public string ShortName { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// Type
        /// </summary>
        [JsonProperty]
        public int Type { get; private set; }

        /// <summary>
        /// Pop
        /// </summary>
        [JsonProperty]
        public int Pop { get; private set; }

        /// <summary>
        /// CombatPower
        /// </summary>
        [JsonProperty]
        public long CombatPower { get; private set; }

        /// <summary>
        /// RecommendPower
        /// </summary>
        [JsonProperty]
        public long RecommendPower { get; private set; }

        /// <summary>
        /// Kill
        /// </summary>
        [JsonProperty]
        public int Kill { get; private set; }

        /// <summary>
        /// Map
        /// </summary>
        [JsonProperty]
        public string Map { get; private set; }

        /// <summary>
        /// MaxWarLevelID
        /// </summary>
        [JsonProperty]
        public int MaxWarLevelID { get; private set; }

        /// <summary>
        /// RewardItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> RewardItemIDs { get; private set; }

        /// <summary>
        /// RewardAmounts
        /// </summary>
        [JsonProperty]
        public List<int> RewardAmounts { get; private set; }

        /// <summary>
        /// AttributeIDs
        /// </summary>
        [JsonProperty]
        public List<int> AttributeIDs { get; private set; }

        /// <summary>
        /// AttributeValues
        /// </summary>
        [JsonProperty]
        public List<int> AttributeValues { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ManorCampaign exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ManorCampaignConfig : Config<ManorCampaign>
    {
    }

    /// <summary>
    /// export excel ManorCampaign data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ManorCampaignConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ManorCampaign> manorCampaignConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ManorCampaign propManorCampaignById(int nId)
        {
            ManorCampaign data;
            if (!manorCampaignConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ManorCampaign).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}