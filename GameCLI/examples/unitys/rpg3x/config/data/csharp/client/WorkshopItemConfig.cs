using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class WorkshopItem
    {
        /// <summary>
        /// 商品编号
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// 建筑编号
        /// </summary>
        [JsonProperty]
        public int FacilityId { get; private set; }

        /// <summary>
        /// 道具编号
        /// </summary>
        [JsonProperty]
        public int ItemId { get; private set; }

        /// <summary>
        /// 展示名
        /// </summary>
        [JsonProperty]
        public string Title { get; private set; }

        /// <summary>
        /// 商品分类
        /// </summary>
        [JsonProperty]
        public string Category { get; private set; }

        /// <summary>
        /// 工艺等级
        /// </summary>
        [JsonProperty]
        public int Tier { get; private set; }

        /// <summary>
        /// 预览价（金币）
        /// </summary>
        [JsonProperty]
        public int Price { get; private set; }

        /// <summary>
        /// 主材用量
        /// </summary>
        [JsonProperty]
        public int Amount { get; private set; }

        /// <summary>
        /// 加工费（金币）
        /// </summary>
        [JsonProperty]
        public int Fee { get; private set; }

        /// <summary>
        /// 图标比例（%）
        /// </summary>
        [JsonProperty]
        public int IconScale { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (WorkshopItem exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class WorkshopItemConfig : Config<WorkshopItem>
    {
    }

    /// <summary>
    /// export excel WorkshopItem data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config WorkshopItemConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, WorkshopItem> workshopItemConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static WorkshopItem propWorkshopItemById(int nId)
        {
            WorkshopItem data;
            if (!workshopItemConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(WorkshopItem).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}