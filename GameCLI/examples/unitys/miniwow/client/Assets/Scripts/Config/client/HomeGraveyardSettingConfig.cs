using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class HomeGraveyardSetting
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// GoldID
        /// </summary>
        [JsonProperty]
        public int GoldID { get; private set; }

        /// <summary>
        /// SpeedUpCost
        /// </summary>
        [JsonProperty]
        public int SpeedUpCost { get; private set; }

        /// <summary>
        /// MoveSpeedTimes
        /// </summary>
        [JsonProperty]
        public float MoveSpeedTimes { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (HomeGraveyardSetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class HomeGraveyardSettingConfig : Config<HomeGraveyardSetting>
    {
    }

    /// <summary>
    /// export excel HomeGraveyardSetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config HomeGraveyardSettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, HomeGraveyardSetting> homeGraveyardSettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static HomeGraveyardSetting propHomeGraveyardSettingById(int nId)
        {
            HomeGraveyardSetting data;
            if (!homeGraveyardSettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(HomeGraveyardSetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}