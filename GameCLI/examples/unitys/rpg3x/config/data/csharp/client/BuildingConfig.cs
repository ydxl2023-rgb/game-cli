using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class Building
    {
        /// <summary>
        /// 建筑编号
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// 编号
        /// </summary>
        [JsonProperty]
        public int NumID { get; private set; }

        /// <summary>
        /// 世界编号
        /// </summary>
        [JsonProperty]
        public int WorldId { get; private set; }

        /// <summary>
        /// 场景节点路径
        /// </summary>
        [JsonProperty]
        public string ScenePath { get; private set; }

        /// <summary>
        /// 最大生命
        /// </summary>
        [JsonProperty]
        public float MaxHp { get; private set; }

        /// <summary>
        /// 防御
        /// </summary>
        [JsonProperty]
        public float Defense { get; private set; }

        /// <summary>
        /// 阵营
        /// </summary>
        [JsonProperty]
        public int CampId { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (Building exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class BuildingConfig : Config<Building>
    {
    }

    /// <summary>
    /// export excel Building data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config BuildingConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Building> buildingConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static Building propBuildingById(int nId)
        {
            Building data;
            if (!buildingConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(Building).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}