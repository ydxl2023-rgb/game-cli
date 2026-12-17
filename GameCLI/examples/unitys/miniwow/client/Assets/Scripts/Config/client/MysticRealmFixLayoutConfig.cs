using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class MysticRealmFixLayout
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Node
        /// </summary>
        [JsonProperty]
        public List<int> Node { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (MysticRealmFixLayout exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class MysticRealmFixLayoutConfig : Config<MysticRealmFixLayout>
    {
    }

    /// <summary>
    /// export excel MysticRealmFixLayout data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config MysticRealmFixLayoutConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, MysticRealmFixLayout> mysticRealmFixLayoutConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static MysticRealmFixLayout propMysticRealmFixLayoutById(int nId)
        {
            MysticRealmFixLayout data;
            if (!mysticRealmFixLayoutConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(MysticRealmFixLayout).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}