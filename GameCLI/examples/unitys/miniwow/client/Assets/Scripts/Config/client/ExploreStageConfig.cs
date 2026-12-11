using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ExploreStage
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// IconPath
        /// </summary>
        [JsonProperty]
        public string IconPath { get; private set; }

        /// <summary>
        /// AreaIDs
        /// </summary>
        [JsonProperty]
        public List<int> AreaIDs { get; private set; }

        /// <summary>
        /// MinLevel
        /// </summary>
        [JsonProperty]
        public int MinLevel { get; private set; }

        /// <summary>
        /// MaxLevel
        /// </summary>
        [JsonProperty]
        public int MaxLevel { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ExploreStage exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ExploreStageConfig : Config<ExploreStage>
    {
    }

    /// <summary>
    /// export excel ExploreStage data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ExploreStageConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ExploreStage> exploreStageConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ExploreStage propExploreStageById(int nId)
        {
            ExploreStage data;
            if (!exploreStageConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ExploreStage).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}