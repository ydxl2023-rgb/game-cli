using System.Collections.Generic;
using Newtonsoft.Json;

namespace Config
{
    [System.Serializable]
    public class Scene
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonProperty]
        public int ID { get; private set; }

        /// <summary>
        /// NumID
        /// </summary>
        [JsonProperty]
        public int NumID { get; private set; }

        /// <summary>
        /// Name
        /// </summary>
        [JsonProperty]
        public string Name { get; private set; }

        /// <summary>
        /// Path
        /// </summary>
        [JsonProperty]
        public string Path { get; private set; }

        /// <summary>
        /// Version
        /// </summary>
        [JsonProperty]
        public string Version { get; private set; }

        /// <summary>
        /// MissingFields
        /// </summary>
        [JsonProperty]
        public string MissingFields { get; private set; }

        /// <summary>
        /// override bool operator
        /// </summary>
        public static implicit operator bool (Scene exists)
        {
            return exists != null;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    [System.Serializable]
    public class SceneConfig : Config<Scene>
    {
    }

    /// <summary>
    /// export excel Scene data
    /// </summary>
    public sealed partial class Excel
    {
        public const int SCENE_HOME = 1;
        public const int SCENE_APP = 10001;
        public const int SCENE_HOME_V0 = 10002;
        public const int SCENE_ENDLESS = 10003;
        public const int SCENE_CHALLENGE = 10004;
        public const int SCENE_GAMECOPY1 = 30001;
        /// <summary>
        /// config SceneConfig table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, Scene> sceneConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static Scene propSceneById(int nId)
        {
            Scene data;
            if (!sceneConfig.TryGetValue(nId, out data))
            {
#if UNITY_EDITOR
				var error = string.Format("Can't find config {0} id {1}", typeof(Scene).Name, nId);
				UnityEngine.Debug.LogError(error);
#endif
            }

            return data;
        }
    }
}