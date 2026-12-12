using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class HomeSettlement
    {
        /// <summary>
        /// 原村庄等级
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// 语言表ID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// 原章节任务条件
        /// </summary>
        [JsonProperty]
        public int RequiredTaskID { get; private set; }

        /// <summary>
        /// 原关卡条件
        /// </summary>
        [JsonProperty]
        public int RequiredBossID { get; private set; }

        /// <summary>
        /// 升级货币
        /// </summary>
        [JsonProperty]
        public int CostItemID { get; private set; }

        /// <summary>
        /// 升级费用
        /// </summary>
        [JsonProperty]
        public int Cost { get; private set; }

        /// <summary>
        /// 原等级名称图片
        /// </summary>
        [JsonProperty]
        public string NamePath { get; private set; }

        /// <summary>
        /// 原等级背景
        /// </summary>
        [JsonProperty]
        public string RankPath { get; private set; }

        /// <summary>
        /// 原等级标识
        /// </summary>
        [JsonProperty]
        public string RankLevelPath { get; private set; }

        /// <summary>
        /// 原晋升预览图标
        /// </summary>
        [JsonProperty]
        public string Benefit1Path { get; private set; }

        /// <summary>
        /// 晋升预览语言ID
        /// </summary>
        [JsonProperty]
        public int Benefit1TextID { get; private set; }

        /// <summary>
        /// 原晋升预览图标
        /// </summary>
        [JsonProperty]
        public string Benefit2Path { get; private set; }

        /// <summary>
        /// 晋升预览语言ID
        /// </summary>
        [JsonProperty]
        public int Benefit2TextID { get; private set; }

        /// <summary>
        /// 原晋升预览图标
        /// </summary>
        [JsonProperty]
        public string Benefit3Path { get; private set; }

        /// <summary>
        /// 晋升预览语言ID
        /// </summary>
        [JsonProperty]
        public int Benefit3TextID { get; private set; }

        /// <summary>
        /// Original tbguildlevel deployed capacity at the actual current existing village level
        /// </summary>
        [JsonProperty]
        public int DeployHero { get; private set; }

        /// <summary>
        /// Original SceneName plus BattleName and completion suffix as one localized condition
        /// </summary>
        [JsonProperty]
        public int RequiredBossConditionTextID { get; private set; }

        /// <summary>
        /// Tax
        /// </summary>
        [JsonProperty]
        public int Tax { get; private set; }

        /// <summary>
        /// HeroInitLevel
        /// </summary>
        [JsonProperty]
        public int HeroInitLevel { get; private set; }

        /// <summary>
        /// HeroMaxLevel
        /// </summary>
        [JsonProperty]
        public int HeroMaxLevel { get; private set; }

        /// <summary>
        /// SupplyMax
        /// </summary>
        [JsonProperty]
        public int SupplyMax { get; private set; }

        /// <summary>
        /// AdventureTeamNum
        /// </summary>
        [JsonProperty]
        public int AdventureTeamNum { get; private set; }

        /// <summary>
        /// Goods
        /// </summary>
        [JsonProperty]
        public List<int> Goods { get; private set; }

        /// <summary>
        /// UnlockDescriptionTextIDs
        /// </summary>
        [JsonProperty]
        public List<int> UnlockDescriptionTextIDs { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (HomeSettlement exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class HomeSettlementConfig : Config<HomeSettlement>
    {
    }

    /// <summary>
    /// export excel HomeSettlement data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config HomeSettlementConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, HomeSettlement> homeSettlementConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static HomeSettlement propHomeSettlementById(int nId)
        {
            HomeSettlement data;
            if (!homeSettlementConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(HomeSettlement).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}