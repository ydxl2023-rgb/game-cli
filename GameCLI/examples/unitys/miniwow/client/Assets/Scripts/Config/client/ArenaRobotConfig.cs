using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ArenaRobot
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
        /// Head
        /// </summary>
        [JsonProperty]
        public int Head { get; private set; }

        /// <summary>
        /// Body
        /// </summary>
        [JsonProperty]
        public int Body { get; private set; }

        /// <summary>
        /// Border
        /// </summary>
        [JsonProperty]
        public int Border { get; private set; }

        /// <summary>
        /// Heros
        /// </summary>
        [JsonProperty]
        public List<int> Heros { get; private set; }

        /// <summary>
        /// Scope
        /// </summary>
        [JsonProperty]
        public int Scope { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ArenaRobot exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ArenaRobotConfig : Config<ArenaRobot>
    {
    }

    /// <summary>
    /// export excel ArenaRobot data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ArenaRobotConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ArenaRobot> arenaRobotConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ArenaRobot propArenaRobotById(int nId)
        {
            ArenaRobot data;
            if (!arenaRobotConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ArenaRobot).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}