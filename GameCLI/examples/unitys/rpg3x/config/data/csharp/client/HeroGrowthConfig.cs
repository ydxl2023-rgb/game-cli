using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class HeroGrowth
    {
        /// <summary>
        /// 成长编号
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// 角色配置编号
        /// </summary>
        [JsonProperty]
        public int HeroId { get; private set; }

        /// <summary>
        /// 英雄等级
        /// </summary>
        [JsonProperty]
        public int Level { get; private set; }

        /// <summary>
        /// 饱食上限（点）
        /// </summary>
        [JsonProperty]
        public int Capacity { get; private set; }

        /// <summary>
        /// 日薪（金币）
        /// </summary>
        [JsonProperty]
        public int Salary { get; private set; }

        /// <summary>
        /// 基础战力
        /// </summary>
        [JsonProperty]
        public int BasePower { get; private set; }

        /// <summary>
        /// 装备要求
        /// </summary>
        [JsonProperty]
        public int GearPower { get; private set; }

        /// <summary>
        /// 目标战力
        /// </summary>
        [JsonProperty]
        public int TargetPower { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (HeroGrowth exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class HeroGrowthConfig : Config<HeroGrowth>
    {
    }

    /// <summary>
    /// export excel HeroGrowth data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config HeroGrowthConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, HeroGrowth> heroGrowthConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static HeroGrowth propHeroGrowthById(int nId)
        {
            HeroGrowth data;
            if (!heroGrowthConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(HeroGrowth).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}