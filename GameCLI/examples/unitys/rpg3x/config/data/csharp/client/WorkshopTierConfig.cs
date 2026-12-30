using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class WorkshopTier
    {
        /// <summary>
        /// 工艺编号
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// 建筑编号
        /// </summary>
        [JsonProperty]
        public int FacilityId { get; private set; }

        /// <summary>
        /// 工艺等级
        /// </summary>
        [JsonProperty]
        public int Tier { get; private set; }

        /// <summary>
        /// 工艺名
        /// </summary>
        [JsonProperty]
        public string Title { get; private set; }

        /// <summary>
        /// 升级能力预览
        /// </summary>
        [JsonProperty]
        public string Benefit { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (WorkshopTier exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class WorkshopTierConfig : Config<WorkshopTier>
    {
    }

    /// <summary>
    /// export excel WorkshopTier data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config WorkshopTierConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, WorkshopTier> workshopTierConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static WorkshopTier propWorkshopTierById(int nId)
        {
            WorkshopTier data;
            if (!workshopTierConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(WorkshopTier).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}