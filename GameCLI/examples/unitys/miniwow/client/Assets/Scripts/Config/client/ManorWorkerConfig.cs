using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class ManorWorker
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
        /// Head
        /// </summary>
        [JsonProperty]
        public string Head { get; private set; }

        /// <summary>
        /// Model
        /// </summary>
        [JsonProperty]
        public string Model { get; private set; }

        /// <summary>
        /// ModelScale
        /// </summary>
        [JsonProperty]
        public int ModelScale { get; private set; }

        /// <summary>
        /// VerticalPivot
        /// </summary>
        [JsonProperty]
        public float VerticalPivot { get; private set; }

        /// <summary>
        /// PersonNum
        /// </summary>
        [JsonProperty]
        public int PersonNum { get; private set; }

        /// <summary>
        /// Desc
        /// </summary>
        [JsonProperty]
        public string Desc { get; private set; }

        /// <summary>
        /// Quality
        /// </summary>
        [JsonProperty]
        public int Quality { get; private set; }

        /// <summary>
        /// HelpCoe
        /// </summary>
        [JsonProperty]
        public float HelpCoe { get; private set; }

        /// <summary>
        /// ModelOffset
        /// </summary>
        [JsonProperty]
        public List<int> ModelOffset { get; private set; }

        /// <summary>
        /// TalentMin
        /// </summary>
        [JsonProperty]
        public float TalentMin { get; private set; }

        /// <summary>
        /// TalentMax
        /// </summary>
        [JsonProperty]
        public float TalentMax { get; private set; }

        /// <summary>
        /// RewardItemID
        /// </summary>
        [JsonProperty]
        public int RewardItemID { get; private set; }

        /// <summary>
        /// RewardAmount
        /// </summary>
        [JsonProperty]
        public int RewardAmount { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (ManorWorker exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class ManorWorkerConfig : Config<ManorWorker>
    {
    }

    /// <summary>
    /// export excel ManorWorker data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config ManorWorkerConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, ManorWorker> manorWorkerConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static ManorWorker propManorWorkerById(int nId)
        {
            ManorWorker data;
            if (!manorWorkerConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(ManorWorker).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}