using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class Chapter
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
        /// Mode
        /// </summary>
        [JsonProperty]
        public int Mode { get; private set; }

        /// <summary>
        /// Levels
        /// </summary>
        [JsonProperty]
        public List<int> Levels { get; private set; }

        /// <summary>
        /// Awards
        /// </summary>
        [JsonProperty]
        public string Awards { get; private set; }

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
        public static implicit operator bool (Chapter exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ChapterConfig : Config<Chapter>
    {
    }

    /// <summary>
    /// export excel Chapter data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ChapterConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Chapter> chapterConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static Chapter propChapterById(int nId)
        {
            Chapter data;
            if (!chapterConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(Chapter).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}