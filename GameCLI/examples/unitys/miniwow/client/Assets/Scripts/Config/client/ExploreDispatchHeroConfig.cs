using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ExploreDispatchHero
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// ActorID
        /// </summary>
        [JsonProperty]
        public int ActorID { get; private set; }

        /// <summary>
        /// ReturnX
        /// </summary>
        [JsonProperty]
        public float ReturnX { get; private set; }

        /// <summary>
        /// ReturnY
        /// </summary>
        [JsonProperty]
        public float ReturnY { get; private set; }

        /// <summary>
        /// ReturnZ
        /// </summary>
        [JsonProperty]
        public float ReturnZ { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ExploreDispatchHero exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ExploreDispatchHeroConfig : Config<ExploreDispatchHero>
    {
    }

    /// <summary>
    /// export excel ExploreDispatchHero data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ExploreDispatchHeroConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ExploreDispatchHero> exploreDispatchHeroConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ExploreDispatchHero propExploreDispatchHeroById(int nId)
        {
            ExploreDispatchHero data;
            if (!exploreDispatchHeroConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ExploreDispatchHero).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}