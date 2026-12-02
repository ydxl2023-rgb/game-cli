using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FightPlay
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Clip
        /// </summary>
        [JsonProperty]
        public string Clip { get; private set; }

        /// <summary>
        /// Duration
        /// </summary>
        [JsonProperty]
        public float Duration { get; private set; }

        /// <summary>
        /// HitTimes
        /// </summary>
        [JsonProperty]
        public List<float> HitTimes { get; private set; }

        /// <summary>
        /// DamageDelay
        /// </summary>
        [JsonProperty]
        public float DamageDelay { get; private set; }

        /// <summary>
        /// AdditionalTime
        /// </summary>
        [JsonProperty]
        public float AdditionalTime { get; private set; }

        /// <summary>
        /// CastDelay
        /// </summary>
        [JsonProperty]
        public float CastDelay { get; private set; }

        /// <summary>
        /// Projectile
        /// </summary>
        [JsonProperty]
        public int Projectile { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FightPlay exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FightPlayConfig : Config<FightPlay>
    {
    }

    /// <summary>
    /// export excel FightPlay data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FightPlayConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FightPlay> fightPlayConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FightPlay propFightPlayById(int nId)
        {
            FightPlay data;
            if (!fightPlayConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FightPlay).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}