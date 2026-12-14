using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class IdleProduction
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// SourceOrder
        /// </summary>
        [JsonProperty]
        public int SourceOrder { get; private set; }

        /// <summary>
        /// ItemID
        /// </summary>
        [JsonProperty]
        public int ItemID { get; private set; }

        /// <summary>
        /// Hourly
        /// </summary>
        [JsonProperty]
        public int Hourly { get; private set; }

        /// <summary>
        /// UpTxt
        /// </summary>
        [JsonProperty]
        public string UpTxt { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (IdleProduction exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class IdleProductionConfig : Config<IdleProduction>
    {
    }

    /// <summary>
    /// export excel IdleProduction data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config IdleProductionConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, IdleProduction> idleProductionConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static IdleProduction propIdleProductionById(int nId)
        {
            IdleProduction data;
            if (!idleProductionConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(IdleProduction).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}