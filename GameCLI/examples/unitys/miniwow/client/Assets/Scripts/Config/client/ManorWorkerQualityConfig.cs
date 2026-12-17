using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ManorWorkerQuality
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
        /// UpCoeA
        /// </summary>
        [JsonProperty]
        public int UpCoeA { get; private set; }

        /// <summary>
        /// UpCoeB
        /// </summary>
        [JsonProperty]
        public float UpCoeB { get; private set; }

        /// <summary>
        /// UpCoeC
        /// </summary>
        [JsonProperty]
        public int UpCoeC { get; private set; }

        /// <summary>
        /// HelpCoeA
        /// </summary>
        [JsonProperty]
        public int HelpCoeA { get; private set; }

        /// <summary>
        /// HelpCoeB
        /// </summary>
        [JsonProperty]
        public float HelpCoeB { get; private set; }

        /// <summary>
        /// HelpCoeC
        /// </summary>
        [JsonProperty]
        public int HelpCoeC { get; private set; }

        /// <summary>
        /// UpgradeCeoA
        /// </summary>
        [JsonProperty]
        public float UpgradeCeoA { get; private set; }

        /// <summary>
        /// UpgradeCoeB
        /// </summary>
        [JsonProperty]
        public float UpgradeCoeB { get; private set; }

        /// <summary>
        /// BaseExp
        /// </summary>
        [JsonProperty]
        public int BaseExp { get; private set; }

        /// <summary>
        /// BaseCoe
        /// </summary>
        [JsonProperty]
        public float BaseCoe { get; private set; }

        /// <summary>
        /// BottomCoe
        /// </summary>
        [JsonProperty]
        public int BottomCoe { get; private set; }

        /// <summary>
        /// TopCoe
        /// </summary>
        [JsonProperty]
        public float TopCoe { get; private set; }

        /// <summary>
        /// ShowCoe
        /// </summary>
        [JsonProperty]
        public float ShowCoe { get; private set; }

        /// <summary>
        /// BreakItemID
        /// </summary>
        [JsonProperty]
        public int BreakItemID { get; private set; }

        /// <summary>
        /// BreakAmount
        /// </summary>
        [JsonProperty]
        public int BreakAmount { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ManorWorkerQuality exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ManorWorkerQualityConfig : Config<ManorWorkerQuality>
    {
    }

    /// <summary>
    /// export excel ManorWorkerQuality data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ManorWorkerQualityConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ManorWorkerQuality> manorWorkerQualityConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ManorWorkerQuality propManorWorkerQualityById(int nId)
        {
            ManorWorkerQuality data;
            if (!manorWorkerQualityConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ManorWorkerQuality).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}