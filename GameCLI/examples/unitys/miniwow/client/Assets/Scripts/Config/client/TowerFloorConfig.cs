using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class TowerFloor
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Layer
        /// </summary>
        [JsonProperty]
        public int Layer { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// Heros
        /// </summary>
        [JsonProperty]
        public List<int> Heros { get; private set; }

        /// <summary>
        /// FirstItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> FirstItemIDs { get; private set; }

        /// <summary>
        /// FirstAmounts
        /// </summary>
        [JsonProperty]
        public List<int> FirstAmounts { get; private set; }

        /// <summary>
        /// PreviewItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> PreviewItemIDs { get; private set; }

        /// <summary>
        /// PreviewWeights
        /// </summary>
        [JsonProperty]
        public List<int> PreviewWeights { get; private set; }

        /// <summary>
        /// NextRewardItemID
        /// </summary>
        [JsonProperty]
        public int NextRewardItemID { get; private set; }

        /// <summary>
        /// NextRewardCount
        /// </summary>
        [JsonProperty]
        public int NextRewardCount { get; private set; }

        /// <summary>
        /// NextID
        /// </summary>
        [JsonProperty]
        public int NextID { get; private set; }

        /// <summary>
        /// PreviousID
        /// </summary>
        [JsonProperty]
        public int PreviousID { get; private set; }

        /// <summary>
        /// DropItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> DropItemIDs { get; private set; }

        /// <summary>
        /// DropWeights
        /// </summary>
        [JsonProperty]
        public List<int> DropWeights { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (TowerFloor exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class TowerFloorConfig : Config<TowerFloor>
    {
    }

    /// <summary>
    /// export excel TowerFloor data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config TowerFloorConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, TowerFloor> towerFloorConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static TowerFloor propTowerFloorById(int nId)
        {
            TowerFloor data;
            if (!towerFloorConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(TowerFloor).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}