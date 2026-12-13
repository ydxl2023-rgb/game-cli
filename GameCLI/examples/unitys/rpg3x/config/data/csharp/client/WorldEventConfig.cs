using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class WorldEvent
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
        /// WorldId
        /// </summary>
        [JsonProperty]
        public int WorldId { get; private set; }

        /// <summary>
        /// Year
        /// </summary>
        [JsonProperty]
        public int Year { get; private set; }

        /// <summary>
        /// Month
        /// </summary>
        [JsonProperty]
        public int Month { get; private set; }

        /// <summary>
        /// Day
        /// </summary>
        [JsonProperty]
        public int Day { get; private set; }

        /// <summary>
        /// Season
        /// </summary>
        [JsonProperty]
        public int Season { get; private set; }

        /// <summary>
        /// Hour
        /// </summary>
        [JsonProperty]
        public int Hour { get; private set; }

        /// <summary>
        /// Minute
        /// </summary>
        [JsonProperty]
        public int Minute { get; private set; }

        /// <summary>
        /// Repeat
        /// </summary>
        [JsonProperty]
        public int Repeat { get; private set; }

        /// <summary>
        /// Condition
        /// </summary>
        [JsonProperty]
        public string Condition { get; private set; }

        /// <summary>
        /// Action
        /// </summary>
        [JsonProperty]
        public string Action { get; private set; }

        /// <summary>
        /// Args
        /// </summary>
        [JsonProperty]
        public string Args { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (WorldEvent exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class WorldEventConfig : Config<WorldEvent>
    {
    }

    /// <summary>
    /// export excel WorldEvent data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config WorldEventConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, WorldEvent> worldEventConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static WorldEvent propWorldEventById(int nId)
        {
            WorldEvent data;
            if (!worldEventConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(WorldEvent).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}