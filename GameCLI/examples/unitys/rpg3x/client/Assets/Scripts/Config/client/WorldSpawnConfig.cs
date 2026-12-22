using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class WorldSpawn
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
        /// CharacterIds
        /// </summary>
        [JsonProperty]
        public List<int> CharacterIds { get; private set; }

        /// <summary>
        /// Count
        /// </summary>
        [JsonProperty]
        public int Count { get; private set; }

        /// <summary>
        /// CampId
        /// </summary>
        [JsonProperty]
        public int CampId { get; private set; }

        /// <summary>
        /// X
        /// </summary>
        [JsonProperty]
        public float X { get; private set; }

        /// <summary>
        /// Z
        /// </summary>
        [JsonProperty]
        public float Z { get; private set; }

        /// <summary>
        /// Spacing
        /// </summary>
        [JsonProperty]
        public float Spacing { get; private set; }

        /// <summary>
        /// Points
        /// </summary>
        [JsonProperty]
        public string Points { get; private set; }

        /// <summary>
        /// TargetBuildingId
        /// </summary>
        [JsonProperty]
        public int TargetBuildingId { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (WorldSpawn exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class WorldSpawnConfig : Config<WorldSpawn>
    {
    }

    /// <summary>
    /// export excel WorldSpawn data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config WorldSpawnConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, WorldSpawn> worldSpawnConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static WorldSpawn propWorldSpawnById(int nId)
        {
            WorldSpawn data;
            if (!worldSpawnConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(WorldSpawn).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}