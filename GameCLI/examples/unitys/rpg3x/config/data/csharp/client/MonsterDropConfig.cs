using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class MonsterDropDrops
    {
        /// <summary>
        /// 独立掉落 {道具ID,数量,概率万分比}，逗号分隔
        /// </summary>
        [JsonProperty]
        public int ItemId { get; private set; }

        /// <summary>
        /// 独立掉落 {道具ID,数量,概率万分比}，逗号分隔
        /// </summary>
        [JsonProperty]
        public int Count { get; private set; }

        /// <summary>
        /// 独立掉落 {道具ID,数量,概率万分比}，逗号分隔
        /// </summary>
        [JsonProperty]
        public int Chance { get; private set; }
    }

    [System.Serializable]
    public class MonsterDrop
    {
        /// <summary>
        /// 掉落组ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// 金币
        /// </summary>
        [JsonProperty]
        public int Gold { get; private set; }

        /// <summary>
        /// 队伍总经验
        /// </summary>
        [JsonProperty]
        public int Experience { get; private set; }

        /// <summary>
        /// 装备池触发率（万分比）
        /// </summary>
        [JsonProperty]
        public int Chance { get; private set; }

        /// <summary>
        /// 每件满包折价金币
        /// </summary>
        [JsonProperty]
        public int OverflowGold { get; private set; }

        /// <summary>
        /// 装备主属性值
        /// </summary>
        [JsonProperty]
        public int Power { get; private set; }

        /// <summary>
        /// 装备池（等权抽一件）
        /// </summary>
        [JsonProperty]
        public List<int> Items { get; private set; }

        /// <summary>
        /// 独立掉落 {道具ID,数量,概率万分比}，逗号分隔
        /// </summary>
        [JsonProperty]
        public List<MonsterDropDrops> Drops { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (MonsterDrop exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class MonsterDropConfig : Config<MonsterDrop>
    {
    }

    /// <summary>
    /// export excel MonsterDrop data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config MonsterDropConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, MonsterDrop> monsterDropConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static MonsterDrop propMonsterDropById(int nId)
        {
            MonsterDrop data;
            if (!monsterDropConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(MonsterDrop).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}