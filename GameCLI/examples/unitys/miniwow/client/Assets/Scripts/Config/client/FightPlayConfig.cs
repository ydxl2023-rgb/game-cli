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
        /// BulletDelay
        /// </summary>
        [JsonProperty]
        public float BulletDelay { get; private set; }

        /// <summary>
        /// BulletMoveTime
        /// </summary>
        [JsonProperty]
        public float BulletMoveTime { get; private set; }

        /// <summary>
        /// BulletStartX
        /// </summary>
        [JsonProperty]
        public float BulletStartX { get; private set; }

        /// <summary>
        /// BulletStartY
        /// </summary>
        [JsonProperty]
        public float BulletStartY { get; private set; }

        /// <summary>
        /// BulletStartZ
        /// </summary>
        [JsonProperty]
        public float BulletStartZ { get; private set; }

        /// <summary>
        /// BulletEndX
        /// </summary>
        [JsonProperty]
        public float BulletEndX { get; private set; }

        /// <summary>
        /// BulletEndY
        /// </summary>
        [JsonProperty]
        public float BulletEndY { get; private set; }

        /// <summary>
        /// BulletEndZ
        /// </summary>
        [JsonProperty]
        public float BulletEndZ { get; private set; }

        /// <summary>
        /// HitX
        /// </summary>
        [JsonProperty]
        public float HitX { get; private set; }

        /// <summary>
        /// HitY
        /// </summary>
        [JsonProperty]
        public float HitY { get; private set; }

        /// <summary>
        /// HitZ
        /// </summary>
        [JsonProperty]
        public float HitZ { get; private set; }

        /// <summary>
        /// HitAtFeet
        /// </summary>
        [JsonProperty]
        public bool HitAtFeet { get; private set; }

        /// <summary>
        /// SourceCastDelay
        /// </summary>
        [JsonProperty]
        public float SourceCastDelay { get; private set; }

        /// <summary>
        /// SourceCastX
        /// </summary>
        [JsonProperty]
        public float SourceCastX { get; private set; }

        /// <summary>
        /// SourceCastY
        /// </summary>
        [JsonProperty]
        public float SourceCastY { get; private set; }

        /// <summary>
        /// SourceCastZ
        /// </summary>
        [JsonProperty]
        public float SourceCastZ { get; private set; }

        /// <summary>
        /// AnimationClips
        /// </summary>
        [JsonProperty]
        public List<string> AnimationClips { get; private set; }

        /// <summary>
        /// AnimationDurations
        /// </summary>
        [JsonProperty]
        public List<float> AnimationDurations { get; private set; }

        /// <summary>
        /// CastParticleKeys
        /// </summary>
        [JsonProperty]
        public List<string> CastParticleKeys { get; private set; }

        /// <summary>
        /// CastDelays
        /// </summary>
        [JsonProperty]
        public List<float> CastDelays { get; private set; }

        /// <summary>
        /// CastX
        /// </summary>
        [JsonProperty]
        public List<float> CastX { get; private set; }

        /// <summary>
        /// CastY
        /// </summary>
        [JsonProperty]
        public List<float> CastY { get; private set; }

        /// <summary>
        /// CastZ
        /// </summary>
        [JsonProperty]
        public List<float> CastZ { get; private set; }

        /// <summary>
        /// HideDelay
        /// </summary>
        [JsonProperty]
        public float HideDelay { get; private set; }

        /// <summary>
        /// HideDuration
        /// </summary>
        [JsonProperty]
        public float HideDuration { get; private set; }

        /// <summary>
        /// SoundKeys
        /// </summary>
        [JsonProperty]
        public List<string> SoundKeys { get; private set; }

        /// <summary>
        /// SoundVolumes
        /// </summary>
        [JsonProperty]
        public List<float> SoundVolumes { get; private set; }

        /// <summary>
        /// SoundDelays
        /// </summary>
        [JsonProperty]
        public List<float> SoundDelays { get; private set; }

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