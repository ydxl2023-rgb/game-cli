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
        /// LG-CommonTextConfig-CommonText-101-Context-3-2-0
        /// 闪避
        /// </summary>
        public const int LGCommonTextContext320 = 1513952641;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-102-Context-4-2-0
        /// 格挡
        /// </summary>
        public const int LGCommonTextContext420 = 786444617;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-103-Context-5-2-0
        /// 未命中
        /// </summary>
        public const int LGCommonTextContext520 = 258711993;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1001-Context-6-2-0
        /// 最近登录
        /// </summary>
        public const int LGCommonTextContext620 = 530763846;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1002-Context-7-2-0
        /// 推荐服务器
        /// </summary>
        public const int LGCommonTextContext720 = 1541870028;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1003-Context-8-2-0
        /// {0}-{1}区
        /// </summary>
        public const int LGCommonTextContext820 = 690591166;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1004-Context-9-2-0
        /// {0}区 · 本地测试
        /// </summary>
        public const int LGCommonTextContext920 = 1855190616;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1005-Context-10-2-0
        /// 流畅
        /// </summary>
        public const int LGCommonTextContext1020 = 124732961;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1006-Context-11-2-0
        /// 火爆
        /// </summary>
        public const int LGCommonTextContext1120 = 920840077;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1007-Context-12-2-0
        /// 维护
        /// </summary>
        public const int LGCommonTextContext1220 = 767299213;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1008-Context-13-2-0
        /// 登录服务尚未接入，当前为界面演示
        /// </summary>
        public const int LGCommonTextContext1320 = 1773746913;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1009-Context-14-2-0
        /// 此功能尚未接入
        /// </summary>
        public const int LGCommonTextContext1420 = 1547107121;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010-Context-15-2-0
        /// 本地演示 · 未连接登录服务
        /// </summary>
        public const int LGCommonTextContext1520 = 1141802808;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1011-Context-16-2-0
        /// 公告服务尚未接入
        /// </summary>
        public const int LGCommonTextContext1620 = 1995673592;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1012-Context-17-2-0
        /// 正在进入主城…
        /// </summary>
        public const int LGCommonTextContext1720 = 1705444980;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1013-Context-18-2-0
        /// 主城加载失败，请重试
        /// </summary>
        public const int LGCommonTextContext1820 = 430109668;
        /// <summary>
        /// LG-LoginServerConfig-LoginServer-1-Name-3-2-0
        /// 1 区 · 本地演示
        /// </summary>
        public const int LGLoginServerName320 = 938504114;
        /// <summary>
        /// LG-LoginServerConfig-LoginServer-2-Name-4-2-0
        /// 2 区 · 本地演示
        /// </summary>
        public const int LGLoginServerName420 = 1960988468;
        /// <summary>
        /// LG-LoginServerConfig-LoginServer-3-Name-5-2-0
        /// 3 区 · 本地演示
        /// </summary>
        public const int LGLoginServerName520 = 413424266;
        /// <summary>
        /// LG-LoginServerConfig-LoginServer-4-Name-6-2-0
        /// 4 区 · 本地演示
        /// </summary>
        public const int LGLoginServerName620 = 884600384;
        /// <summary>
        /// LG-LoginServerConfig-LoginServer-5-Name-7-2-0
        /// 5 区 · 本地演示
        /// </summary>
        public const int LGLoginServerName720 = 1970947234;
        /// <summary>
        /// LG-LoginServerConfig-LoginServer-6-Name-8-2-0
        /// 6 区 · 本地演示
        /// </summary>
        public const int LGLoginServerName820 = 364070116;
        /// <summary>
        /// LG-LoginServerConfig-LoginServer-7-Name-9-2-0
        /// 7 区 · 本地演示
        /// </summary>
        public const int LGLoginServerName920 = 254596874;
        /// <summary>
        /// LG-LoginServerConfig-LoginServer-8-Name-10-2-0
        /// 8 区 · 本地演示
        /// </summary>
        public const int LGLoginServerName1020 = 1275509155;
        /// <summary>
        /// LG-LoginServerConfig-LoginServer-9-Name-11-2-0
        /// 9 区 · 本地演示
        /// </summary>
        public const int LGLoginServerName1120 = 634445395;
        /// <summary>
        /// LG-LoginServerConfig-LoginServer-10-Name-12-2-0
        /// 10 区 · 本地演示
        /// </summary>
        public const int LGLoginServerName1220 = 1213472910;
        /// <summary>
        /// LG-LoginServerConfig-LoginServer-11-Name-13-2-0
        /// 11 区 · 本地演示
        /// </summary>
        public const int LGLoginServerName1320 = 1396202942;
        /// <summary>
        /// LG-LoginServerConfig-LoginServer-12-Name-14-2-0
        /// 12 区 · 本地演示
        /// </summary>
        public const int LGLoginServerName1420 = 2090455522;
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