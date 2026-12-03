using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class EquipQualityRatio
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// MainAttrRatio
        /// </summary>
        [JsonProperty]
        public double MainAttrRatio { get; private set; }

        /// <summary>
        /// AttrNumbers (JSON)
        /// </summary>
        [JsonProperty]
        public string AttrNumbers { get; private set; }

        /// <summary>
        /// Entrys (JSON)
        /// </summary>
        [JsonProperty]
        public string Entrys { get; private set; }

        /// <summary>
        /// ViceAttrRatio (JSON)
        /// </summary>
        [JsonProperty]
        public string ViceAttrRatio { get; private set; }

        /// <summary>
        /// BackAttrRatio (JSON)
        /// </summary>
        [JsonProperty]
        public string BackAttrRatio { get; private set; }

        /// <summary>
        /// SlotAttrRatio (JSON)
        /// </summary>
        [JsonProperty]
        public string SlotAttrRatio { get; private set; }

        /// <summary>
        /// MosaicSlotTypes (JSON)
        /// </summary>
        [JsonProperty]
        public string MosaicSlotTypes { get; private set; }

        /// <summary>
        /// RecastRatio
        /// </summary>
        [JsonProperty]
        public double RecastRatio { get; private set; }

        /// <summary>
        /// CompositeRatio
        /// </summary>
        [JsonProperty]
        public double CompositeRatio { get; private set; }

        /// <summary>
        /// ForgeRatio
        /// </summary>
        [JsonProperty]
        public int ForgeRatio { get; private set; }

        /// <summary>
        /// StrengthRatio
        /// </summary>
        [JsonProperty]
        public double StrengthRatio { get; private set; }

        /// <summary>
        /// MeltRatio
        /// </summary>
        [JsonProperty]
        public double MeltRatio { get; private set; }

        /// <summary>
        /// InheritRatio
        /// </summary>
        [JsonProperty]
        public double InheritRatio { get; private set; }

        /// <summary>
        /// InheritStoneRatio
        /// </summary>
        [JsonProperty]
        public double InheritStoneRatio { get; private set; }

        /// <summary>
        /// StrengthProtectRatio
        /// </summary>
        [JsonProperty]
        public double StrengthProtectRatio { get; private set; }

        /// <summary>
        /// StrengthBrokenRatio
        /// </summary>
        [JsonProperty]
        public double StrengthBrokenRatio { get; private set; }

        /// <summary>
        /// ForgeStarRatio
        /// </summary>
        [JsonProperty]
        public double ForgeStarRatio { get; private set; }

        /// <summary>
        /// RecastStoneRatio
        /// </summary>
        [JsonProperty]
        public double RecastStoneRatio { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (EquipQualityRatio exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class EquipQualityRatioConfig : Config<EquipQualityRatio>
    {
    }

    /// <summary>
    /// export excel EquipQualityRatio data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config EquipQualityRatioConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, EquipQualityRatio> equipQualityRatioConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static EquipQualityRatio propEquipQualityRatioById(int nId)
        {
            EquipQualityRatio data;
            if (!equipQualityRatioConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(EquipQualityRatio).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}