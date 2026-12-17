using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ManorWorkerFetter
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
        /// WorkerId
        /// </summary>
        [JsonProperty]
        public List<int> WorkerId { get; private set; }

        /// <summary>
        /// EffectType
        /// </summary>
        [JsonProperty]
        public int EffectType { get; private set; }

        /// <summary>
        /// EffectCoeA
        /// </summary>
        [JsonProperty]
        public int EffectCoeA { get; private set; }

        /// <summary>
        /// Desc
        /// </summary>
        [JsonProperty]
        public string Desc { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ManorWorkerFetter exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ManorWorkerFetterConfig : Config<ManorWorkerFetter>
    {
    }

    /// <summary>
    /// export excel ManorWorkerFetter data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ManorWorkerFetterConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ManorWorkerFetter> manorWorkerFetterConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ManorWorkerFetter propManorWorkerFetterById(int nId)
        {
            ManorWorkerFetter data;
            if (!manorWorkerFetterConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ManorWorkerFetter).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}