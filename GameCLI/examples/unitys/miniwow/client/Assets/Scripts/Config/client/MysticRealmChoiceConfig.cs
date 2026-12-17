using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class MysticRealmChoice
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Title
        /// </summary>
        [JsonProperty]
        public string Title { get; private set; }

        /// <summary>
        /// Desc
        /// </summary>
        [JsonProperty]
        public string Desc { get; private set; }

        /// <summary>
        /// Name1
        /// </summary>
        [JsonProperty]
        public string Name1 { get; private set; }

        /// <summary>
        /// Result1
        /// </summary>
        [JsonProperty]
        public string Result1 { get; private set; }

        /// <summary>
        /// Name2
        /// </summary>
        [JsonProperty]
        public string Name2 { get; private set; }

        /// <summary>
        /// Result2
        /// </summary>
        [JsonProperty]
        public string Result2 { get; private set; }

        /// <summary>
        /// Name3
        /// </summary>
        [JsonProperty]
        public string Name3 { get; private set; }

        /// <summary>
        /// Result3
        /// </summary>
        [JsonProperty]
        public string Result3 { get; private set; }

        /// <summary>
        /// Values
        /// </summary>
        [JsonProperty]
        public List<int> Values { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (MysticRealmChoice exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class MysticRealmChoiceConfig : Config<MysticRealmChoice>
    {
    }

    /// <summary>
    /// export excel MysticRealmChoice data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config MysticRealmChoiceConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, MysticRealmChoice> mysticRealmChoiceConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static MysticRealmChoice propMysticRealmChoiceById(int nId)
        {
            MysticRealmChoice data;
            if (!mysticRealmChoiceConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(MysticRealmChoice).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}