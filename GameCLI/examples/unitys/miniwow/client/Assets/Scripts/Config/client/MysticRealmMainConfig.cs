using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class MysticRealmMain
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
        /// override bool operator
        /// </summary>
        public static implicit operator bool (MysticRealmMain exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class MysticRealmMainConfig : Config<MysticRealmMain>
    {
    }

    /// <summary>
    /// export excel MysticRealmMain data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config MysticRealmMainConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, MysticRealmMain> mysticRealmMainConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static MysticRealmMain propMysticRealmMainById(int nId)
        {
            MysticRealmMain data;
            if (!mysticRealmMainConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(MysticRealmMain).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}