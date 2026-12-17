using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ManorResource
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// Desc
        /// </summary>
        [JsonProperty]
        public string Desc { get; private set; }

        /// <summary>
        /// Icon
        /// </summary>
        [JsonProperty]
        public string Icon { get; private set; }

        /// <summary>
        /// Level
        /// </summary>
        [JsonProperty]
        public int Level { get; private set; }

        /// <summary>
        /// HelpCombatPower
        /// </summary>
        [JsonProperty]
        public int HelpCombatPower { get; private set; }

        /// <summary>
        /// SpeedWeight
        /// </summary>
        [JsonProperty]
        public int SpeedWeight { get; private set; }

        /// <summary>
        /// MaxWorkerCount
        /// </summary>
        [JsonProperty]
        public int MaxWorkerCount { get; private set; }

        /// <summary>
        /// Type
        /// </summary>
        [JsonProperty]
        public int Type { get; private set; }

        /// <summary>
        /// Quality
        /// </summary>
        [JsonProperty]
        public int Quality { get; private set; }

        /// <summary>
        /// DropItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> DropItemIDs { get; private set; }

        /// <summary>
        /// DropMins
        /// </summary>
        [JsonProperty]
        public List<int> DropMins { get; private set; }

        /// <summary>
        /// DropMaxs
        /// </summary>
        [JsonProperty]
        public List<int> DropMaxs { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ManorResource exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ManorResourceConfig : Config<ManorResource>
    {
    }

    /// <summary>
    /// export excel ManorResource data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ManorResourceConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ManorResource> manorResourceConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ManorResource propManorResourceById(int nId)
        {
            ManorResource data;
            if (!manorResourceConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ManorResource).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}