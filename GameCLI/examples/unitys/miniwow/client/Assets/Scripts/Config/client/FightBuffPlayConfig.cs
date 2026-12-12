using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FightBuffPlay
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Particle
        /// </summary>
        [JsonProperty]
        public string Particle { get; private set; }

        /// <summary>
        /// Point
        /// </summary>
        [JsonProperty]
        public int Point { get; private set; }

        /// <summary>
        /// OffsetX
        /// </summary>
        [JsonProperty]
        public float OffsetX { get; private set; }

        /// <summary>
        /// OffsetY
        /// </summary>
        [JsonProperty]
        public float OffsetY { get; private set; }

        /// <summary>
        /// OffsetZ
        /// </summary>
        [JsonProperty]
        public float OffsetZ { get; private set; }

        /// <summary>
        /// PlayType
        /// </summary>
        [JsonProperty]
        public int PlayType { get; private set; }

        /// <summary>
        /// Delay
        /// </summary>
        [JsonProperty]
        public float Delay { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FightBuffPlay exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FightBuffPlayConfig : Config<FightBuffPlay>
    {
    }

    /// <summary>
    /// export excel FightBuffPlay data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FightBuffPlayConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FightBuffPlay> fightBuffPlayConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FightBuffPlay propFightBuffPlayById(int nId)
        {
            FightBuffPlay data;
            if (!fightBuffPlayConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FightBuffPlay).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}