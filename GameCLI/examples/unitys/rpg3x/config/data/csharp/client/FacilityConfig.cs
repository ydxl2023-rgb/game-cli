using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class Facility
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// NumID
        /// </summary>
        [JsonProperty]
        public int NumID { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// BuildingId
        /// </summary>
        [JsonProperty]
        public int BuildingId { get; private set; }

        /// <summary>
        /// ScenePath
        /// </summary>
        [JsonProperty]
        public string ScenePath { get; private set; }

        /// <summary>
        /// NpcCharacterId
        /// </summary>
        [JsonProperty]
        public int NpcCharacterId { get; private set; }

        /// <summary>
        /// X
        /// </summary>
        [JsonProperty]
        public float X { get; private set; }

        /// <summary>
        /// Y
        /// </summary>
        [JsonProperty]
        public float Y { get; private set; }

        /// <summary>
        /// Z
        /// </summary>
        [JsonProperty]
        public float Z { get; private set; }

        /// <summary>
        /// Yaw
        /// </summary>
        [JsonProperty]
        public float Yaw { get; private set; }

        /// <summary>
        /// Radius
        /// </summary>
        [JsonProperty]
        public float Radius { get; private set; }

        /// <summary>
        /// Function
        /// </summary>
        [JsonProperty]
        public string Function { get; private set; }

        /// <summary>
        /// UnlockTask
        /// </summary>
        [JsonProperty]
        public int UnlockTask { get; private set; }

        /// <summary>
        /// RepairModel
        /// </summary>
        [JsonProperty]
        public string RepairModel { get; private set; }

        /// <summary>
        /// RepairEffect
        /// </summary>
        [JsonProperty]
        public string RepairEffect { get; private set; }

        /// <summary>
        /// RepairDuration
        /// </summary>
        [JsonProperty]
        public float RepairDuration { get; private set; }

        /// <summary>
        /// RepairButtonHeight
        /// </summary>
        [JsonProperty]
        public float RepairButtonHeight { get; private set; }

        /// <summary>
        /// RepairHidePaths
        /// </summary>
        [JsonProperty]
        public List<string> RepairHidePaths { get; private set; }

        /// <summary>
        /// NpcName
        /// </summary>
        [JsonProperty]
        public string NpcName { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (Facility exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FacilityConfig : Config<Facility>
    {
    }

    /// <summary>
    /// export excel Facility data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FacilityConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Facility> facilityConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static Facility propFacilityById(int nId)
        {
            Facility data;
            if (!facilityConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(Facility).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}