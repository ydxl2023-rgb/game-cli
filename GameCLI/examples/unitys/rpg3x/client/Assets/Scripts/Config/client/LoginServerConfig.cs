using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class LoginServer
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
        /// Name
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// State
        /// </summary>
        [JsonProperty]
        public int State { get; private set; }

        /// <summary>
        /// Recommended
        /// </summary>
        [JsonProperty]
        public int Recommended { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (LoginServer exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class LoginServerConfig : Config<LoginServer>
    {
    }

    /// <summary>
    /// export excel LoginServer data
    /// </summary>
    public sealed partial class Excel
    {
        public const int LOGIN_SERVER_1 = 1;
        public const int LOGIN_SERVER_2 = 2;
        public const int LOGIN_SERVER_3 = 3;
        public const int LOGIN_SERVER_4 = 4;
        public const int LOGIN_SERVER_5 = 5;
        public const int LOGIN_SERVER_6 = 6;
        public const int LOGIN_SERVER_7 = 7;
        public const int LOGIN_SERVER_8 = 8;
        public const int LOGIN_SERVER_9 = 9;
        public const int LOGIN_SERVER_10 = 10;
        public const int LOGIN_SERVER_11 = 11;
        public const int LOGIN_SERVER_12 = 12;
        /// <summary>
        /// config LoginServerConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, LoginServer> loginServerConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static LoginServer propLoginServerById(int nId)
        {
            LoginServer data;
            if (!loginServerConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(LoginServer).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}