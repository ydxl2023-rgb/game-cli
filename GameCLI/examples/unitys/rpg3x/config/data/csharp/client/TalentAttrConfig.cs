using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class TalentAttr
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
        /// Level
        /// </summary>
        [JsonProperty]
        public int Level { get; private set; }

        /// <summary>
        /// GroupId
        /// </summary>
        [JsonProperty]
        public int GroupId { get; private set; }

        /// <summary>
        /// Conds
        /// </summary>
        [JsonProperty]
        public string Conds { get; private set; }

        /// <summary>
        /// Effects (JSON)
        /// </summary>
        [JsonProperty]
        public string Effects { get; private set; }

        /// <summary>
        /// Prompt
        /// </summary>
        [JsonProperty]
        public string Prompt { get; private set; }

        /// <summary>
        /// Version
        /// </summary>
        [JsonProperty]
        public string Version { get; private set; }

        /// <summary>
        /// MissingFields
        /// </summary>
        [JsonProperty]
        public string MissingFields { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (TalentAttr exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class TalentAttrConfig : Config<TalentAttr>
    {
    }

    /// <summary>
    /// export excel TalentAttr data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config TalentAttrConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, TalentAttr> talentAttrConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static TalentAttr propTalentAttrById(int nId)
        {
            TalentAttr data;
            if (!talentAttrConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(TalentAttr).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}