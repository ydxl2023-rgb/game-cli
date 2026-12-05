using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class EquipEntry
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
        public int Name { get; private set; }

        /// <summary>
        /// GroupId
        /// </summary>
        [JsonProperty]
        public int GroupId { get; private set; }

        /// <summary>
        /// Level
        /// </summary>
        [JsonProperty]
        public int Level { get; private set; }

        /// <summary>
        /// Type
        /// </summary>
        [JsonProperty]
        public int Type { get; private set; }

        /// <summary>
        /// Effect (JSON)
        /// </summary>
        [JsonProperty]
        public string Effect { get; private set; }

        /// <summary>
        /// ProfessionTypes
        /// </summary>
        [JsonProperty]
        public List<int> ProfessionTypes { get; private set; }

        /// <summary>
        /// PartTypes
        /// </summary>
        [JsonProperty]
        public List<int> PartTypes { get; private set; }

        /// <summary>
        /// EffectDescId
        /// </summary>
        [JsonProperty]
        public int EffectDescId { get; private set; }

        /// <summary>
        /// MissingFields
        /// </summary>
        [JsonProperty]
        public string MissingFields { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (EquipEntry exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class EquipEntryConfig : Config<EquipEntry>
    {
    }

    /// <summary>
    /// export excel EquipEntry data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config EquipEntryConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, EquipEntry> equipEntryConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static EquipEntry propEquipEntryById(int nId)
        {
            EquipEntry data;
            if (!equipEntryConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(EquipEntry).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}