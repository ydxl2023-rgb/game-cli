using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class MysticRealmScene
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// MainId
        /// </summary>
        [JsonProperty]
        public int MainId { get; private set; }

        /// <summary>
        /// Level
        /// </summary>
        [JsonProperty]
        public int Level { get; private set; }

        /// <summary>
        /// Type
        /// </summary>
        [JsonProperty]
        public int Type { get; private set; }

        /// <summary>
        /// LayoutIds
        /// </summary>
        [JsonProperty]
        public List<int> LayoutIds { get; private set; }

        /// <summary>
        /// Weights
        /// </summary>
        [JsonProperty]
        public List<int> Weights { get; private set; }

        /// <summary>
        /// ResourceId
        /// </summary>
        [JsonProperty]
        public int ResourceId { get; private set; }

        /// <summary>
        /// BattleId
        /// </summary>
        [JsonProperty]
        public int BattleId { get; private set; }

        /// <summary>
        /// BattleNeedPower
        /// </summary>
        [JsonProperty]
        public int BattleNeedPower { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (MysticRealmScene exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class MysticRealmSceneConfig : Config<MysticRealmScene>
    {
    }

    /// <summary>
    /// export excel MysticRealmScene data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config MysticRealmSceneConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, MysticRealmScene> mysticRealmSceneConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static MysticRealmScene propMysticRealmSceneById(int nId)
        {
            MysticRealmScene data;
            if (!mysticRealmSceneConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(MysticRealmScene).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}