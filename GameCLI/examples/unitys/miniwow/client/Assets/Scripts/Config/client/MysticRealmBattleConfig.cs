using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class MysticRealmBattle
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// RecommendPower
        /// </summary>
        [JsonProperty]
        public int RecommendPower { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (MysticRealmBattle exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class MysticRealmBattleConfig : Config<MysticRealmBattle>
    {
    }

    /// <summary>
    /// export excel MysticRealmBattle data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config MysticRealmBattleConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, MysticRealmBattle> mysticRealmBattleConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static MysticRealmBattle propMysticRealmBattleById(int nId)
        {
            MysticRealmBattle data;
            if (!mysticRealmBattleConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(MysticRealmBattle).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}