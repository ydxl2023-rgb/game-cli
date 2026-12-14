using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class BlacksmithSetting
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// RequiredTaskID
        /// </summary>
        [JsonProperty]
        public int RequiredTaskID { get; private set; }

        /// <summary>
        /// RepairCurrencyID
        /// </summary>
        [JsonProperty]
        public int RepairCurrencyID { get; private set; }

        /// <summary>
        /// RepairCost
        /// </summary>
        [JsonProperty]
        public int RepairCost { get; private set; }

        /// <summary>
        /// MaxQuantity
        /// </summary>
        [JsonProperty]
        public int MaxQuantity { get; private set; }

        /// <summary>
        /// ForgeSeconds
        /// </summary>
        [JsonProperty]
        public float ForgeSeconds { get; private set; }

        /// <summary>
        /// AttributeVersion
        /// </summary>
        [JsonProperty]
        public int AttributeVersion { get; private set; }

        /// <summary>
        /// Approved one-time construction objective
        /// </summary>
        [JsonProperty]
        public int ConstructionTaskID { get; private set; }

        /// <summary>
        /// PurchaseMoveSpeed
        /// </summary>
        [JsonProperty]
        public float PurchaseMoveSpeed { get; private set; }

        /// <summary>
        /// PurchaseCommitSeconds
        /// </summary>
        [JsonProperty]
        public float PurchaseCommitSeconds { get; private set; }

        /// <summary>
        /// PurchaseWaitSeconds
        /// </summary>
        [JsonProperty]
        public float PurchaseWaitSeconds { get; private set; }

        /// <summary>
        /// MaximumItemCount
        /// </summary>
        [JsonProperty]
        public int MaximumItemCount { get; private set; }

        /// <summary>
        /// EquipmentSoldInvalidTime
        /// </summary>
        [JsonProperty]
        public int EquipmentSoldInvalidTime { get; private set; }

        /// <summary>
        /// EnhanceMapID
        /// </summary>
        [JsonProperty]
        public int EnhanceMapID { get; private set; }

        /// <summary>
        /// AuctionMapID
        /// </summary>
        [JsonProperty]
        public int AuctionMapID { get; private set; }

        /// <summary>
        /// GradeWeights
        /// </summary>
        [JsonProperty]
        public List<int> GradeWeights { get; private set; }

        /// <summary>
        /// DiamondID
        /// </summary>
        [JsonProperty]
        public int DiamondID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (BlacksmithSetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class BlacksmithSettingConfig : Config<BlacksmithSetting>
    {
    }

    /// <summary>
    /// export excel BlacksmithSetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config BlacksmithSettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, BlacksmithSetting> blacksmithSettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static BlacksmithSetting propBlacksmithSettingById(int nId)
        {
            BlacksmithSetting data;
            if (!blacksmithSettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(BlacksmithSetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}