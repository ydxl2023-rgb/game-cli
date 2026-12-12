using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FightFailureTip
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// TitleTextID
        /// </summary>
        [JsonProperty]
        public int TitleTextID { get; private set; }

        /// <summary>
        /// IconPath
        /// </summary>
        [JsonProperty]
        public string IconPath { get; private set; }

        /// <summary>
        /// ConditionType
        /// </summary>
        [JsonProperty]
        public int ConditionType { get; private set; }

        /// <summary>
        /// ConditionValue
        /// </summary>
        [JsonProperty]
        public int ConditionValue { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FightFailureTip exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FightFailureTipConfig : Config<FightFailureTip>
    {
    }

    /// <summary>
    /// export excel FightFailureTip data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FightFailureTipConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FightFailureTip> fightFailureTipConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FightFailureTip propFightFailureTipById(int nId)
        {
            FightFailureTip data;
            if (!fightFailureTipConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FightFailureTip).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}