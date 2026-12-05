using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class PlayMode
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
        /// Desc
        /// </summary>
        [JsonProperty]
        public int Desc { get; private set; }

        /// <summary>
        /// Mode
        /// </summary>
        [JsonProperty]
        public int Mode { get; private set; }

        /// <summary>
        /// Chapters
        /// </summary>
        [JsonProperty]
        public List<int> Chapters { get; private set; }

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
        public static implicit operator bool (PlayMode exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class PlayModeConfig : Config<PlayMode>
    {
    }

    /// <summary>
    /// export excel PlayMode data
    /// </summary>
    public sealed partial class Excel
    {
        public const int PLAY_MODE_ENDLESS = 10001;
        public const int PLAY_MODE_CHALLENGE = 10002;
        public const int PLAY_MODE_GAMECOPY = 10003;
        /// <summary>
        /// config PlayModeConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, PlayMode> playModeConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static PlayMode propPlayModeById(int nId)
        {
            PlayMode data;
            if (!playModeConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(PlayMode).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}