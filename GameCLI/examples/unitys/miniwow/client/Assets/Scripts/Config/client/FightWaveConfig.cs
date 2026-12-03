using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class FightWave
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// StageID
        /// </summary>
        [JsonProperty]
        public int StageID { get; private set; }

        /// <summary>
        /// Wave
        /// </summary>
        [JsonProperty]
        public int Wave { get; private set; }

        /// <summary>
        /// Monsters
        /// </summary>
        [JsonProperty]
        public List<int> Monsters { get; private set; }

        /// <summary>
        /// Health
        /// </summary>
        [JsonProperty]
        public List<int> Health { get; private set; }

        /// <summary>
        /// DamageDivisor
        /// </summary>
        [JsonProperty]
        public int DamageDivisor { get; private set; }

        /// <summary>
        /// MiddleMonsters
        /// </summary>
        [JsonProperty]
        public List<int> MiddleMonsters { get; private set; }

        /// <summary>
        /// LowerMonsters
        /// </summary>
        [JsonProperty]
        public List<int> LowerMonsters { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (FightWave exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class FightWaveConfig : Config<FightWave>
    {
    }

    /// <summary>
    /// export excel FightWave data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config FightWaveConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, FightWave> fightWaveConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static FightWave propFightWaveById(int nId)
        {
            FightWave data;
            if (!fightWaveConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(FightWave).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}