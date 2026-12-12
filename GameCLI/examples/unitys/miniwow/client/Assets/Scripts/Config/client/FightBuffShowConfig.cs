using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FightBuffShow
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// NameTextID
        /// </summary>
        [JsonProperty]
        public int NameTextID { get; private set; }

        /// <summary>
        /// IconPath
        /// </summary>
        [JsonProperty]
        public string IconPath { get; private set; }

        /// <summary>
        /// Color
        /// </summary>
        [JsonProperty]
        public string Color { get; private set; }

        /// <summary>
        /// Size
        /// </summary>
        [JsonProperty]
        public int Size { get; private set; }

        /// <summary>
        /// ShowSort
        /// </summary>
        [JsonProperty]
        public int ShowSort { get; private set; }

        /// <summary>
        /// ShowStack
        /// </summary>
        [JsonProperty]
        public bool ShowStack { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FightBuffShow exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FightBuffShowConfig : Config<FightBuffShow>
    {
    }

    /// <summary>
    /// export excel FightBuffShow data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FightBuffShowConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FightBuffShow> fightBuffShowConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FightBuffShow propFightBuffShowById(int nId)
        {
            FightBuffShow data;
            if (!fightBuffShowConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FightBuffShow).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}