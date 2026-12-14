using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class BlacksmithRecipe
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// Level
        /// </summary>
        [JsonProperty]
        public int Level { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// Trade
        /// </summary>
        [JsonProperty]
        public int Trade { get; private set; }

        /// <summary>
        /// Price
        /// </summary>
        [JsonProperty]
        public int Price { get; private set; }

        /// <summary>
        /// IconPath
        /// </summary>
        [JsonProperty]
        public string IconPath { get; private set; }

        /// <summary>
        /// Slot
        /// </summary>
        [JsonProperty]
        public int Slot { get; private set; }

        /// <summary>
        /// Attack
        /// </summary>
        [JsonProperty]
        public int Attack { get; private set; }

        /// <summary>
        /// Health
        /// </summary>
        [JsonProperty]
        public int Health { get; private set; }

        /// <summary>
        /// Armor
        /// </summary>
        [JsonProperty]
        public int Armor { get; private set; }

        /// <summary>
        /// Quality
        /// </summary>
        [JsonProperty]
        public int Quality { get; private set; }

        /// <summary>
        /// Tier
        /// </summary>
        [JsonProperty]
        public int Tier { get; private set; }

        /// <summary>
        /// Stars
        /// </summary>
        [JsonProperty]
        public int Stars { get; private set; }

        /// <summary>
        /// QualityFramePath
        /// </summary>
        [JsonProperty]
        public string QualityFramePath { get; private set; }

        /// <summary>
        /// BuildingID
        /// </summary>
        [JsonProperty]
        public int BuildingID { get; private set; }

        /// <summary>
        /// PaperID
        /// </summary>
        [JsonProperty]
        public int PaperID { get; private set; }

        /// <summary>
        /// AuctionPrice
        /// </summary>
        [JsonProperty]
        public int AuctionPrice { get; private set; }

        /// <summary>
        /// InitLib
        /// </summary>
        [JsonProperty]
        public List<int> InitLib { get; private set; }

        /// <summary>
        /// UpgradeLevels
        /// </summary>
        [JsonProperty]
        public List<int> UpgradeLevels { get; private set; }

        /// <summary>
        /// UpgradeLib
        /// </summary>
        [JsonProperty]
        public List<int> UpgradeLib { get; private set; }

        /// <summary>
        /// ReturnItems
        /// </summary>
        [JsonProperty]
        public List<int> ReturnItems { get; private set; }

        /// <summary>
        /// ReturnAmounts
        /// </summary>
        [JsonProperty]
        public List<int> ReturnAmounts { get; private set; }

        /// <summary>
        /// PaperIconPath
        /// </summary>
        [JsonProperty]
        public string PaperIconPath { get; private set; }

        /// <summary>
        /// DescriptionTextID
        /// </summary>
        [JsonProperty]
        public int DescriptionTextID { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (BlacksmithRecipe exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class BlacksmithRecipeConfig : Config<BlacksmithRecipe>
    {
    }

    /// <summary>
    /// export excel BlacksmithRecipe data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config BlacksmithRecipeConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, BlacksmithRecipe> blacksmithRecipeConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static BlacksmithRecipe propBlacksmithRecipeById(int nId)
        {
            BlacksmithRecipe data;
            if (!blacksmithRecipeConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(BlacksmithRecipe).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}