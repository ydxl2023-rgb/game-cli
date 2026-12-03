using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class Copy
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// GroupId
        /// </summary>
        [JsonProperty]
        public int GroupId { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public int Name { get; private set; }

        /// <summary>
        /// Type
        /// </summary>
        [JsonProperty]
        public string Type { get; private set; }

        /// <summary>
        /// ChapterId
        /// </summary>
        [JsonProperty]
        public int ChapterId { get; private set; }

        /// <summary>
        /// Icon
        /// </summary>
        [JsonProperty]
        public string Icon { get; private set; }

        /// <summary>
        /// Widget
        /// </summary>
        [JsonProperty]
        public string Widget { get; private set; }

        /// <summary>
        /// OpenConditicons
        /// </summary>
        [JsonProperty]
        public string OpenConditicons { get; private set; }

        /// <summary>
        /// FinishConditions
        /// </summary>
        [JsonProperty]
        public string FinishConditions { get; private set; }

        /// <summary>
        /// BeginStorys
        /// </summary>
        [JsonProperty]
        public string BeginStorys { get; private set; }

        /// <summary>
        /// EndStoys
        /// </summary>
        [JsonProperty]
        public string EndStoys { get; private set; }

        /// <summary>
        /// Awards
        /// </summary>
        [JsonProperty]
        public string Awards { get; private set; }

        /// <summary>
        /// Desc
        /// </summary>
        [JsonProperty]
        public string Desc { get; private set; }

        /// <summary>
        /// MissingFields
        /// </summary>
        [JsonProperty]
        public string MissingFields { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (Copy exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class CopyConfig : Config<Copy>
    {
    }

    /// <summary>
    /// export excel Copy data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config CopyConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Copy> copyConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static Copy propCopyById(int nId)
        {
            Copy data;
            if (!copyConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(Copy).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}