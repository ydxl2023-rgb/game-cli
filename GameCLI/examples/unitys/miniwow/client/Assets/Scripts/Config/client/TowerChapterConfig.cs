using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class TowerChapter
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
        public int Name { get; private set; }

        /// <summary>
        /// Scene
        /// </summary>
        [JsonProperty]
        public string Scene { get; private set; }

        /// <summary>
        /// Icon
        /// </summary>
        [JsonProperty]
        public string Icon { get; private set; }

        /// <summary>
        /// BattleIcon
        /// </summary>
        [JsonProperty]
        public string BattleIcon { get; private set; }

        /// <summary>
        /// PointType
        /// </summary>
        [JsonProperty]
        public int PointType { get; private set; }

        /// <summary>
        /// Dungeon
        /// </summary>
        [JsonProperty]
        public List<int> Dungeon { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (TowerChapter exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class TowerChapterConfig : Config<TowerChapter>
    {
    }

    /// <summary>
    /// export excel TowerChapter data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config TowerChapterConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, TowerChapter> towerChapterConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static TowerChapter propTowerChapterById(int nId)
        {
            TowerChapter data;
            if (!towerChapterConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(TowerChapter).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}