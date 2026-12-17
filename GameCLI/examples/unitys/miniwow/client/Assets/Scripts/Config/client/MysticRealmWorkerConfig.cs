using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class MysticRealmWorker
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Ap
        /// </summary>
        [JsonProperty]
        public int Ap { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (MysticRealmWorker exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class MysticRealmWorkerConfig : Config<MysticRealmWorker>
    {
    }

    /// <summary>
    /// export excel MysticRealmWorker data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config MysticRealmWorkerConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, MysticRealmWorker> mysticRealmWorkerConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static MysticRealmWorker propMysticRealmWorkerById(int nId)
        {
            MysticRealmWorker data;
            if (!mysticRealmWorkerConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(MysticRealmWorker).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}