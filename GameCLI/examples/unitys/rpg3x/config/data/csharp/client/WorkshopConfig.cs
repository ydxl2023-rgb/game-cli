using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class Workshop
    {
        /// <summary>
        /// 建筑编号
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// 补货信任务
        /// </summary>
        [JsonProperty]
        public int RestockMail { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (Workshop exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class WorkshopConfig : Config<Workshop>
    {
    }

    /// <summary>
    /// export excel Workshop data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config WorkshopConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Workshop> workshopConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static Workshop propWorkshopById(int nId)
        {
            Workshop data;
            if (!workshopConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(Workshop).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}