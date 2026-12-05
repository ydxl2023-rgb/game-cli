using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class EquipMainAttr
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Level
        /// </summary>
        [JsonProperty]
        public int Level { get; private set; }

        /// <summary>
        /// Attack
        /// </summary>
        [JsonProperty]
        public List<int> Attack { get; private set; }

        /// <summary>
        /// Defense
        /// </summary>
        [JsonProperty]
        public List<int> Defense { get; private set; }

        /// <summary>
        /// Strength
        /// </summary>
        [JsonProperty]
        public List<int> Strength { get; private set; }

        /// <summary>
        /// Agility
        /// </summary>
        [JsonProperty]
        public List<int> Agility { get; private set; }

        /// <summary>
        /// Wit
        /// </summary>
        [JsonProperty]
        public List<int> Wit { get; private set; }

        /// <summary>
        /// Stamina
        /// </summary>
        [JsonProperty]
        public List<int> Stamina { get; private set; }

        /// <summary>
        /// Spirit
        /// </summary>
        [JsonProperty]
        public List<int> Spirit { get; private set; }

        /// <summary>
        /// HitRate
        /// </summary>
        [JsonProperty]
        public List<int> HitRate { get; private set; }

        /// <summary>
        /// DodgeRate
        /// </summary>
        [JsonProperty]
        public List<int> DodgeRate { get; private set; }

        /// <summary>
        /// BlockRate
        /// </summary>
        [JsonProperty]
        public List<int> BlockRate { get; private set; }

        /// <summary>
        /// CriticalRate
        /// </summary>
        [JsonProperty]
        public List<int> CriticalRate { get; private set; }

        /// <summary>
        /// CriticalStrikerate
        /// </summary>
        [JsonProperty]
        public List<int> CriticalStrikerate { get; private set; }

        /// <summary>
        /// Light
        /// </summary>
        [JsonProperty]
        public List<int> Light { get; private set; }

        /// <summary>
        /// Fire
        /// </summary>
        [JsonProperty]
        public List<int> Fire { get; private set; }

        /// <summary>
        /// Ice
        /// </summary>
        [JsonProperty]
        public List<int> Ice { get; private set; }

        /// <summary>
        /// Dark
        /// </summary>
        [JsonProperty]
        public List<int> Dark { get; private set; }

        /// <summary>
        /// Resolves (JSON)
        /// </summary>
        [JsonProperty]
        public string Resolves { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (EquipMainAttr exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class EquipMainAttrConfig : Config<EquipMainAttr>
    {
    }

    /// <summary>
    /// export excel EquipMainAttr data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config EquipMainAttrConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, EquipMainAttr> equipMainAttrConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static EquipMainAttr propEquipMainAttrById(int nId)
        {
            EquipMainAttr data;
            if (!equipMainAttrConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(EquipMainAttr).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}