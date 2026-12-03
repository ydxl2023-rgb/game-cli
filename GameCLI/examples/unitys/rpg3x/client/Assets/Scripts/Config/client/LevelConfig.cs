using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class Level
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
        /// Difficulty
        /// </summary>
        [JsonProperty]
        public int Difficulty { get; private set; }

        /// <summary>
        /// SceneID
        /// </summary>
        [JsonProperty]
        public int SceneID { get; private set; }

        /// <summary>
        /// PlayMode
        /// </summary>
        [JsonProperty]
        public int PlayMode { get; private set; }

        /// <summary>
        /// Awards
        /// </summary>
        [JsonProperty]
        public string Awards { get; private set; }

        /// <summary>
        /// Bgm
        /// </summary>
        [JsonProperty]
        public string Bgm { get; private set; }

        /// <summary>
        /// Banner
        /// </summary>
        [JsonProperty]
        public string Banner { get; private set; }

        /// <summary>
        /// Version
        /// </summary>
        [JsonProperty]
        public string Version { get; private set; }

        /// <summary>
        /// MissingFields
        /// </summary>
        [JsonProperty]
        public string MissingFields { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (Level exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class LevelConfig : Config<Level>
    {
    }

    /// <summary>
    /// export excel Level data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config LevelConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Level> levelConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static Level propLevelById(int nId)
        {
            Level data;
            if (!levelConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(Level).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}