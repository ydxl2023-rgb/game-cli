using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ManorFunction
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
        /// Icon
        /// </summary>
        [JsonProperty]
        public string Icon { get; private set; }

        /// <summary>
        /// Feature
        /// </summary>
        [JsonProperty]
        public int Feature { get; private set; }

        /// <summary>
        /// Position
        /// </summary>
        [JsonProperty]
        public int Position { get; private set; }

        /// <summary>
        /// OnlySelf
        /// </summary>
        [JsonProperty]
        public int OnlySelf { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ManorFunction exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ManorFunctionConfig : Config<ManorFunction>
    {
    }

    /// <summary>
    /// export excel ManorFunction data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ManorFunctionConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ManorFunction> manorFunctionConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ManorFunction propManorFunctionById(int nId)
        {
            ManorFunction data;
            if (!manorFunctionConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ManorFunction).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}