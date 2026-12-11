using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ExploreDispatchSetting
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// RequiredTaskID
        /// </summary>
        [JsonProperty]
        public int RequiredTaskID { get; private set; }

        /// <summary>
        /// AreaID
        /// </summary>
        [JsonProperty]
        public int AreaID { get; private set; }

        /// <summary>
        /// MaxHeroes
        /// </summary>
        [JsonProperty]
        public int MaxHeroes { get; private set; }

        /// <summary>
        /// InitialPower
        /// </summary>
        [JsonProperty]
        public int InitialPower { get; private set; }

        /// <summary>
        /// EventPowerCost
        /// </summary>
        [JsonProperty]
        public int EventPowerCost { get; private set; }

        /// <summary>
        /// MapMoveSpeed
        /// </summary>
        [JsonProperty]
        public float MapMoveSpeed { get; private set; }

        /// <summary>
        /// MapReturnSpeed
        /// </summary>
        [JsonProperty]
        public float MapReturnSpeed { get; private set; }

        /// <summary>
        /// ExitX
        /// </summary>
        [JsonProperty]
        public float ExitX { get; private set; }

        /// <summary>
        /// ExitY
        /// </summary>
        [JsonProperty]
        public float ExitY { get; private set; }

        /// <summary>
        /// ExitZ
        /// </summary>
        [JsonProperty]
        public float ExitZ { get; private set; }

        /// <summary>
        /// TransferX
        /// </summary>
        [JsonProperty]
        public float TransferX { get; private set; }

        /// <summary>
        /// TransferY
        /// </summary>
        [JsonProperty]
        public float TransferY { get; private set; }

        /// <summary>
        /// TransferZ
        /// </summary>
        [JsonProperty]
        public float TransferZ { get; private set; }

        /// <summary>
        /// ReturnMoveSpeed
        /// </summary>
        [JsonProperty]
        public float ReturnMoveSpeed { get; private set; }

        /// <summary>
        /// WorldHeroMoveSpeed
        /// </summary>
        [JsonProperty]
        public float WorldHeroMoveSpeed { get; private set; }

        /// <summary>
        /// HuntingRuleID
        /// </summary>
        [JsonProperty]
        public int HuntingRuleID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ExploreDispatchSetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ExploreDispatchSettingConfig : Config<ExploreDispatchSetting>
    {
    }

    /// <summary>
    /// export excel ExploreDispatchSetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ExploreDispatchSettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ExploreDispatchSetting> exploreDispatchSettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ExploreDispatchSetting propExploreDispatchSettingById(int nId)
        {
            ExploreDispatchSetting data;
            if (!exploreDispatchSettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ExploreDispatchSetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}