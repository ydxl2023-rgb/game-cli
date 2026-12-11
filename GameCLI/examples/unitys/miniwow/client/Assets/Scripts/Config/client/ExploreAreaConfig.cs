using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ExploreArea
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// StageID
        /// </summary>
        [JsonProperty]
        public int StageID { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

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
        /// MapPath
        /// </summary>
        [JsonProperty]
        public string MapPath { get; private set; }

        /// <summary>
        /// DetailScene
        /// </summary>
        [JsonProperty]
        public string DetailScene { get; private set; }

        /// <summary>
        /// IconPath
        /// </summary>
        [JsonProperty]
        public string IconPath { get; private set; }

        /// <summary>
        /// RequiredBossIDs
        /// </summary>
        [JsonProperty]
        public List<int> RequiredBossIDs { get; private set; }

        /// <summary>
        /// RequiredServerDay
        /// </summary>
        [JsonProperty]
        public int RequiredServerDay { get; private set; }

        /// <summary>
        /// NeedServerOpenDay
        /// </summary>
        [JsonProperty]
        public int NeedServerOpenDay { get; private set; }

        /// <summary>
        /// BossIDs
        /// </summary>
        [JsonProperty]
        public List<int> BossIDs { get; private set; }

        /// <summary>
        /// RewardItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> RewardItemIDs { get; private set; }

        /// <summary>
        /// RewardAmounts
        /// </summary>
        [JsonProperty]
        public List<int> RewardAmounts { get; private set; }

        /// <summary>
        /// FixedBossX
        /// </summary>
        [JsonProperty]
        public float FixedBossX { get; private set; }

        /// <summary>
        /// FixedBossY
        /// </summary>
        [JsonProperty]
        public float FixedBossY { get; private set; }

        /// <summary>
        /// RandomX
        /// </summary>
        [JsonProperty]
        public List<float> RandomX { get; private set; }

        /// <summary>
        /// RandomY
        /// </summary>
        [JsonProperty]
        public List<float> RandomY { get; private set; }

        /// <summary>
        /// InitAdventurePoint
        /// </summary>
        [JsonProperty]
        public int InitAdventurePoint { get; private set; }

        /// <summary>
        /// RequiredBossTextIDs
        /// </summary>
        [JsonProperty]
        public List<int> RequiredBossTextIDs { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ExploreArea exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ExploreAreaConfig : Config<ExploreArea>
    {
    }

    /// <summary>
    /// export excel ExploreArea data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ExploreAreaConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ExploreArea> exploreAreaConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ExploreArea propExploreAreaById(int nId)
        {
            ExploreArea data;
            if (!exploreAreaConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ExploreArea).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}