using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RelicSetEffect
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// SetID
        /// </summary>
        [JsonProperty]
        public int SetID { get; private set; }

        /// <summary>
        /// Star
        /// </summary>
        [JsonProperty]
        public int Star { get; private set; }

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
        public static implicit operator bool (RelicSetEffect exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RelicSetEffectConfig : Config<RelicSetEffect>
    {
    }

    /// <summary>
    /// export excel RelicSetEffect data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RelicSetEffectConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RelicSetEffect> relicSetEffectConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RelicSetEffect propRelicSetEffectById(int nId)
        {
            RelicSetEffect data;
            if (!relicSetEffectConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RelicSetEffect).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}