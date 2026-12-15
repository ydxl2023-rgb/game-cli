using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FirstRechargeRewards
    {
        /// <summary>
        /// Rewards
        /// </summary>
        [JsonProperty]
        public int Id { get; private set; }

        /// <summary>
        /// Rewards
        /// </summary>
        [JsonProperty]
        public long Num { get; private set; }
    }

    [System.Serializable]
    public class FirstRecharge
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Rewards
        /// </summary>
        [JsonProperty]
        public List<FirstRechargeRewards> Rewards { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FirstRecharge exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FirstRechargeConfig : Config<FirstRecharge>
    {
    }

    /// <summary>
    /// export excel FirstRecharge data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FirstRechargeConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FirstRecharge> firstRechargeConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FirstRecharge propFirstRechargeById(int nId)
        {
            FirstRecharge data;
            if (!firstRechargeConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FirstRecharge).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}