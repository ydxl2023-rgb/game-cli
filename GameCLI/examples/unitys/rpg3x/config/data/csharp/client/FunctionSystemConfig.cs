using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FunctionSystem
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// NumID
        /// </summary>
        [JsonProperty]
        public int NumID { get; private set; }

        /// <summary>
        /// ClassType
        /// </summary>
        [JsonProperty]
        public string ClassType { get; private set; }

        /// <summary>
        /// InstallOnStartup
        /// </summary>
        [JsonProperty]
        public int InstallOnStartup { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FunctionSystem exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FunctionSystemConfig : Config<FunctionSystem>
    {
    }

    /// <summary>
    /// export excel FunctionSystem data
    /// </summary>
    public sealed partial class Excel
    {
        public const int SYSTEM_LOGIN = 1;
        public const int SYSTEM_MASTER = 2;
        public const int SYSTEM_HOME = 3;
        public const int SYSTEM_TASK = 4;
        public const int SYSTEM_BAG = 5;
        public const int SYSTEM_EQUIPMENT = 6;
        public const int SYSTEM_TALENT = 7;
        /// <summary>
        /// config FunctionSystemConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FunctionSystem> functionSystemConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FunctionSystem propFunctionSystemById(int nId)
        {
            FunctionSystem data;
            if (!functionSystemConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FunctionSystem).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}