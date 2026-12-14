using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class IdleSetting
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
        /// MinSeconds
        /// </summary>
        [JsonProperty]
        public int MinSeconds { get; private set; }

        /// <summary>
        /// MaxSeconds
        /// </summary>
        [JsonProperty]
        public int MaxSeconds { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (IdleSetting exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class IdleSettingConfig : Config<IdleSetting>
    {
    }

    /// <summary>
    /// export excel IdleSetting data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config IdleSettingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, IdleSetting> idleSettingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static IdleSetting propIdleSettingById(int nId)
        {
            IdleSetting data;
            if (!idleSettingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(IdleSetting).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}