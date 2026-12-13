using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class RecruitCallPool
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// PoolID
        /// </summary>
        [JsonProperty]
        public int PoolID { get; private set; }

        /// <summary>
        /// HeroID
        /// </summary>
        [JsonProperty]
        public int HeroID { get; private set; }

        /// <summary>
        /// Probability
        /// </summary>
        [JsonProperty]
        public int Probability { get; private set; }

        /// <summary>
        /// NeedActive
        /// </summary>
        [JsonProperty]
        public bool NeedActive { get; private set; }

        /// <summary>
        /// WishWeight
        /// </summary>
        [JsonProperty]
        public int WishWeight { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (RecruitCallPool exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class RecruitCallPoolConfig : Config<RecruitCallPool>
    {
    }

    /// <summary>
    /// export excel RecruitCallPool data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config RecruitCallPoolConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, RecruitCallPool> recruitCallPoolConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static RecruitCallPool propRecruitCallPoolById(int nId)
        {
            RecruitCallPool data;
            if (!recruitCallPoolConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(RecruitCallPool).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}