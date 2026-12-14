using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class BlacksmithAttribute
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// TypeID
        /// </summary>
        [JsonProperty]
        public int TypeID { get; private set; }

        /// <summary>
        /// Percent
        /// </summary>
        [JsonProperty]
        public int Percent { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// DescriptionTextID
        /// </summary>
        [JsonProperty]
        public int DescriptionTextID { get; private set; }

        /// <summary>
        /// AdditionTypeID
        /// </summary>
        [JsonProperty]
        public int AdditionTypeID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (BlacksmithAttribute exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class BlacksmithAttributeConfig : Config<BlacksmithAttribute>
    {
    }

    /// <summary>
    /// export excel BlacksmithAttribute data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config BlacksmithAttributeConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, BlacksmithAttribute> blacksmithAttributeConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static BlacksmithAttribute propBlacksmithAttributeById(int nId)
        {
            BlacksmithAttribute data;
            if (!blacksmithAttributeConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(BlacksmithAttribute).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}