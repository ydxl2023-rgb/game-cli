using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class BlacksmithEnhance
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// RecipeID
        /// </summary>
        [JsonProperty]
        public int RecipeID { get; private set; }

        /// <summary>
        /// Level
        /// </summary>
        [JsonProperty]
        public int Level { get; private set; }

        /// <summary>
        /// Attack
        /// </summary>
        [JsonProperty]
        public int Attack { get; private set; }

        /// <summary>
        /// Health
        /// </summary>
        [JsonProperty]
        public int Health { get; private set; }

        /// <summary>
        /// Armor
        /// </summary>
        [JsonProperty]
        public int Armor { get; private set; }

        /// <summary>
        /// NeedItems
        /// </summary>
        [JsonProperty]
        public List<int> NeedItems { get; private set; }

        /// <summary>
        /// NeedAmounts
        /// </summary>
        [JsonProperty]
        public List<int> NeedAmounts { get; private set; }

        /// <summary>
        /// ReturnItems
        /// </summary>
        [JsonProperty]
        public List<int> ReturnItems { get; private set; }

        /// <summary>
        /// ReturnAmounts
        /// </summary>
        [JsonProperty]
        public List<int> ReturnAmounts { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (BlacksmithEnhance exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class BlacksmithEnhanceConfig : Config<BlacksmithEnhance>
    {
    }

    /// <summary>
    /// export excel BlacksmithEnhance data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config BlacksmithEnhanceConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, BlacksmithEnhance> blacksmithEnhanceConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static BlacksmithEnhance propBlacksmithEnhanceById(int nId)
        {
            BlacksmithEnhance data;
            if (!blacksmithEnhanceConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(BlacksmithEnhance).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}