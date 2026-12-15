using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class SevenDaySignDay
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// NeedDay
        /// </summary>
        [JsonProperty]
        public int NeedDay { get; private set; }

        /// <summary>
        /// ItemID
        /// </summary>
        [JsonProperty]
        public int ItemID { get; private set; }

        /// <summary>
        /// ItemNum
        /// </summary>
        [JsonProperty]
        public int ItemNum { get; private set; }

        /// <summary>
        /// AutoUse
        /// </summary>
        [JsonProperty]
        public bool AutoUse { get; private set; }

        /// <summary>
        /// HeroID
        /// </summary>
        [JsonProperty]
        public int HeroID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (SevenDaySignDay exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class SevenDaySignDayConfig : Config<SevenDaySignDay>
    {
    }

    /// <summary>
    /// export excel SevenDaySignDay data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config SevenDaySignDayConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, SevenDaySignDay> sevenDaySignDayConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static SevenDaySignDay propSevenDaySignDayById(int nId)
        {
            SevenDaySignDay data;
            if (!sevenDaySignDayConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(SevenDaySignDay).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}