using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FightProjectile
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// BulletKind
        /// </summary>
        [JsonProperty]
        public int BulletKind { get; private set; }

        /// <summary>
        /// HitPosition
        /// </summary>
        [JsonProperty]
        public int HitPosition { get; private set; }

        /// <summary>
        /// HitPoint
        /// </summary>
        [JsonProperty]
        public int HitPoint { get; private set; }

        /// <summary>
        /// FireTimes
        /// </summary>
        [JsonProperty]
        public List<float> FireTimes { get; private set; }

        /// <summary>
        /// MoveTime
        /// </summary>
        [JsonProperty]
        public float MoveTime { get; private set; }

        /// <summary>
        /// TotalTime
        /// </summary>
        [JsonProperty]
        public float TotalTime { get; private set; }

        /// <summary>
        /// PointHMin
        /// </summary>
        [JsonProperty]
        public float PointHMin { get; private set; }

        /// <summary>
        /// PointHMax
        /// </summary>
        [JsonProperty]
        public float PointHMax { get; private set; }

        /// <summary>
        /// PointVMin
        /// </summary>
        [JsonProperty]
        public float PointVMin { get; private set; }

        /// <summary>
        /// PointVMax
        /// </summary>
        [JsonProperty]
        public float PointVMax { get; private set; }

        /// <summary>
        /// Rotate
        /// </summary>
        [JsonProperty]
        public bool Rotate { get; private set; }

        /// <summary>
        /// Interval
        /// </summary>
        [JsonProperty]
        public float Interval { get; private set; }

        /// <summary>
        /// Reverse1
        /// </summary>
        [JsonProperty]
        public bool Reverse1 { get; private set; }

        /// <summary>
        /// Reverse2
        /// </summary>
        [JsonProperty]
        public bool Reverse2 { get; private set; }

        /// <summary>
        /// StartX
        /// </summary>
        [JsonProperty]
        public float StartX { get; private set; }

        /// <summary>
        /// StartY
        /// </summary>
        [JsonProperty]
        public float StartY { get; private set; }

        /// <summary>
        /// StartZ
        /// </summary>
        [JsonProperty]
        public float StartZ { get; private set; }

        /// <summary>
        /// EndX
        /// </summary>
        [JsonProperty]
        public float EndX { get; private set; }

        /// <summary>
        /// EndY
        /// </summary>
        [JsonProperty]
        public float EndY { get; private set; }

        /// <summary>
        /// EndZ
        /// </summary>
        [JsonProperty]
        public float EndZ { get; private set; }

        /// <summary>
        /// EjectTime
        /// </summary>
        [JsonProperty]
        public float EjectTime { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FightProjectile exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FightProjectileConfig : Config<FightProjectile>
    {
    }

    /// <summary>
    /// export excel FightProjectile data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FightProjectileConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FightProjectile> fightProjectileConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FightProjectile propFightProjectileById(int nId)
        {
            FightProjectile data;
            if (!fightProjectileConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FightProjectile).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}