using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RelicSet
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Members
        /// </summary>
        [JsonProperty]
        public List<int> Members { get; private set; }

        /// <summary>
        /// RequiredDay
        /// </summary>
        [JsonProperty]
        public int RequiredDay { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (RelicSet exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RelicSetConfig : Config<RelicSet>
    {
    }

    /// <summary>
    /// export excel RelicSet data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RelicSetConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RelicSet> relicSetConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RelicSet propRelicSetById(int nId)
        {
            RelicSet data;
            if (!relicSetConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RelicSet).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}