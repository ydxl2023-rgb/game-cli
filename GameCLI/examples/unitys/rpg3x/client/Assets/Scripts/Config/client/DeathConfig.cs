using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class Death
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// NumID
        /// </summary>
        [JsonProperty]
        public int NumID { get; private set; }

        /// <summary>
        /// Reason
        /// </summary>
        [JsonProperty]
        public string Reason { get; private set; }

        /// <summary>
        /// Title
        /// </summary>
        [JsonProperty]
        public string Title { get; private set; }

        /// <summary>
        /// CostType
        /// </summary>
        [JsonProperty]
        public string CostType { get; private set; }

        /// <summary>
        /// ItemId
        /// </summary>
        [JsonProperty]
        public int ItemId { get; private set; }

        /// <summary>
        /// Amount
        /// </summary>
        [JsonProperty]
        public int Amount { get; private set; }

        /// <summary>
        /// FacilityId
        /// </summary>
        [JsonProperty]
        public int FacilityId { get; private set; }

        /// <summary>
        /// Source
        /// </summary>
        [JsonProperty]
        public string Source { get; private set; }

        /// <summary>
        /// HpPercent
        /// </summary>
        [JsonProperty]
        public int HpPercent { get; private set; }

        /// <summary>
        /// Satiety
        /// </summary>
        [JsonProperty]
        public int Satiety { get; private set; }

        /// <summary>
        /// Aftercare
        /// </summary>
        [JsonProperty]
        public int Aftercare { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (Death exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class DeathConfig : Config<Death>
    {
    }

    /// <summary>
    /// export excel Death data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config DeathConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Death> deathConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static Death propDeathById(int nId)
        {
            Death data;
            if (!deathConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(Death).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}