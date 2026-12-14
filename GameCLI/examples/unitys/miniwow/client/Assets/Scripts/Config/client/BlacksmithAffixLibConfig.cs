using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class BlacksmithAffixLib
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Lib
        /// </summary>
        [JsonProperty]
        public int Lib { get; private set; }

        /// <summary>
        /// PackID
        /// </summary>
        [JsonProperty]
        public int PackID { get; private set; }

        /// <summary>
        /// Weight
        /// </summary>
        [JsonProperty]
        public int Weight { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (BlacksmithAffixLib exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class BlacksmithAffixLibConfig : Config<BlacksmithAffixLib>
    {
    }

    /// <summary>
    /// export excel BlacksmithAffixLib data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config BlacksmithAffixLibConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, BlacksmithAffixLib> blacksmithAffixLibConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static BlacksmithAffixLib propBlacksmithAffixLibById(int nId)
        {
            BlacksmithAffixLib data;
            if (!blacksmithAffixLibConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(BlacksmithAffixLib).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}