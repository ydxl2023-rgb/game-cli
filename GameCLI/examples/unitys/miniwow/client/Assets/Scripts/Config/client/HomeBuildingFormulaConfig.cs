using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class HomeBuildingFormula
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// IconPath
        /// </summary>
        [JsonProperty]
        public string IconPath { get; private set; }

        /// <summary>
        /// OriginalWidth
        /// </summary>
        [JsonProperty]
        public int OriginalWidth { get; private set; }

        /// <summary>
        /// OriginalHeight
        /// </summary>
        [JsonProperty]
        public int OriginalHeight { get; private set; }

        /// <summary>
        /// OffsetX
        /// </summary>
        [JsonProperty]
        public int OffsetX { get; private set; }

        /// <summary>
        /// OffsetY
        /// </summary>
        [JsonProperty]
        public int OffsetY { get; private set; }

        /// <summary>
        /// PackedWidth
        /// </summary>
        [JsonProperty]
        public int PackedWidth { get; private set; }

        /// <summary>
        /// PackedHeight
        /// </summary>
        [JsonProperty]
        public int PackedHeight { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (HomeBuildingFormula exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class HomeBuildingFormulaConfig : Config<HomeBuildingFormula>
    {
    }

    /// <summary>
    /// export excel HomeBuildingFormula data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config HomeBuildingFormulaConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, HomeBuildingFormula> homeBuildingFormulaConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static HomeBuildingFormula propHomeBuildingFormulaById(int nId)
        {
            HomeBuildingFormula data;
            if (!homeBuildingFormulaConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(HomeBuildingFormula).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}