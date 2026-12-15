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
        /// LG-CommonTextConfig-CommonText-1014-Context-19-2-0
        /// 正在连接登录服务…
        /// </summary>
        public const int LGCommonTextContext1920 = 498653184;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1015-Context-20-2-0
        /// 正在登录…
        /// </summary>
        public const int LGCommonTextContext2020 = 1337529545;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1016-Context-21-2-0
        /// 登录失败，请重试
        /// </summary>
        public const int LGCommonTextContext2120 = 1324081981;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1017-Context-22-2-0
        /// 前往
        /// </summary>
        public const int LGCommonTextContext2220 = 1154527365;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1018-Context-23-2-0
        /// 领取
        /// </summary>
        public const int LGCommonTextContext2320 = 1789045257;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1020-Context-25-2-0
        /// 等级 {0}/{1}
        /// </summary>
        public const int LGCommonTextContext2520 = 1171824934;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1021-Context-26-2-0
        /// 已学习
        /// </summary>
        public const int LGCommonTextContext2620 = 2138461986;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1022-Context-27-2-0
        /// 学习成功
        /// </summary>
        public const int LGCommonTextContext2720 = 29264570;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1023-Context-28-2-0
        /// 学习失败，请重试
        /// </summary>
        public const int LGCommonTextContext2820 = 81485878;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1025-Context-30-2-0
        /// 此快捷键未配置技能
        /// </summary>
        public const int LGCommonTextContext3020 = 1324830641;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1026-Context-31-2-0
        /// {0}：已释放
        /// </summary>
        public const int LGCommonTextContext3120 = 59384397;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1027-Context-32-2-0
        /// {0}：尚未学习
        /// </summary>
        public const int LGCommonTextContext3220 = 1713730757;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1028-Context-33-2-0
        /// {0}：冷却中
        /// </summary>
        public const int LGCommonTextContext3320 = 395561793;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1029-Context-34-2-0
        /// {0}：没有范围内的敌方目标，无法释放
        /// </summary>
        public const int LGCommonTextContext3420 = 1653232057;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1030-Context-35-2-0
        /// {0}：当前无法释放
        /// </summary>
        public const int LGCommonTextContext3520 = 680120228;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1031-Context-36-2-0
        /// 第{0}年 {1}月{2}日 {3:00}:{4:00} · {5} · {6}
        /// </summary>
        public const int LGCommonTextContext3620 = 2064801996;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1032-Context-37-2-0
        /// 春季
        /// </summary>
        public const int LGCommonTextContext3720 = 1937029080;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1033-Context-38-2-0
        /// 夏季
        /// </summary>
        public const int LGCommonTextContext3820 = 374971672;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1034-Context-39-2-0
        /// 秋季
        /// </summary>
        public const int LGCommonTextContext3920 = 758632372;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1035-Context-40-2-0
        /// 冬季
        /// </summary>
        public const int LGCommonTextContext4020 = 1338727849;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1036-Context-41-2-0
        /// 白天
        /// </summary>
        public const int LGCommonTextContext4120 = 1894850517;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1037-Context-42-2-0
        /// 黄昏
        /// </summary>
        public const int LGCommonTextContext4220 = 2022958837;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1038-Context-43-2-0
        /// 夜晚
        /// </summary>
        public const int LGCommonTextContext4320 = 1193902361;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70101-Context-45-2-0
        /// 切换法杖
        /// </summary>
        public const int LGCommonTextContext4520 = 1593902544;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70102-Context-46-2-0
        /// 释放冰雨
        /// </summary>
        public const int LGCommonTextContext4620 = 1208748414;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70103-Context-47-2-0
        /// 切换法杖后释放冰雨灭火
        /// </summary>
        public const int LGCommonTextContext4720 = 1493271244;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70104-Context-48-2-0
        /// 该技能需要对应武器形态
        /// </summary>
        public const int LGCommonTextContext4820 = 622802470;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-77001-Context-49-2-0
        /// 宁神花
        /// </summary>
        public const int LGCommonTextContext4920 = 633873704;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-77101-Context-50-2-0
        /// 微效药剂
        /// </summary>
        public const int LGCommonTextContext5020 = 1412139987;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-77011-Context-51-2-0
        /// 美味小鱼
        /// </summary>
        public const int LGCommonTextContext5120 = 1587629366;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-77111-Context-52-2-0
        /// 炸鱼
        /// </summary>
        public const int LGCommonTextContext5220 = 1744141422;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78001-Context-53-2-0
        /// 剩余天赋点：{0}
        /// </summary>
        public const int LGCommonTextContext5320 = 2057644082;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78002-Context-54-2-0
        /// 该天赋暂未开放
        /// </summary>
        public const int LGCommonTextContext5420 = 1213219416;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78003-Context-55-2-0
        /// 该天赋已满级
        /// </summary>
        public const int LGCommonTextContext5520 = 506541330;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78004-Context-56-2-0
        /// 尚未满足解锁条件
        /// </summary>
        public const int LGCommonTextContext5620 = 1685683540;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78005-Context-57-2-0
        /// 天赋点不足
        /// </summary>
        public const int LGCommonTextContext5720 = 61616354;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78006-Context-58-2-0
        /// 操作未完成，请重新选择
        /// </summary>
        public const int LGCommonTextContext5820 = 758145680;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78007-Context-59-2-0
        /// 重置将返还 {0} 点天赋点
        /// </summary>
        public const int LGCommonTextContext5920 = 187537186;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78008-Context-60-2-0
        /// 确认重置
        /// </summary>
        public const int LGCommonTextContext6020 = 561666829;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78009-Context-61-2-0
        /// 暂不重置
        /// </summary>
        public const int LGCommonTextContext6120 = 1802898627;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78010-Context-62-2-0
        /// 尚未投入天赋点
        /// </summary>
        public const int LGCommonTextContext6220 = 926950328;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78011-Context-63-2-0
        /// 需投入 {0} 点天赋点
        /// </summary>
        public const int LGCommonTextContext6320 = 874126734;
        /// <summary>
        /// LG-FacilityConfig-Facility-1-Name-3-2-0
        /// 旅店
        /// </summary>
        public const int LGFacilityName320 = 1724559558;
        /// <summary>
        /// LG-FacilityConfig-Facility-1-NpcName-3-18-0
        /// 旅店老板
        /// </summary>
        public const int LGFacilityNpcName3180 = 1359526940;
        /// <summary>
        /// LG-FacilityConfig-Facility-2-Name-4-2-0
        /// 医院
        /// </summary>
        public const int LGFacilityName420 = 654068384;
        /// <summary>
        /// LG-FacilityConfig-Facility-2-NpcName-4-18-0
        /// 医师
        /// </summary>
        public const int LGFacilityNpcName4180 = 1241014612;
        /// <summary>
        /// LG-FacilityConfig-Facility-3-Name-5-2-0
        /// 商店
        /// </summary>
        public const int LGFacilityName520 = 661069910;
        /// <summary>
        /// LG-FacilityConfig-Facility-3-NpcName-5-18-0
        /// 商人
        /// </summary>
        public const int LGFacilityNpcName5180 = 1290994052;
        /// <summary>
        /// LG-FacilityConfig-Facility-4-Name-6-2-0
        /// 狮鹫
        /// </summary>
        public const int LGFacilityName620 = 1819547636;
        /// <summary>
        /// LG-FacilityConfig-Facility-4-NpcName-6-18-0
        /// 驯兽师
        /// </summary>
        public const int LGFacilityNpcName6180 = 4111028;
        /// <summary>
        /// LG-FacilityConfig-Facility-5-Name-7-2-0
        /// 铁匠铺
        /// </summary>
        public const int LGFacilityName720 = 689765238;
        /// <summary>
        /// LG-FacilityConfig-Facility-5-NpcName-7-18-0
        /// 铁匠
        /// </summary>
        public const int LGFacilityNpcName7180 = 1758967996;
        /// <summary>
        /// LG-FacilityConfig-Facility-6-Name-8-2-0
        /// 水井
        /// </summary>
        public const int LGFacilityName820 = 540929920;
        /// <summary>
        /// LG-FacilityConfig-Facility-6-NpcName-8-18-0
        /// 村民
        /// </summary>
        public const int LGFacilityNpcName8180 = 674190676;
        /// <summary>
        /// LG-FacilityConfig-Facility-7-Name-9-2-0
        /// 珠宝店
        /// </summary>
        public const int LGFacilityName920 = 1386468582;
        /// <summary>
        /// LG-FacilityConfig-Facility-7-NpcName-9-18-0
        /// 珠宝商
        /// </summary>
        public const int LGFacilityNpcName9180 = 1230798420;
        /// <summary>
        /// LG-FacilityConfig-Facility-8-Name-10-2-0
        /// 裁缝店
        /// </summary>
        public const int LGFacilityName1020 = 396921695;
        /// <summary>
        /// LG-FacilityConfig-Facility-8-NpcName-10-18-0
        /// 裁缝
        /// </summary>
        public const int LGFacilityNpcName10180 = 24161391;
        /// <summary>
        /// LG-FacilityConfig-Facility-9-Name-11-2-0
        /// 金矿
        /// </summary>
        public const int LGFacilityName1120 = 1473336159;
        /// <summary>
        /// LG-FacilityConfig-Facility-9-NpcName-11-18-0
        /// 矿工
        /// </summary>
        public const int LGFacilityNpcName11180 = 1523496425;
        /// <summary>
        /// LG-FacilityConfig-Facility-10-Name-12-2-0
        /// 墓地
        /// </summary>
        public const int LGFacilityName1220 = 1589968562;
        /// <summary>
        /// LG-FacilityConfig-Facility-10-NpcName-12-18-0
        /// 灵魂医者
        /// </summary>
        public const int LGFacilityNpcName12180 = 689411426;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10000-CN-3-3-0
        /// 你的游戏版本有更新, 更新包大小为 %s/MB 当前处于 %s, 点击确定进行更新
        /// </summary>
        public const int LGLegacyLanguageCN330 = 402625647;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10000-CNTC-3-5-0
        /// 你的遊戲版本有更新, 更新包大小為 %s/MB 當前處於 %s, 點擊確定進行更新
        /// </summary>
        public const int LGLegacyLanguageCNTC350 = 1707179056;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10001-CN-4-3-0
        /// 正在下载
        /// </summary>
        public const int LGLegacyLanguageCN430 = 1889626055;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10001-CNTC-4-5-0
        /// 正在下載
        /// </summary>
        public const int LGLegacyLanguageCNTC450 = 846593368;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10002-CN-5-3-0
        /// 正在解压
        /// </summary>
        public const int LGLegacyLanguageCN530 = 828370223;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10002-CNTC-5-5-0
        /// 正在解壓
        /// </summary>
        public const int LGLegacyLanguageCNTC550 = 558313360;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10003-CN-6-3-0
        /// 你必须重新输入用户名
        /// </summary>
        public const int LGLegacyLanguageCN630 = 1517412271;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10003-CNTC-6-5-0
        /// 你必須重新輸入用戶名
        /// </summary>
        public const int LGLegacyLanguageCNTC650 = 328048536;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10004-CN-7-3-0
        /// 密码错误
        /// </summary>
        public const int LGLegacyLanguageCN730 = 260712383;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10004-CNTC-7-5-0
        /// 密碼錯誤
        /// </summary>
        public const int LGLegacyLanguageCNTC750 = 2033490064;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10005-CN-8-3-0
        /// 连接服务器失败
        /// </summary>
        public const int LGLegacyLanguageCN830 = 1563592343;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10005-CNTC-8-5-0
        /// 連接伺服器失敗
        /// </summary>
        public const int LGLegacyLanguageCNTC850 = 1145501320;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10006-CN-9-3-0
        /// 敬请期待
        /// </summary>
        public const int LGLegacyLanguageCN930 = 1593797551;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10006-CNTC-9-5-0
        /// 敬請期待
        /// </summary>
        public const int LGLegacyLanguageCNTC950 = 1734079712;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10007-CN-10-3-0
        /// 网络连接已断开
        /// </summary>
        public const int LGLegacyLanguageCN1030 = 2072991644;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10007-CNTC-10-5-0
        /// 網路連接已斷開
        /// </summary>
        public const int LGLegacyLanguageCNTC1050 = 1300287277;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10008-CN-11-3-0
        /// 版本
        /// </summary>
        public const int LGLegacyLanguageCN1130 = 570209042;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10009-CN-12-3-0
        /// 登录
        /// </summary>
        public const int LGLegacyLanguageCN1230 = 2138132440;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10009-CNTC-12-5-0
        /// 登錄
        /// </summary>
        public const int LGLegacyLanguageCNTC1250 = 465375573;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10010-CN-13-3-0
        /// 装备
        /// </summary>
        public const int LGLegacyLanguageCN1330 = 1643335417;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10010-CNTC-13-5-0
        /// 裝備
        /// </summary>
        public const int LGLegacyLanguageCNTC1350 = 272416536;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10011-CN-14-3-0
        /// 更换
        /// </summary>
        public const int LGLegacyLanguageCN1430 = 1643633347;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10011-CNTC-14-5-0
        /// 更換
        /// </summary>
        public const int LGLegacyLanguageCNTC1450 = 1947516158;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10012-CN-15-3-0
        /// 使用
        /// </summary>
        public const int LGLegacyLanguageCN1530 = 626804357;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10013-CN-16-3-0
        /// 重连
        /// </summary>
        public const int LGLegacyLanguageCN1630 = 220388155;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10014-CN-17-3-0
        /// 退出将损失关卡奖励，确定要退出吗
        /// </summary>
        public const int LGLegacyLanguageCN1730 = 57908473;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10015-CN-18-3-0
        /// 暂停
        /// </summary>
        public const int LGLegacyLanguageCN1830 = 843064547;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10016-CN-19-3-0
        /// 确定
        /// </summary>
        public const int LGLegacyLanguageCN1930 = 2067292605;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10017-CN-20-3-0
        /// 取消
        /// </summary>
        public const int LGLegacyLanguageCN2030 = 296019950;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10018-CN-21-3-0
        /// 已存在
        /// </summary>
        public const int LGLegacyLanguageCN2130 = 282704420;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10020-CN-23-3-0
        /// 第%d关
        /// </summary>
        public const int LGLegacyLanguageCN2330 = 5635261;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10021-CN-24-3-0
        /// 暴击 %d
        /// </summary>
        public const int LGLegacyLanguageCN2430 = 1361871327;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10022-CN-25-3-0
        /// 致命一击 %d
        /// </summary>
        public const int LGLegacyLanguageCN2530 = 706938885;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10027-CN-30-3-0
        /// 警告
        /// </summary>
        public const int LGLegacyLanguageCN3030 = 564742048;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10028-CN-31-3-0
        /// 有更高级的宝箱未打开,确定要放弃高级保险吗
        /// </summary>
        public const int LGLegacyLanguageCN3130 = 65056242;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10029-CN-32-3-0
        /// 错误
        /// </summary>
        public const int LGLegacyLanguageCN3230 = 1359644948;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10030-EN-33-2-0
        /// 丢失配置
        /// </summary>
        public const int LGLegacyLanguageEN3320 = 1081407820;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10031-CN-34-3-0
        /// 等级 %s
        /// </summary>
        public const int LGLegacyLanguageCN3430 = 530344263;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10033-EN-36-2-0
        /// 背包已满
        /// </summary>
        public const int LGLegacyLanguageEN3620 = 1588673422;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10035-EN-38-2-0
        /// <color =  # FF0000 >职业不符</color>
        /// </summary>
        public const int LGLegacyLanguageEN3820 = 133274366;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10038-EN-41-2-0
        /// <color =  # FF00CA >物品评分:%d</color>
        /// </summary>
        public const int LGLegacyLanguageEN4120 = 2069318793;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10039-EN-42-2-0
        /// 广告还未准备好
        /// </summary>
        public const int LGLegacyLanguageEN4220 = 1600260355;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10040-EN-43-2-0
        /// 免费刷新次数： %d/%d
        /// </summary>
        public const int LGLegacyLanguageEN4320 = 1538178668;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10041-EN-44-2-0
        /// 立即退出
        /// </summary>
        public const int LGLegacyLanguageEN4420 = 1489288926;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-10042-EN-45-2-0
        /// 挑战完成,%d秒后将自动退出副本
        /// </summary>
        public const int LGLegacyLanguageEN4520 = 1404626580;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20000-EN-46-2-0
        /// 普通的腰带
        /// </summary>
        public const int LGLegacyLanguageEN4620 = 602996702;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20001-EN-47-2-0
        /// 精致腰带
        /// </summary>
        public const int LGLegacyLanguageEN4720 = 787304454;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20002-EN-48-2-0
        /// 雕纹护腰
        /// </summary>
        public const int LGLegacyLanguageEN4820 = 879507558;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20003-EN-49-2-0
        /// 破旧的皮甲
        /// </summary>
        public const int LGLegacyLanguageEN4920 = 2098318126;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20004-EN-50-2-0
        /// 渔网皮甲
        /// </summary>
        public const int LGLegacyLanguageEN5020 = 37580757;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20005-EN-51-2-0
        /// 熊皮甲
        /// </summary>
        public const int LGLegacyLanguageEN5120 = 788211185;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20006-EN-52-2-0
        /// 白熊皮甲
        /// </summary>
        public const int LGLegacyLanguageEN5220 = 484305301;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20007-EN-53-2-0
        /// 小牛皮胸甲
        /// </summary>
        public const int LGLegacyLanguageEN5320 = 719963985;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20008-EN-54-2-0
        /// 破旧的胸甲
        /// </summary>
        public const int LGLegacyLanguageEN5420 = 1477143013;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20009-EN-55-2-0
        /// 满是补丁的传世品
        /// </summary>
        public const int LGLegacyLanguageEN5520 = 1019416921;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20010-EN-56-2-0
        /// 小头饰
        /// </summary>
        public const int LGLegacyLanguageEN5620 = 2146212070;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20011-EN-57-2-0
        /// 英雄之冠
        /// </summary>
        public const int LGLegacyLanguageEN5720 = 552931202;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20012-EN-58-2-0
        /// 传奇王冠
        /// </summary>
        public const int LGLegacyLanguageEN5820 = 839899266;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20013-EN-59-2-0
        /// 传说中的王冠
        /// </summary>
        public const int LGLegacyLanguageEN5920 = 792390710;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20014-EN-60-2-0
        /// 普通易容皮
        /// </summary>
        public const int LGLegacyLanguageEN6020 = 166256615;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20015-EN-61-2-0
        /// 高级易容
        /// </summary>
        public const int LGLegacyLanguageEN6120 = 444851779;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20016-EN-62-2-0
        /// 高级的面霜
        /// </summary>
        public const int LGLegacyLanguageEN6220 = 836864043;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20017-EN-63-2-0
        /// 精致妆容
        /// </summary>
        public const int LGLegacyLanguageEN6320 = 159964863;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20018-EN-64-2-0
        /// 皮手套
        /// </summary>
        public const int LGLegacyLanguageEN6420 = 1873570743;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20019-EN-65-2-0
        /// 虎皮手套
        /// </summary>
        public const int LGLegacyLanguageEN6520 = 1715900123;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20020-EN-66-2-0
        /// 猪皮手套
        /// </summary>
        public const int LGLegacyLanguageEN6620 = 362169358;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20021-EN-67-2-0
        /// 牛皮手套
        /// </summary>
        public const int LGLegacyLanguageEN6720 = 2012625578;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20022-EN-68-2-0
        /// 熊皮手套
        /// </summary>
        public const int LGLegacyLanguageEN6820 = 1001075942;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20023-EN-69-2-0
        /// 羊皮手套
        /// </summary>
        public const int LGLegacyLanguageEN6920 = 55187394;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20024-EN-70-2-0
        /// 乱糟糟的发型
        /// </summary>
        public const int LGLegacyLanguageEN7020 = 966146069;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20025-EN-71-2-0
        /// 托尼老师的作品
        /// </summary>
        public const int LGLegacyLanguageEN7120 = 1336374733;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20026-EN-72-2-0
        /// 飘逸之青年
        /// </summary>
        public const int LGLegacyLanguageEN7220 = 48049093;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20027-EN-73-2-0
        /// 凉袍
        /// </summary>
        public const int LGLegacyLanguageEN7320 = 1636165189;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20028-EN-74-2-0
        /// 英气逼人
        /// </summary>
        public const int LGLegacyLanguageEN7420 = 229504933;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20067-EN-113-2-0
        /// 铁剑
        /// </summary>
        public const int LGLegacyLanguageEN11320 = 994911622;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20068-EN-114-2-0
        /// 精致铁剑
        /// </summary>
        public const int LGLegacyLanguageEN11420 = 484397384;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20069-EN-115-2-0
        /// 千锤百炼的铁剑
        /// </summary>
        public const int LGLegacyLanguageEN11520 = 990749254;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20070-EN-116-2-0
        /// 锋利的顿刀
        /// </summary>
        public const int LGLegacyLanguageEN11620 = 1865467917;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20075-EN-121-2-0
        /// 传送权杖
        /// </summary>
        public const int LGLegacyLanguageEN12120 = 1072926342;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-20076-EN-122-2-0
        /// 保护权杖
        /// </summary>
        public const int LGLegacyLanguageEN12220 = 2019576900;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30000-EN-123-2-0
        /// 盾牌专精
        /// </summary>
        public const int LGLegacyLanguageEN12320 = 1058865933;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30001-EN-124-2-0
        /// 预知
        /// </summary>
        public const int LGLegacyLanguageEN12420 = 1096644201;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30002-EN-125-2-0
        /// 强化体格
        /// </summary>
        public const int LGLegacyLanguageEN12520 = 1644575325;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30003-EN-126-2-0
        /// 嘲讽
        /// </summary>
        public const int LGLegacyLanguageEN12620 = 838934017;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30004-EN-127-2-0
        /// 坚韧
        /// </summary>
        public const int LGLegacyLanguageEN12720 = 1995184077;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30005-EN-128-2-0
        /// 愤怒
        /// </summary>
        public const int LGLegacyLanguageEN12820 = 432333041;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30006-EN-129-2-0
        /// 重伤
        /// </summary>
        public const int LGLegacyLanguageEN12920 = 1425549869;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30007-EN-130-2-0
        /// 迅捷
        /// </summary>
        public const int LGLegacyLanguageEN13020 = 1656191830;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30008-EN-131-2-0
        /// 潜能
        /// </summary>
        public const int LGLegacyLanguageEN13120 = 180489030;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30009-EN-132-2-0
        /// 怒吼
        /// </summary>
        public const int LGLegacyLanguageEN13220 = 769232094;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30010-EN-133-2-0
        /// 武器专精
        /// </summary>
        public const int LGLegacyLanguageEN13320 = 22540827;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30011-EN-134-2-0
        /// 破甲
        /// </summary>
        public const int LGLegacyLanguageEN13420 = 1074394635;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30012-EN-135-2-0
        /// 盾牌之墙
        /// </summary>
        public const int LGLegacyLanguageEN13520 = 1715148019;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30013-EN-136-2-0
        /// 嗜血
        /// </summary>
        public const int LGLegacyLanguageEN13620 = 1120050667;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30014-EN-137-2-0
        /// 盾牌反击
        /// </summary>
        public const int LGLegacyLanguageEN13720 = 608978491;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30015-EN-138-2-0
        /// 复仇
        /// </summary>
        public const int LGLegacyLanguageEN13820 = 80782891;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-30016-EN-139-2-0
        /// 死地而生
        /// </summary>
        public const int LGLegacyLanguageEN13920 = 78336291;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40000-EN-140-2-0
        /// 普通攻击
        /// </summary>
        public const int LGLegacyLanguageEN14020 = 35537221;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40000-CN-140-3-0
        /// 英勇攻击
        /// </summary>
        public const int LGLegacyLanguageCN14030 = 1858568384;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40001-EN-141-2-0
        /// 横扫
        /// </summary>
        public const int LGLegacyLanguageEN14120 = 294118087;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40002-EN-142-2-0
        /// 刺杀术
        /// </summary>
        public const int LGLegacyLanguageEN14220 = 176580589;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40003-EN-143-2-0
        /// 割喉
        /// </summary>
        public const int LGLegacyLanguageEN14320 = 590717731;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40004-EN-144-2-0
        /// 斩杀
        /// </summary>
        public const int LGLegacyLanguageEN14420 = 1707246229;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40005-EN-145-2-0
        /// 轻盈
        /// </summary>
        public const int LGLegacyLanguageEN14520 = 569834519;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40005-CN-145-3-0
        /// 轻盈一击
        /// </summary>
        public const int LGLegacyLanguageCN14530 = 206000090;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40006-EN-146-2-0
        /// 反击
        /// </summary>
        public const int LGLegacyLanguageEN14620 = 1356664205;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40007-EN-147-2-0
        /// 冲锋
        /// </summary>
        public const int LGLegacyLanguageEN14720 = 1992374683;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40008-EN-148-2-0
        /// 强力的攻击，使近战攻击所造成的伤害提高2点
        /// </summary>
        public const int LGLegacyLanguageEN14820 = 1445177301;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40009-EN-149-2-0
        /// 强力的攻击，使近战攻击所造成的伤害提高4点
        /// </summary>
        public const int LGLegacyLanguageEN14920 = 1085508119;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40010-EN-150-2-0
        /// 强力的攻击，使近战攻击所造成的伤害提高6点
        /// </summary>
        public const int LGLegacyLanguageEN15020 = 268727895;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40011-EN-151-2-0
        /// 强力的攻击，使近战攻击所造成的伤害提高8点
        /// </summary>
        public const int LGLegacyLanguageEN15120 = 103513825;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40012-EN-152-2-0
        /// 强力的攻击，使近战攻击所造成的伤害提高10点
        /// </summary>
        public const int LGLegacyLanguageEN15220 = 1058836503;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40013-EN-153-2-0
        /// 射击
        /// </summary>
        public const int LGLegacyLanguageEN15320 = 119906013;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40014-EN-154-2-0
        /// 瞄准射击
        /// </summary>
        public const int LGLegacyLanguageEN15420 = 650778335;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40015-EN-155-2-0
        /// 一箭穿心
        /// </summary>
        public const int LGLegacyLanguageEN15520 = 1169303521;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40016-EN-156-2-0
        /// 箭雨
        /// </summary>
        public const int LGLegacyLanguageEN15620 = 1377230863;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40016-CN-156-3-0
        /// 凝神射击
        /// </summary>
        public const int LGLegacyLanguageCN15630 = 161499926;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40017-EN-157-2-0
        /// 飞箭术
        /// </summary>
        public const int LGLegacyLanguageEN15720 = 1112553749;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40017-CN-157-3-0
        /// 乱箭飞舞
        /// </summary>
        public const int LGLegacyLanguageCN15730 = 2069271636;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40018-EN-158-2-0
        /// 乱砍
        /// </summary>
        public const int LGLegacyLanguageEN15820 = 280240695;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40019-EN-159-2-0
        /// 双剑刺杀
        /// </summary>
        public const int LGLegacyLanguageEN15920 = 1301972929;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40020-EN-160-2-0
        /// 狂风斩
        /// </summary>
        public const int LGLegacyLanguageEN16020 = 719749293;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40021-EN-161-2-0
        /// 绞喉
        /// </summary>
        public const int LGLegacyLanguageEN16120 = 1106613463;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40022-EN-162-2-0
        /// 怒斩
        /// </summary>
        public const int LGLegacyLanguageEN16220 = 1355666485;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40023-EN-163-2-0
        /// 猛击
        /// </summary>
        public const int LGLegacyLanguageEN16320 = 1897658755;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40024-EN-164-2-0
        /// 谋杀
        /// </summary>
        public const int LGLegacyLanguageEN16420 = 240110637;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40025-EN-165-2-0
        /// 火球术
        /// </summary>
        public const int LGLegacyLanguageEN16520 = 978583319;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40026-EN-166-2-0
        /// 电击术
        /// </summary>
        public const int LGLegacyLanguageEN16620 = 1314621541;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40027-EN-167-2-0
        /// 冰霜风暴
        /// </summary>
        public const int LGLegacyLanguageEN16720 = 1055636139;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40028-EN-168-2-0
        /// 瞬移术
        /// </summary>
        public const int LGLegacyLanguageEN16820 = 150275165;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40029-EN-169-2-0
        /// 雷电术
        /// </summary>
        public const int LGLegacyLanguageEN16920 = 2057843671;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40030-EN-170-2-0
        /// 火雨
        /// </summary>
        public const int LGLegacyLanguageEN17020 = 126381315;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40031-EN-171-2-0
        /// 毒球术
        /// </summary>
        public const int LGLegacyLanguageEN17120 = 603499477;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40032-EN-172-2-0
        /// 治疗术
        /// </summary>
        public const int LGLegacyLanguageEN17220 = 1736178531;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-40033-EN-173-2-0
        /// 生命输送
        /// </summary>
        public const int LGLegacyLanguageEN17320 = 1885489121;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50000-EN-175-2-0
        /// 力量
        /// </summary>
        public const int LGLegacyLanguageEN17520 = 864403140;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50001-EN-176-2-0
        /// 敏捷
        /// </summary>
        public const int LGLegacyLanguageEN17620 = 1375920208;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50002-EN-177-2-0
        /// 智力
        /// </summary>
        public const int LGLegacyLanguageEN17720 = 915522916;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50003-EN-178-2-0
        /// 耐力
        /// </summary>
        public const int LGLegacyLanguageEN17820 = 1382553160;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50004-EN-179-2-0
        /// 精神
        /// </summary>
        public const int LGLegacyLanguageEN17920 = 960904084;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50005-EN-180-2-0
        /// 命中
        /// </summary>
        public const int LGLegacyLanguageEN18020 = 1857152773;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50008-EN-183-2-0
        /// 圣光伤害
        /// </summary>
        public const int LGLegacyLanguageEN18320 = 678741041;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50009-EN-184-2-0
        /// 火焰伤害
        /// </summary>
        public const int LGLegacyLanguageEN18420 = 1646095709;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50010-EN-185-2-0
        /// 冰霜伤害
        /// </summary>
        public const int LGLegacyLanguageEN18520 = 1307105220;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50011-EN-186-2-0
        /// 黑暗伤害
        /// </summary>
        public const int LGLegacyLanguageEN18620 = 96535656;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50012-EN-187-2-0
        /// 暴击
        /// </summary>
        public const int LGLegacyLanguageEN18720 = 1291847612;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50013-EN-188-2-0
        /// 致命一击
        /// </summary>
        public const int LGLegacyLanguageEN18820 = 2109698088;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50014-EN-189-2-0
        /// 物品等级:%d
        /// </summary>
        public const int LGLegacyLanguageEN18920 = 1474758588;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50015-EN-190-2-0
        /// 职业:%s
        /// </summary>
        public const int LGLegacyLanguageEN19020 = 280732651;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50017-EN-192-2-0
        /// 部位:%s
        /// </summary>
        public const int LGLegacyLanguageEN19220 = 63488859;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50022-EN-197-2-0
        /// 关闭
        /// </summary>
        public const int LGLegacyLanguageEN19720 = 706721428;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50023-EN-198-2-0
        /// 打开背包
        /// </summary>
        public const int LGLegacyLanguageEN19820 = 294227736;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50024-EN-199-2-0
        /// 免费
        /// </summary>
        public const int LGLegacyLanguageEN19920 = 1785846436;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50025-EN-200-2-0
        /// 白色插槽
        /// </summary>
        public const int LGLegacyLanguageEN20020 = 2140617054;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50026-EN-201-2-0
        /// 绿色插槽
        /// </summary>
        public const int LGLegacyLanguageEN20120 = 702286590;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50027-EN-202-2-0
        /// 蓝色插槽
        /// </summary>
        public const int LGLegacyLanguageEN20220 = 1657599510;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50028-EN-203-2-0
        /// 紫色插槽
        /// </summary>
        public const int LGLegacyLanguageEN20320 = 339570502;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50029-EN-204-2-0
        /// 橙色插槽
        /// </summary>
        public const int LGLegacyLanguageEN20420 = 1646343398;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50030-EN-205-2-0
        /// 红色插槽
        /// </summary>
        public const int LGLegacyLanguageEN20520 = 776098223;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50031-EN-206-2-0
        /// 多彩插槽
        /// </summary>
        public const int LGLegacyLanguageEN20620 = 982556375;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50032-EN-207-2-0
        /// %d级
        /// </summary>
        public const int LGLegacyLanguageEN20720 = 1250432823;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50033-EN-208-2-0
        /// %d伤害
        /// </summary>
        public const int LGLegacyLanguageEN20820 = 761869271;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-50034-EN-209-2-0
        /// %d护甲
        /// </summary>
        public const int LGLegacyLanguageEN20920 = 278654375;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60000-EN-210-2-0
        /// 金币
        /// </summary>
        public const int LGLegacyLanguageEN21020 = 2104579515;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60001-EN-211-2-0
        /// 晶石
        /// </summary>
        public const int LGLegacyLanguageEN21120 = 802186549;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60002-EN-212-2-0
        /// 钻石
        /// </summary>
        public const int LGLegacyLanguageEN21220 = 778077279;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60003-EN-213-2-0
        /// 腰带
        /// </summary>
        public const int LGLegacyLanguageEN21320 = 339564557;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60004-EN-214-2-0
        /// 胸甲
        /// </summary>
        public const int LGLegacyLanguageEN21420 = 140709163;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60005-EN-215-2-0
        /// 头饰
        /// </summary>
        public const int LGLegacyLanguageEN21520 = 1550569789;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60006-EN-216-2-0
        /// 面具
        /// </summary>
        public const int LGLegacyLanguageEN21620 = 774062023;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60007-EN-217-2-0
        /// 手套
        /// </summary>
        public const int LGLegacyLanguageEN21720 = 1211220709;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60008-EN-218-2-0
        /// 发型
        /// </summary>
        public const int LGLegacyLanguageEN21820 = 1741912603;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60009-EN-219-2-0
        /// 刘海
        /// </summary>
        public const int LGLegacyLanguageEN21920 = 194608421;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60010-EN-220-2-0
        /// 帽子
        /// </summary>
        public const int LGLegacyLanguageEN22020 = 1445622403;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60011-EN-221-2-0
        /// 头盔
        /// </summary>
        public const int LGLegacyLanguageEN22120 = 183717285;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60012-EN-222-2-0
        /// 鞋子
        /// </summary>
        public const int LGLegacyLanguageEN22220 = 943670287;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60013-EN-223-2-0
        /// 肩甲
        /// </summary>
        public const int LGLegacyLanguageEN22320 = 1857717573;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60014-EN-224-2-0
        /// 主手
        /// </summary>
        public const int LGLegacyLanguageEN22420 = 1458328435;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60014-CN-224-3-0
        /// 武器
        /// </summary>
        public const int LGLegacyLanguageCN22430 = 1786240630;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60015-EN-225-2-0
        /// 副手
        /// </summary>
        public const int LGLegacyLanguageEN22520 = 40726189;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60016-EN-226-2-0
        /// 戒指
        /// </summary>
        public const int LGLegacyLanguageEN22620 = 77418295;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60017-EN-227-2-0
        /// 饰品
        /// </summary>
        public const int LGLegacyLanguageEN22720 = 1813418109;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60018-CN-228-3-0
        /// 战士
        /// </summary>
        public const int LGLegacyLanguageCN22830 = 310852710;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60019-CN-229-3-0
        /// 猎人
        /// </summary>
        public const int LGLegacyLanguageCN22930 = 1815855976;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60020-CN-230-3-0
        /// 盗贼
        /// </summary>
        public const int LGLegacyLanguageCN23030 = 475540546;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60021-CN-231-3-0
        /// 法师
        /// </summary>
        public const int LGLegacyLanguageCN23130 = 1319824780;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60022-CN-232-3-0
        /// 牧师
        /// </summary>
        public const int LGLegacyLanguageCN23230 = 353866358;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60023-EN-233-2-0
        /// 精英关卡
        /// </summary>
        public const int LGLegacyLanguageEN23320 = 409192185;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60024-EN-234-2-0
        /// 英雄考验
        /// </summary>
        public const int LGLegacyLanguageEN23420 = 132086823;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60025-EN-235-2-0
        /// 群体治疗卷轴
        /// </summary>
        public const int LGLegacyLanguageEN23520 = 1216545225;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60026-EN-236-2-0
        /// 群体魔法卷轴
        /// </summary>
        public const int LGLegacyLanguageEN23620 = 2145987515;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60027-EN-237-2-0
        /// 群体防御卷轴
        /// </summary>
        public const int LGLegacyLanguageEN23720 = 1682077657;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60028-EN-238-2-0
        /// 加速卷轴
        /// </summary>
        public const int LGLegacyLanguageEN23820 = 584551567;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60029-EN-239-2-0
        /// 吼叫卷轴
        /// </summary>
        public const int LGLegacyLanguageEN23920 = 866997705;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60030-EN-240-2-0
        /// 嘲讽卷轴
        /// </summary>
        public const int LGLegacyLanguageEN24020 = 1372768103;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60031-EN-241-2-0
        /// 沉默卷轴
        /// </summary>
        public const int LGLegacyLanguageEN24120 = 1290857249;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60032-EN-242-2-0
        /// 生命恢复卷轴
        /// </summary>
        public const int LGLegacyLanguageEN24220 = 1864427715;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60033-EN-243-2-0
        /// 魔法恢复卷轴
        /// </summary>
        public const int LGLegacyLanguageEN24320 = 1511029889;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60034-EN-244-2-0
        /// 金色护盾
        /// </summary>
        public const int LGLegacyLanguageEN24420 = 73476431;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-60035-EN-245-2-0
        /// 小傀儡卷轴
        /// </summary>
        public const int LGLegacyLanguageEN24520 = 421618017;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-70000-EN-246-2-0
        /// <color =  # 0 0 FF00 >装备:%s</color>
        /// </summary>
        public const int LGLegacyLanguageEN24620 = 61562253;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-70001-EN-247-2-0
        /// 使命中概率提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN24720 = 1240773315;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-70002-EN-248-2-0
        /// 使闪避敌人攻击的概率提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN24820 = 1334540285;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-70003-EN-249-2-0
        /// 使格挡敌人攻击的概率提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN24920 = 496733567;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-70004-EN-250-2-0
        /// 使暴击概率提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN25020 = 827375034;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-70005-EN-251-2-0
        /// 使致命一击概率提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN25120 = 1117478376;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-70006-EN-252-2-0
        /// 每次攻击额外附加%s光之伤害
        /// </summary>
        public const int LGLegacyLanguageEN25220 = 1272732810;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-70007-EN-253-2-0
        /// 每次攻击额外附加%s火焰伤害
        /// </summary>
        public const int LGLegacyLanguageEN25320 = 1045616052;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-70008-EN-254-2-0
        /// 每次攻击额外附加%s冰霜伤害
        /// </summary>
        public const int LGLegacyLanguageEN25420 = 375293626;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-70009-EN-255-2-0
        /// 每次攻击额外附加%s暗影伤害
        /// </summary>
        public const int LGLegacyLanguageEN25520 = 1661473728;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80000-EN-256-2-0
        /// 命中率提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN25620 = 1447566355;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80002-EN-258-2-0
        /// +59点冰霜伤害，且减少目标25%攻速，持续1秒
        /// </summary>
        public const int LGLegacyLanguageEN25820 = 1544321811;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80003-EN-259-2-0
        /// +108点冰霜伤害，且减少目标25%攻速，持续1秒
        /// </summary>
        public const int LGLegacyLanguageEN25920 = 1592502485;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80004-EN-260-2-0
        /// +173点冰霜伤害，且减少目标25%攻速，持续1秒
        /// </summary>
        public const int LGLegacyLanguageEN26020 = 1327523990;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80005-EN-261-2-0
        /// +264点冰霜伤害，且减少目标25%攻速，持续1秒
        /// </summary>
        public const int LGLegacyLanguageEN26120 = 1672214492;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80006-EN-262-2-0
        /// +399点冰霜伤害，且减少目标25%攻速，持续1秒
        /// </summary>
        public const int LGLegacyLanguageEN26220 = 1055021582;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80007-EN-263-2-0
        /// +607点冰霜伤害，且减少目标25%攻速，持续1秒
        /// </summary>
        public const int LGLegacyLanguageEN26320 = 94689520;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80008-EN-264-2-0
        /// +934点冰霜伤害，且减少目标25%攻速，持续1秒
        /// </summary>
        public const int LGLegacyLanguageEN26420 = 1512213910;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80009-EN-265-2-0
        /// +%s点火焰伤害
        /// </summary>
        public const int LGLegacyLanguageEN26520 = 265615140;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80010-EN-266-2-0
        /// +1或者118点圣光伤害
        /// </summary>
        public const int LGLegacyLanguageEN26620 = 1688890719;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80011-EN-267-2-0
        /// +1或者274点圣光伤害
        /// </summary>
        public const int LGLegacyLanguageEN26720 = 958227469;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80012-EN-268-2-0
        /// +1或者427点圣光伤害
        /// </summary>
        public const int LGLegacyLanguageEN26820 = 1289420863;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80013-EN-269-2-0
        /// +1或者648点圣光伤害
        /// </summary>
        public const int LGLegacyLanguageEN26920 = 284839753;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80014-EN-270-2-0
        /// +1或者982点圣光伤害
        /// </summary>
        public const int LGLegacyLanguageEN27020 = 1065677264;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80015-EN-271-2-0
        /// +1或者1502点圣光伤害
        /// </summary>
        public const int LGLegacyLanguageEN27120 = 1516073734;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80016-EN-272-2-0
        /// +1或者2919点圣光伤害
        /// </summary>
        public const int LGLegacyLanguageEN27220 = 542143528;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80017-EN-273-2-0
        /// +5黑暗伤害,持续3秒
        /// </summary>
        public const int LGLegacyLanguageEN27320 = 497017890;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80018-EN-274-2-0
        /// +20黑暗伤害,持续3秒
        /// </summary>
        public const int LGLegacyLanguageEN27420 = 347714104;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80019-EN-275-2-0
        /// +27黑暗伤害,持续3秒
        /// </summary>
        public const int LGLegacyLanguageEN27520 = 1562981678;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80020-EN-276-2-0
        /// +36黑暗伤害,持续3秒
        /// </summary>
        public const int LGLegacyLanguageEN27620 = 716348687;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80021-EN-277-2-0
        /// +58黑暗伤害,持续3秒
        /// </summary>
        public const int LGLegacyLanguageEN27720 = 1152180997;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80022-EN-278-2-0
        /// +88黑暗伤害,持续3秒
        /// </summary>
        public const int LGLegacyLanguageEN27820 = 744538911;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80023-EN-279-2-0
        /// +133黑暗伤害,持续3秒
        /// </summary>
        public const int LGLegacyLanguageEN27920 = 455331457;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80024-EN-280-2-0
        /// 攻击力提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN28020 = 983225126;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80026-EN-282-2-0
        /// 防御提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN28220 = 1621205630;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80027-EN-283-2-0
        /// 法力增加%s点
        /// </summary>
        public const int LGLegacyLanguageEN28320 = 1926085992;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80028-EN-284-2-0
        /// 火焰抗性提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN28420 = 1507839182;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80029-EN-285-2-0
        /// 冰霜抗性提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN28520 = 1176508036;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80030-EN-286-2-0
        /// 圣光抗性提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN28620 = 1700433475;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80031-EN-287-2-0
        /// 黑暗抗性提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN28720 = 444082697;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80033-EN-289-2-0
        /// 损失的生命值的%s%%转换成法力
        /// </summary>
        public const int LGLegacyLanguageEN28920 = 265442029;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80034-EN-290-2-0
        /// 幸运值增加%s点
        /// </summary>
        public const int LGLegacyLanguageEN29020 = 1058444732;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80035-EN-291-2-0
        /// 命中回蓝+%s
        /// </summary>
        public const int LGLegacyLanguageEN29120 = 1813227306;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80036-EN-292-2-0
        /// +%s力量
        /// </summary>
        public const int LGLegacyLanguageEN29220 = 704375988;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80037-EN-293-2-0
        /// +%s敏捷
        /// </summary>
        public const int LGLegacyLanguageEN29320 = 1625697318;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80038-EN-294-2-0
        /// +%s智力
        /// </summary>
        public const int LGLegacyLanguageEN29420 = 1464532844;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80039-EN-295-2-0
        /// +%s耐力
        /// </summary>
        public const int LGLegacyLanguageEN29520 = 1058618362;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80040-EN-296-2-0
        /// +%s精神
        /// </summary>
        public const int LGLegacyLanguageEN29620 = 1049946787;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80041-EN-297-2-0
        /// +%s点生命
        /// </summary>
        public const int LGLegacyLanguageEN29720 = 55448417;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80042-EN-298-2-0
        /// 命中吸血+%s
        /// </summary>
        public const int LGLegacyLanguageEN29820 = 1041004155;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80044-EN-300-2-0
        /// 生命恢复增加%s%%
        /// </summary>
        public const int LGLegacyLanguageEN30020 = 1954454991;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80045-EN-301-2-0
        /// 攻速增加%s%%
        /// </summary>
        public const int LGLegacyLanguageEN30120 = 1951448405;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80046-EN-302-2-0
        /// 格挡概率提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN30220 = 862502887;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80049-EN-305-2-0
        /// 反弹%s%%伤害
        /// </summary>
        public const int LGLegacyLanguageEN30520 = 781906589;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80050-EN-306-2-0
        /// 生命提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN30620 = 582359986;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-80051-EN-307-2-0
        /// 法力提高%s%%
        /// </summary>
        public const int LGLegacyLanguageEN30720 = 230399008;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-49001-CN-308-3-0
        /// 冰雨
        /// </summary>
        public const int LGLegacyLanguageCN30830 = 185227736;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-49002-CN-309-3-0
        /// 手持法杖向地面区域引导冰雨3秒，移动打断施法，扑灭范围内的灾害火焰。
        /// </summary>
        public const int LGLegacyLanguageCN30930 = 2111422588;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61001-CN-310-3-0
        /// 兽人战车
        /// </summary>
        public const int LGLegacyLanguageCN31030 = 536814643;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61002-CN-311-3-0
        /// 狂战士
        /// </summary>
        public const int LGLegacyLanguageCN31130 = 989674575;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61003-CN-312-3-0
        /// 幼龙
        /// </summary>
        public const int LGLegacyLanguageCN31230 = 1467063831;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61004-CN-313-3-0
        /// 兽人步兵
        /// </summary>
        public const int LGLegacyLanguageCN31330 = 1918735827;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61005-CN-314-3-0
        /// 猎头者
        /// </summary>
        public const int LGLegacyLanguageCN31430 = 889469507;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61006-CN-315-3-0
        /// 野猪骑士
        /// </summary>
        public const int LGLegacyLanguageCN31530 = 667203191;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61007-CN-316-3-0
        /// 兽人苦工
        /// </summary>
        public const int LGLegacyLanguageCN31630 = 1004565791;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61008-CN-317-3-0
        /// 兽人术士
        /// </summary>
        public const int LGLegacyLanguageCN31730 = 340277363;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61009-CN-318-3-0
        /// 雏龙
        /// </summary>
        public const int LGLegacyLanguageCN31830 = 54852707;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61010-CN-319-3-0
        /// 成年火龙
        /// </summary>
        public const int LGLegacyLanguageCN31930 = 1266157570;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61011-CN-320-3-0
        /// 远古火龙
        /// </summary>
        public const int LGLegacyLanguageCN32030 = 1897781019;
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
        /// LG-TaskConfig-Task-60001-Description-3-3-0
        /// 打水去交易行救火
        /// </summary>
        public const int LGTaskDescription330 = 1366865192;
        /// <summary>
        /// LG-TaskConfig-Task-60002-Description-4-3-0
        /// 打水去旅店和医院救火
        /// </summary>
        public const int LGTaskDescription430 = 1539230652;
        /// <summary>
        /// LG-TaskConfig-Task-60003-Description-5-3-0
        /// 救出受困的英雄
        /// </summary>
        public const int LGTaskDescription530 = 1368361596;
        /// <summary>
        /// LG-TaskConfig-Task-60004-Description-6-3-0
        /// 招募石盾加伦
        /// </summary>
        public const int LGTaskDescription630 = 805490824;
        /// <summary>
        /// LG-TaskConfig-Task-60101-Description-7-3-0
        /// 使用退伍金修复医院
        /// </summary>
        public const int LGTaskDescription730 = 556928055;
        /// <summary>
        /// LG-TaskConfig-Task-60102-Description-8-3-0
        /// 购买宁神花
        /// </summary>
        public const int LGTaskDescription830 = 1091331411;
        /// <summary>
        /// LG-TaskConfig-Task-60103-Description-9-3-0
        /// 生产微效药剂
        /// </summary>
        public const int LGTaskDescription930 = 894911315;
        /// <summary>
        /// LG-TaskConfig-Task-60104-Description-10-3-0
        /// 等待加伦疗伤
        /// </summary>
        public const int LGTaskDescription1030 = 607372364;
        /// <summary>
        /// LG-TaskConfig-Task-60105-Description-11-3-0
        /// 观察加伦前往探索
        /// </summary>
        public const int LGTaskDescription1130 = 341246218;
        /// <summary>
        /// LG-TaskConfig-Task-60106-Description-12-3-0
        /// 与兄弟对话
        /// </summary>
        public const int LGTaskDescription1230 = 704308476;
        /// <summary>
        /// LG-TaskConfig-Task-60112-Description-13-3-0
        /// 去狮鹫管理员吹响哨子
        /// </summary>
        public const int LGTaskDescription1330 = 1600615988;
        /// <summary>
        /// LG-TaskConfig-Task-60113-Description-14-3-0
        /// 招募影刃凯
        /// </summary>
        public const int LGTaskDescription1430 = 352205968;
        /// <summary>
        /// LG-TaskConfig-Task-60114-Description-15-3-0
        /// 招募快枪托比
        /// </summary>
        public const int LGTaskDescription1530 = 976223176;
        /// <summary>
        /// LG-TaskConfig-Task-60107-Description-16-3-0
        /// 为英雄们修复旅店
        /// </summary>
        public const int LGTaskDescription1630 = 1574041541;
        /// <summary>
        /// LG-TaskConfig-Task-60108-Description-17-3-0
        /// 购买1个美味小鱼
        /// </summary>
        public const int LGTaskDescription1730 = 1275395789;
        /// <summary>
        /// LG-TaskConfig-Task-60109-Description-18-3-0
        /// 找旅店老板生产炸鱼
        /// </summary>
        public const int LGTaskDescription1830 = 1368390401;
        /// <summary>
        /// LG-TaskConfig-Task-60110-Description-19-3-0
        /// 等待他们享用炸鱼
        /// </summary>
        public const int LGTaskDescription1930 = 1564160488;
        /// <summary>
        /// LG-TaskConfig-Task-60111-Description-20-3-0
        /// 通关霍尔山1.山脚
        /// </summary>
        public const int LGTaskDescription2030 = 505057981;
        /// <summary>
        /// LG-TaskConfig-Task-62001-Description-21-3-0
        /// 修复旅店，恢复营业
        /// </summary>
        public const int LGTaskDescription2130 = 2026846462;
        /// <summary>
        /// LG-TaskConfig-Task-62002-Description-22-3-0
        /// 修复医院，恢复营业
        /// </summary>
        public const int LGTaskDescription2230 = 665873440;
        /// <summary>
        /// LG-TaskConfig-Task-62003-Description-23-3-0
        /// 修复商店，恢复营业
        /// </summary>
        public const int LGTaskDescription2330 = 44454194;
        /// <summary>
        /// LG-TaskConfig-Task-62004-Description-24-3-0
        /// 前往狮鹫，解锁狮鹫
        /// </summary>
        public const int LGTaskDescription2430 = 626268568;
        /// <summary>
        /// LG-TaskConfig-Task-62005-Description-25-3-0
        /// 修复铁匠铺，恢复营业
        /// </summary>
        public const int LGTaskDescription2530 = 1419580622;
        /// <summary>
        /// LG-TaskConfig-Task-62006-Description-26-3-0
        /// 修复珠宝店，恢复营业
        /// </summary>
        public const int LGTaskDescription2630 = 2124648096;
        /// <summary>
        /// LG-TaskConfig-Task-62007-Description-27-3-0
        /// 修复裁缝店，恢复营业
        /// </summary>
        public const int LGTaskDescription2730 = 199323482;
        /// <summary>
        /// LG-TaskConfig-Task-59001-Description-28-3-0
        /// 学习冰雨魔法
        /// </summary>
        public const int LGTaskDescription2830 = 1221532607;
        /// <summary>
        /// LG-TaskConfig-Task-59002-Description-29-3-0
        /// 释放冰雨扑灭商店火灾
        /// </summary>
        public const int LGTaskDescription2930 = 1735435819;
        /// <summary>
        /// LG-TaskConfig-Task-59003-Description-30-3-0
        /// 释放冰雨扑灭旅店火灾
        /// </summary>
        public const int LGTaskDescription3030 = 2090139936;
        /// <summary>
        /// LG-TaskConfig-Task-59004-Description-31-3-0
        /// 释放冰雨扑灭医院火灾
        /// </summary>
        public const int LGTaskDescription3130 = 1635522824;
        /// <summary>
        /// LG-TaskConfig-Task-59005-Description-32-3-0
        /// 清理横梁，救出受困的加伦
        /// </summary>
        public const int LGTaskDescription3230 = 1509253564;
        /// <summary>
        /// LG-TaskConfig-Task-59006-Description-33-3-0
        /// 招募受伤的石盾加伦
        /// </summary>
        public const int LGTaskDescription3330 = 1085755500;
        /// <summary>
        /// LG-TaskConfig-Task-59007-Description-34-3-0
        /// 去商店购买宁神花
        /// </summary>
        public const int LGTaskDescription3430 = 1972120720;
        /// <summary>
        /// LG-TaskConfig-Task-59008-Description-35-3-0
        /// 在医院生产微效药剂
        /// </summary>
        public const int LGTaskDescription3530 = 1720305976;
        /// <summary>
        /// LG-TaskConfig-Task-59009-Description-36-3-0
        /// 使用微效药剂治疗加伦
        /// </summary>
        public const int LGTaskDescription3630 = 437546580;
        /// <summary>
        /// LG-TaskConfig-Task-59010-Description-37-3-0
        /// 去商店购买美味小鱼
        /// </summary>
        public const int LGTaskDescription3730 = 991187061;
        /// <summary>
        /// LG-TaskConfig-Task-59011-Description-38-3-0
        /// 在旅店制作炸鱼
        /// </summary>
        public const int LGTaskDescription3830 = 686205585;
        /// <summary>
        /// LG-TaskConfig-Task-59012-Description-39-3-0
        /// 在旅店为英雄们补给炸鱼
        /// </summary>
        public const int LGTaskDescription3930 = 1814318337;
        /// <summary>
        /// LG-TaskConfig-Task-59013-Description-40-3-0
        /// 找驯兽师吹响狮鹫哨
        /// </summary>
        public const int LGTaskDescription4030 = 186146708;
        /// <summary>
        /// LG-TaskConfig-Task-59016-Description-43-3-0
        /// 在狮鹫处编队，前往村外消灭入侵者
        /// </summary>
        public const int LGTaskDescription4330 = 1268881632;
        /// <summary>
        /// LG-TaskConfig-Task-62008-Description-44-3-0
        /// 前往金矿，开通矿洞
        /// </summary>
        public const int LGTaskDescription4430 = 2084779766;
        /// <summary>
        /// LG-TaskConfig-Task-59017-Description-45-3-0
        /// 招募矿工，开始采金
        /// </summary>
        public const int LGTaskDescription4530 = 184410423;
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