using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class Totem
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// TotemType
        /// </summary>
        [JsonProperty]
        public int TotemType { get; private set; }

        /// <summary>
        /// Tier
        /// </summary>
        [JsonProperty]
        public int Tier { get; private set; }

        /// <summary>
        /// Quality
        /// </summary>
        [JsonProperty]
        public int Quality { get; private set; }

        /// <summary>
        /// Slot
        /// </summary>
        [JsonProperty]
        public int Slot { get; private set; }

        /// <summary>
        /// AddNum
        /// </summary>
        [JsonProperty]
        public int AddNum { get; private set; }

        /// <summary>
        /// ItemID
        /// </summary>
        [JsonProperty]
        public int ItemID { get; private set; }

        /// <summary>
        /// Part
        /// </summary>
        [JsonProperty]
        public int Part { get; private set; }

        /// <summary>
        /// IconPath
        /// </summary>
        [JsonProperty]
        public string IconPath { get; private set; }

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
        /// RandomIDs
        /// </summary>
        [JsonProperty]
        public List<int> RandomIDs { get; private set; }

        /// <summary>
        /// RandomWeights
        /// </summary>
        [JsonProperty]
        public List<int> RandomWeights { get; private set; }

        /// <summary>
        /// NextID
        /// </summary>
        [JsonProperty]
        public int NextID { get; private set; }

        /// <summary>
        /// MaxQuality
        /// </summary>
        [JsonProperty]
        public int MaxQuality { get; private set; }

        /// <summary>
        /// PromotionItemID
        /// </summary>
        [JsonProperty]
        public int PromotionItemID { get; private set; }

        /// <summary>
        /// PromotionAmount
        /// </summary>
        [JsonProperty]
        public int PromotionAmount { get; private set; }

        /// <summary>
        /// DisassemblyItemID
        /// </summary>
        [JsonProperty]
        public int DisassemblyItemID { get; private set; }

        /// <summary>
        /// DisassemblyAmount
        /// </summary>
        [JsonProperty]
        public int DisassemblyAmount { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (Totem exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class TotemConfig : Config<Totem>
    {
    }

    /// <summary>
    /// export excel Totem data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config TotemConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Totem> totemConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static Totem propTotemById(int nId)
        {
            Totem data;
            if (!totemConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(Totem).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}