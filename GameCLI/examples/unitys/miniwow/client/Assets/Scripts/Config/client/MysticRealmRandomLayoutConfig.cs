using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class MysticRealmRandomLayout
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// NodeNum
        /// </summary>
        [JsonProperty]
        public int NodeNum { get; private set; }

        /// <summary>
        /// NodeIds
        /// </summary>
        [JsonProperty]
        public List<int> NodeIds { get; private set; }

        /// <summary>
        /// Weights
        /// </summary>
        [JsonProperty]
        public List<int> Weights { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (MysticRealmRandomLayout exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class MysticRealmRandomLayoutConfig : Config<MysticRealmRandomLayout>
    {
    }

    /// <summary>
    /// export excel MysticRealmRandomLayout data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config MysticRealmRandomLayoutConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, MysticRealmRandomLayout> mysticRealmRandomLayoutConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static MysticRealmRandomLayout propMysticRealmRandomLayoutById(int nId)
        {
            MysticRealmRandomLayout data;
            if (!mysticRealmRandomLayoutConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(MysticRealmRandomLayout).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}