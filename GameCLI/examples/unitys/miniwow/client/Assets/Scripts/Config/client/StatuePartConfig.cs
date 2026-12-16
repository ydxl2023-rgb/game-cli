using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class StatuePart
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Part
        /// </summary>
        [JsonProperty]
        public int Part { get; private set; }

        /// <summary>
        /// Lv
        /// </summary>
        [JsonProperty]
        public int Lv { get; private set; }

        /// <summary>
        /// Slot
        /// </summary>
        [JsonProperty]
        public int Slot { get; private set; }

        /// <summary>
        /// NextID
        /// </summary>
        [JsonProperty]
        public int NextID { get; private set; }

        /// <summary>
        /// IconPath
        /// </summary>
        [JsonProperty]
        public string IconPath { get; private set; }

        /// <summary>
        /// CostItemID
        /// </summary>
        [JsonProperty]
        public int CostItemID { get; private set; }

        /// <summary>
        /// CostAmount
        /// </summary>
        [JsonProperty]
        public int CostAmount { get; private set; }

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
        public static implicit operator bool (StatuePart exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class StatuePartConfig : Config<StatuePart>
    {
    }

    /// <summary>
    /// export excel StatuePart data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config StatuePartConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, StatuePart> statuePartConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static StatuePart propStatuePartById(int nId)
        {
            StatuePart data;
            if (!statuePartConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(StatuePart).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}