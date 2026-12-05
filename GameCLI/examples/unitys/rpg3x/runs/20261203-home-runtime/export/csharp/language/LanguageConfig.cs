using System;
using System.Collections.Generic;

namespace Config
{
    [System.Serializable]
    public class LanguageConfig : IConfigData
    {
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string name { get; set; }
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public Dictionary<int, string> data { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string GetName()
        {
            return name;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public object GetData()
        {
            return data;
        }
    }

    /// <summary>
    /// export excel Effect data
    /// </summary>
    public sealed partial class Excel
    {
        /// <summary>
        /// config data table
        /// </summary>
        public static readonly IReadOnlyDictionary<int, string> languageConfig;
        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static string propLanguageById(int nId)
        {
            if (!languageConfig.TryGetValue(nId, out var text))
            {
#if UNITY_EDITOR
			    UnityEngine.Debug.LogError(nId);
#endif
            }

            return text;
        }

        /// <summary>
        /// return excel config data
        /// </summary>
        /// <param name = "nId"></param>
        /// <returns></returns>
        public static string propLanguageById(int nId, params object[] args)
        {
            if (!languageConfig.TryGetValue(nId, out var text))
                throw new NullReferenceException($"Can't find language id {nId}");
            if (args == null || args.Length == 0)
                return text;
            return string.Format(text, args);
        }
    }
}