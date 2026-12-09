using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class BattleEntry
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// AreaID
        /// </summary>
        [JsonProperty]
        public int AreaID { get; private set; }

        /// <summary>
        /// RequiredTaskID
        /// </summary>
        [JsonProperty]
        public int RequiredTaskID { get; private set; }

        /// <summary>
        /// TutorialTaskID
        /// </summary>
        [JsonProperty]
        public int TutorialTaskID { get; private set; }

        /// <summary>
        /// RecommendPower
        /// </summary>
        [JsonProperty]
        public int RecommendPower { get; private set; }

        /// <summary>
        /// TitleTextID
        /// </summary>
        [JsonProperty]
        public int TitleTextID { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// DescriptionTextID
        /// </summary>
        [JsonProperty]
        public int DescriptionTextID { get; private set; }

        /// <summary>
        /// AreaTitleTextID
        /// </summary>
        [JsonProperty]
        public int AreaTitleTextID { get; private set; }

        /// <summary>
        /// PreviewItemIDs
        /// </summary>
        [JsonProperty]
        public List<int> PreviewItemIDs { get; private set; }

        /// <summary>
        /// DescriptionSourceTextID
        /// </summary>
        [JsonProperty]
        public int DescriptionSourceTextID { get; private set; }

        /// <summary>
        /// MapResourceItemID
        /// </summary>
        [JsonProperty]
        public int MapResourceItemID { get; private set; }

        /// <summary>
        /// MapResourceLimit
        /// </summary>
        [JsonProperty]
        public int MapResourceLimit { get; private set; }

        /// <summary>
        /// PartyActionCharges
        /// </summary>
        [JsonProperty]
        public int PartyActionCharges { get; private set; }

        /// <summary>
        /// Original special item shown on this stage row
        /// </summary>
        [JsonProperty]
        public int DropTipItemID { get; private set; }

        /// <summary>
        /// Mode
        /// </summary>
        [JsonProperty]
        public int Mode { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (BattleEntry exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class BattleEntryConfig : Config<BattleEntry>
    {
    }

    /// <summary>
    /// export excel BattleEntry data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config BattleEntryConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, BattleEntry> battleEntryConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static BattleEntry propBattleEntryById(int nId)
        {
            BattleEntry data;
            if (!battleEntryConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(BattleEntry).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}