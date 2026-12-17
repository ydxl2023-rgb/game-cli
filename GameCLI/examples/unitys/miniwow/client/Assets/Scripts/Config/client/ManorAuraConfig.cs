using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ManorAura
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// NeedItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> NeedItemIDs { get; private set; }

        /// <summary>
        /// NeedAmounts
        /// </summary>
        [JsonProperty]
        public List<int> NeedAmounts { get; private set; }

        /// <summary>
        /// UnlockLevel
        /// </summary>
        [JsonProperty]
        public int UnlockLevel { get; private set; }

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
        /// AttributeTypes
        /// </summary>
        [JsonProperty]
        public List<int> AttributeTypes { get; private set; }

        /// <summary>
        /// Trades
        /// </summary>
        [JsonProperty]
        public List<int> Trades { get; private set; }

        /// <summary>
        /// Totals
        /// </summary>
        [JsonProperty]
        public List<int> Totals { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ManorAura exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ManorAuraConfig : Config<ManorAura>
    {
    }

    /// <summary>
    /// export excel ManorAura data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ManorAuraConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ManorAura> manorAuraConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ManorAura propManorAuraById(int nId)
        {
            ManorAura data;
            if (!manorAuraConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ManorAura).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}