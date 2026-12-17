using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class MysticRealmWorkerPreview
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// MinDiff
        /// </summary>
        [JsonProperty]
        public int MinDiff { get; private set; }

        /// <summary>
        /// MaxDiff
        /// </summary>
        [JsonProperty]
        public int MaxDiff { get; private set; }

        /// <summary>
        /// WorkerIds
        /// </summary>
        [JsonProperty]
        public List<int> WorkerIds { get; private set; }

        /// <summary>
        /// Probabilities
        /// </summary>
        [JsonProperty]
        public List<int> Probabilities { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (MysticRealmWorkerPreview exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class MysticRealmWorkerPreviewConfig : Config<MysticRealmWorkerPreview>
    {
    }

    /// <summary>
    /// export excel MysticRealmWorkerPreview data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config MysticRealmWorkerPreviewConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, MysticRealmWorkerPreview> mysticRealmWorkerPreviewConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static MysticRealmWorkerPreview propMysticRealmWorkerPreviewById(int nId)
        {
            MysticRealmWorkerPreview data;
            if (!mysticRealmWorkerPreviewConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(MysticRealmWorkerPreview).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}