using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class AttrFactor
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Walk
        /// </summary>
        [JsonProperty]
        public int Walk { get; private set; }

        /// <summary>
        /// Speed
        /// </summary>
        [JsonProperty]
        public int Speed { get; private set; }

        /// <summary>
        /// AngularSpeed
        /// </summary>
        [JsonProperty]
        public int AngularSpeed { get; private set; }

        /// <summary>
        /// Strength
        /// </summary>
        [JsonProperty]
        public double Strength { get; private set; }

        /// <summary>
        /// Agility
        /// </summary>
        [JsonProperty]
        public double Agility { get; private set; }

        /// <summary>
        /// Wit
        /// </summary>
        [JsonProperty]
        public double Wit { get; private set; }

        /// <summary>
        /// Stamina
        /// </summary>
        [JsonProperty]
        public double Stamina { get; private set; }

        /// <summary>
        /// Spirit
        /// </summary>
        [JsonProperty]
        public double Spirit { get; private set; }

        /// <summary>
        /// Hp
        /// </summary>
        [JsonProperty]
        public double Hp { get; private set; }

        /// <summary>
        /// Mp
        /// </summary>
        [JsonProperty]
        public double Mp { get; private set; }

        /// <summary>
        /// Attack
        /// </summary>
        [JsonProperty]
        public double Attack { get; private set; }

        /// <summary>
        /// Defense
        /// </summary>
        [JsonProperty]
        public double Defense { get; private set; }

        /// <summary>
        /// HitRate
        /// </summary>
        [JsonProperty]
        public int HitRate { get; private set; }

        /// <summary>
        /// DodgeRate
        /// </summary>
        [JsonProperty]
        public int DodgeRate { get; private set; }

        /// <summary>
        /// BlockRate
        /// </summary>
        [JsonProperty]
        public int BlockRate { get; private set; }

        /// <summary>
        /// CriticalRate
        /// </summary>
        [JsonProperty]
        public int CriticalRate { get; private set; }

        /// <summary>
        /// CriticalStrikeRate
        /// </summary>
        [JsonProperty]
        public int CriticalStrikeRate { get; private set; }

        /// <summary>
        /// Light
        /// </summary>
        [JsonProperty]
        public int Light { get; private set; }

        /// <summary>
        /// Fire
        /// </summary>
        [JsonProperty]
        public int Fire { get; private set; }

        /// <summary>
        /// Ice
        /// </summary>
        [JsonProperty]
        public int Ice { get; private set; }

        /// <summary>
        /// Dark
        /// </summary>
        [JsonProperty]
        public int Dark { get; private set; }

        /// <summary>
        /// Version
        /// </summary>
        [JsonProperty]
        public int Version { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (AttrFactor exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class AttrFactorConfig : Config<AttrFactor>
    {
    }

    /// <summary>
    /// export excel AttrFactor data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config AttrFactorConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, AttrFactor> attrFactorConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static AttrFactor propAttrFactorById(int nId)
        {
            AttrFactor data;
            if (!attrFactorConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(AttrFactor).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}