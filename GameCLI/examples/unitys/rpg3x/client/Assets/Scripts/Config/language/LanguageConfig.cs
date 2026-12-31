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
        /// LG-CommonTextConfig-CommonText-1019-Context-24-2-0
        /// 村长 ID {0}
        /// </summary>
        public const int LGCommonTextContext2420 = 1750491457;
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
        /// 去水井打水，扑灭大火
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
        /// LG-CommonTextConfig-CommonText-79000-Context-64-2-0
        /// 英雄技能
        /// </summary>
        public const int LGCommonTextContext6420 = 1901364898;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79001-Context-65-2-0
        /// 英雄天赋
        /// </summary>
        public const int LGCommonTextContext6520 = 1324927164;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79002-Context-66-2-0
        /// 已学 {0} / {1}
        /// </summary>
        public const int LGCommonTextContext6620 = 973180602;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79003-Context-67-2-0
        /// {0} · {1} 级
        /// </summary>
        public const int LGCommonTextContext6720 = 1457227248;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79004-Context-68-2-0
        /// 冷却 {0} 秒　·　{1}
        /// </summary>
        public const int LGCommonTextContext6820 = 2052433906;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79005-Context-69-2-0
        /// 距离 {0} 米
        /// </summary>
        public const int LGCommonTextContext6920 = 1381574012;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79006-Context-70-2-0
        /// 自身
        /// </summary>
        public const int LGCommonTextContext7020 = 721448665;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79008-Context-72-2-0
        /// 可学习
        /// </summary>
        public const int LGCommonTextContext7220 = 515188001;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79009-Context-73-2-0
        /// 学习技能
        /// </summary>
        public const int LGCommonTextContext7320 = 1309349291;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79010-Context-74-2-0
        /// 等级 {0} / {1}
        /// </summary>
        public const int LGCommonTextContext7420 = 313362316;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79011-Context-75-2-0
        /// 施放需要法杖
        /// </summary>
        public const int LGCommonTextContext7520 = 1663723998;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79012-Context-76-2-0
        /// 技能学习不消耗天赋点
        /// </summary>
        public const int LGCommonTextContext7620 = 1868354204;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79013-Context-77-2-0
        /// 剩余天赋点　{0} / {1}
        /// </summary>
        public const int LGCommonTextContext7720 = 1906967650;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79014-Context-78-2-0
        /// 重置
        /// </summary>
        public const int LGCommonTextContext7820 = 1344559532;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79015-Context-79-2-0
        /// 学习天赋
        /// </summary>
        public const int LGCommonTextContext7920 = 1893491590;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79016-Context-80-2-0
        /// 提升等级
        /// </summary>
        public const int LGCommonTextContext8020 = 790145377;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79017-Context-81-2-0
        /// 已满级
        /// </summary>
        public const int LGCommonTextContext8120 = 484297343;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79018-Context-82-2-0
        /// 需要先学习{0}
        /// </summary>
        public const int LGCommonTextContext8220 = 906573273;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79019-Context-83-2-0
        /// 前面各阶需投入 {0} 点
        /// </summary>
        public const int LGCommonTextContext8320 = 553572091;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79020-Context-84-2-0
        /// 消耗 {0} 点天赋点
        /// </summary>
        public const int LGCommonTextContext8420 = 1509342386;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79021-Context-85-2-0
        /// 下一级　{0}
        /// </summary>
        public const int LGCommonTextContext8520 = 1511466852;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79022-Context-86-2-0
        /// 当前　{0}
        /// </summary>
        public const int LGCommonTextContext8620 = 1646673002;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79024-Context-88-2-0
        /// 取消
        /// </summary>
        public const int LGCommonTextContext8820 = 672179546;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79025-Context-89-2-0
        /// 10 级开放天赋
        /// </summary>
        public const int LGCommonTextContext8920 = 906367948;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79026-Context-90-2-0
        /// 已达上限
        /// </summary>
        public const int LGCommonTextContext9020 = 1207021937;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79027-Context-91-2-0
        /// 重置后返还 {0} 点，保留基础技能。
        /// </summary>
        public const int LGCommonTextContext9120 = 1324433663;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79100-Context-92-2-0
        /// 战士
        /// </summary>
        public const int LGCommonTextContext9220 = 1360382126;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79110-Context-93-2-0
        /// 武器
        /// </summary>
        public const int LGCommonTextContext9320 = 902994138;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80000-Context-94-2-0
        /// 锋刃
        /// </summary>
        public const int LGCommonTextContext9420 = 494807013;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80001-Context-95-2-0
        /// 撕裂
        /// </summary>
        public const int LGCommonTextContext9520 = 1676799531;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80002-Context-96-2-0
        /// 长驱
        /// </summary>
        public const int LGCommonTextContext9620 = 1520309177;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80003-Context-97-2-0
        /// 熟练
        /// </summary>
        public const int LGCommonTextContext9720 = 949092955;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80004-Context-98-2-0
        /// 踏阵
        /// </summary>
        public const int LGCommonTextContext9820 = 1963738245;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80005-Context-99-2-0
        /// 锐意
        /// </summary>
        public const int LGCommonTextContext9920 = 372759859;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80006-Context-100-2-0
        /// 破甲击
        /// </summary>
        public const int LGCommonTextContext10020 = 1372138145;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80007-Context-101-2-0
        /// 裂隙
        /// </summary>
        public const int LGCommonTextContext10120 = 1425097657;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80008-Context-102-2-0
        /// 乘隙
        /// </summary>
        public const int LGCommonTextContext10220 = 83041961;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80009-Context-103-2-0
        /// 放血
        /// </summary>
        public const int LGCommonTextContext10320 = 1585464889;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80010-Context-104-2-0
        /// 横扫追击
        /// </summary>
        public const int LGCommonTextContext10420 = 1023497174;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80011-Context-105-2-0
        /// 余震
        /// </summary>
        public const int LGCommonTextContext10520 = 1594741886;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80012-Context-106-2-0
        /// 处决
        /// </summary>
        public const int LGCommonTextContext10620 = 991561562;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80013-Context-107-2-0
        /// 追击
        /// </summary>
        public const int LGCommonTextContext10720 = 988068618;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80014-Context-108-2-0
        /// 断阵重击
        /// </summary>
        public const int LGCommonTextContext10820 = 2087660774;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79111-Context-109-2-0
        /// 狂怒
        /// </summary>
        public const int LGCommonTextContext10920 = 802832245;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80015-Context-110-2-0
        /// 凶猛
        /// </summary>
        public const int LGCommonTextContext11020 = 118673484;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80016-Context-111-2-0
        /// 热血
        /// </summary>
        public const int LGCommonTextContext11120 = 385887862;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80017-Context-112-2-0
        /// 疾奔
        /// </summary>
        public const int LGCommonTextContext11220 = 940785004;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80018-Context-113-2-0
        /// 重拳
        /// </summary>
        public const int LGCommonTextContext11320 = 803782242;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80019-Context-114-2-0
        /// 止痛
        /// </summary>
        public const int LGCommonTextContext11420 = 874386148;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80020-Context-115-2-0
        /// 双击
        /// </summary>
        public const int LGCommonTextContext11520 = 1555782175;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80021-Context-116-2-0
        /// 狂热
        /// </summary>
        public const int LGCommonTextContext11620 = 672887993;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80022-Context-117-2-0
        /// 持久
        /// </summary>
        public const int LGCommonTextContext11720 = 1714194703;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80023-Context-118-2-0
        /// 血性
        /// </summary>
        public const int LGCommonTextContext11820 = 180645597;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80024-Context-119-2-0
        /// 震慑
        /// </summary>
        public const int LGCommonTextContext11920 = 826761959;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80025-Context-120-2-0
        /// 饮血
        /// </summary>
        public const int LGCommonTextContext12020 = 1256624996;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80026-Context-121-2-0
        /// 饥渴
        /// </summary>
        public const int LGCommonTextContext12120 = 334561594;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80027-Context-122-2-0
        /// 失控
        /// </summary>
        public const int LGCommonTextContext12220 = 1868670296;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80028-Context-123-2-0
        /// 追猎
        /// </summary>
        public const int LGCommonTextContext12320 = 1033906410;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80029-Context-124-2-0
        /// 血战到底
        /// </summary>
        public const int LGCommonTextContext12420 = 1158167692;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79112-Context-125-2-0
        /// 防护
        /// </summary>
        public const int LGCommonTextContext12520 = 483483418;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80030-Context-126-2-0
        /// 盾牌专精
        /// </summary>
        public const int LGCommonTextContext12620 = 1773043252;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80031-Context-127-2-0
        /// 坚甲
        /// </summary>
        public const int LGCommonTextContext12720 = 853778048;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80032-Context-128-2-0
        /// 稳步
        /// </summary>
        public const int LGCommonTextContext12820 = 1227170484;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80033-Context-129-2-0
        /// 预知
        /// </summary>
        public const int LGCommonTextContext12920 = 486744424;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80034-Context-130-2-0
        /// 守卫
        /// </summary>
        public const int LGCommonTextContext13020 = 1420580711;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80035-Context-131-2-0
        /// 威慑
        /// </summary>
        public const int LGCommonTextContext13120 = 603414031;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80036-Context-132-2-0
        /// 迎敌嘲讽
        /// </summary>
        public const int LGCommonTextContext13220 = 1191386511;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80037-Context-133-2-0
        /// 喝令
        /// </summary>
        public const int LGCommonTextContext13320 = 191615687;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80038-Context-134-2-0
        /// 盾缘
        /// </summary>
        public const int LGCommonTextContext13420 = 1573031223;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80039-Context-135-2-0
        /// 厚甲
        /// </summary>
        public const int LGCommonTextContext13520 = 993743583;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80040-Context-136-2-0
        /// 盾墙
        /// </summary>
        public const int LGCommonTextContext13620 = 1546504082;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80041-Context-137-2-0
        /// 坚壁
        /// </summary>
        public const int LGCommonTextContext13720 = 1838156522;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80042-Context-138-2-0
        /// 卫城
        /// </summary>
        public const int LGCommonTextContext13820 = 739373102;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80043-Context-139-2-0
        /// 守护本能
        /// </summary>
        public const int LGCommonTextContext13920 = 1701175110;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80044-Context-140-2-0
        /// 不破防线
        /// </summary>
        public const int LGCommonTextContext14020 = 1310271207;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79101-Context-141-2-0
        /// 法师
        /// </summary>
        public const int LGCommonTextContext14120 = 204630912;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79113-Context-142-2-0
        /// 奥术
        /// </summary>
        public const int LGCommonTextContext14220 = 1370023458;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80045-Context-143-2-0
        /// 奥术智慧
        /// </summary>
        public const int LGCommonTextContext14320 = 1010819517;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80046-Context-144-2-0
        /// 冥思
        /// </summary>
        public const int LGCommonTextContext14420 = 289683133;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80047-Context-145-2-0
        /// 精准施法
        /// </summary>
        public const int LGCommonTextContext14520 = 152426229;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80048-Context-146-2-0
        /// 节能施法
        /// </summary>
        public const int LGCommonTextContext14620 = 1890408813;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80049-Context-147-2-0
        /// 折跃
        /// </summary>
        public const int LGCommonTextContext14720 = 1299930005;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80050-Context-148-2-0
        /// 凝神
        /// </summary>
        public const int LGCommonTextContext14820 = 1306601226;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80051-Context-149-2-0
        /// 法力回响
        /// </summary>
        public const int LGCommonTextContext14920 = 1184163458;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80052-Context-150-2-0
        /// 蓄势
        /// </summary>
        public const int LGCommonTextContext15020 = 1803823125;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80053-Context-151-2-0
        /// 魔力屏障
        /// </summary>
        public const int LGCommonTextContext15120 = 1778269985;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80054-Context-152-2-0
        /// 聚能
        /// </summary>
        public const int LGCommonTextContext15220 = 1228704929;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80055-Context-153-2-0
        /// 奥术复写
        /// </summary>
        public const int LGCommonTextContext15320 = 1671156893;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80056-Context-154-2-0
        /// 深印
        /// </summary>
        public const int LGCommonTextContext15420 = 1019022973;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80057-Context-155-2-0
        /// 充能
        /// </summary>
        public const int LGCommonTextContext15520 = 689815313;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80058-Context-156-2-0
        /// 灵巧咏唱
        /// </summary>
        public const int LGCommonTextContext15620 = 917132225;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80059-Context-157-2-0
        /// 时序涌动
        /// </summary>
        public const int LGCommonTextContext15720 = 1704647685;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79114-Context-158-2-0
        /// 火焰
        /// </summary>
        public const int LGCommonTextContext15820 = 1226634840;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80060-Context-159-2-0
        /// 炽热
        /// </summary>
        public const int LGCommonTextContext15920 = 326818619;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80061-Context-160-2-0
        /// 火花
        /// </summary>
        public const int LGCommonTextContext16020 = 1078673384;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80062-Context-161-2-0
        /// 余温
        /// </summary>
        public const int LGCommonTextContext16120 = 1183781446;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80063-Context-162-2-0
        /// 焦土
        /// </summary>
        public const int LGCommonTextContext16220 = 1025659292;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80064-Context-163-2-0
        /// 热浪
        /// </summary>
        public const int LGCommonTextContext16320 = 2005247646;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80065-Context-164-2-0
        /// 烈焰亲和
        /// </summary>
        public const int LGCommonTextContext16420 = 1223433720;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80066-Context-165-2-0
        /// 引燃
        /// </summary>
        public const int LGCommonTextContext16520 = 957760726;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80067-Context-166-2-0
        /// 添柴
        /// </summary>
        public const int LGCommonTextContext16620 = 1545109060;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80068-Context-167-2-0
        /// 熔解
        /// </summary>
        public const int LGCommonTextContext16720 = 1968312686;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80069-Context-168-2-0
        /// 灼痛
        /// </summary>
        public const int LGCommonTextContext16820 = 1441775816;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80070-Context-169-2-0
        /// 火种
        /// </summary>
        public const int LGCommonTextContext16920 = 2099179649;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80071-Context-170-2-0
        /// 风助火势
        /// </summary>
        public const int LGCommonTextContext17020 = 443751568;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80072-Context-171-2-0
        /// 流星
        /// </summary>
        public const int LGCommonTextContext17120 = 2083067654;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80073-Context-172-2-0
        /// 爆燃
        /// </summary>
        public const int LGCommonTextContext17220 = 332326704;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80074-Context-173-2-0
        /// 红莲天坠
        /// </summary>
        public const int LGCommonTextContext17320 = 870058250;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79115-Context-174-2-0
        /// 冰霜
        /// </summary>
        public const int LGCommonTextContext17420 = 1815798801;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80075-Context-175-2-0
        /// 冰晶
        /// </summary>
        public const int LGCommonTextContext17520 = 1922771715;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80076-Context-176-2-0
        /// 寒甲
        /// </summary>
        public const int LGCommonTextContext17620 = 1040422059;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80077-Context-177-2-0
        /// 冷静
        /// </summary>
        public const int LGCommonTextContext17720 = 1558023811;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80078-Context-178-2-0
        /// 寒意
        /// </summary>
        public const int LGCommonTextContext17820 = 1836037739;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80079-Context-179-2-0
        /// 冰步
        /// </summary>
        public const int LGCommonTextContext17920 = 1650792107;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80080-Context-180-2-0
        /// 霜刃
        /// </summary>
        public const int LGCommonTextContext18020 = 1767737587;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80081-Context-181-2-0
        /// 寒潮
        /// </summary>
        public const int LGCommonTextContext18120 = 1917438259;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80082-Context-182-2-0
        /// 长冬
        /// </summary>
        public const int LGCommonTextContext18220 = 1781492927;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80083-Context-183-2-0
        /// 碎冰
        /// </summary>
        public const int LGCommonTextContext18320 = 695744119;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80084-Context-184-2-0
        /// 冻土
        /// </summary>
        public const int LGCommonTextContext18420 = 754917987;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80085-Context-185-2-0
        /// 冰缚
        /// </summary>
        public const int LGCommonTextContext18520 = 1454334323;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80086-Context-186-2-0
        /// 寒锁
        /// </summary>
        public const int LGCommonTextContext18620 = 1929948983;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80087-Context-187-2-0
        /// 雪崩
        /// </summary>
        public const int LGCommonTextContext18720 = 2075089167;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80088-Context-188-2-0
        /// 冰盾
        /// </summary>
        public const int LGCommonTextContext18820 = 735702163;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80089-Context-189-2-0
        /// 极寒领域
        /// </summary>
        public const int LGCommonTextContext18920 = 2067181299;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79102-Context-190-2-0
        /// 牧师
        /// </summary>
        public const int LGCommonTextContext19020 = 2058009971;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79116-Context-191-2-0
        /// 戒律
        /// </summary>
        public const int LGCommonTextContext19120 = 594947029;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80090-Context-192-2-0
        /// 坚定
        /// </summary>
        public const int LGCommonTextContext19220 = 90325141;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80091-Context-193-2-0
        /// 专注
        /// </summary>
        public const int LGCommonTextContext19320 = 615510545;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80092-Context-194-2-0
        /// 韧性
        /// </summary>
        public const int LGCommonTextContext19420 = 163470505;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80093-Context-195-2-0
        /// 坚心
        /// </summary>
        public const int LGCommonTextContext19520 = 2045729829;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80094-Context-196-2-0
        /// 灵感
        /// </summary>
        public const int LGCommonTextContext19620 = 1103941485;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80095-Context-197-2-0
        /// 庇护
        /// </summary>
        public const int LGCommonTextContext19720 = 1611377057;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80096-Context-198-2-0
        /// 光盾
        /// </summary>
        public const int LGCommonTextContext19820 = 1050475161;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80097-Context-199-2-0
        /// 厚盾
        /// </summary>
        public const int LGCommonTextContext19920 = 458459101;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80098-Context-200-2-0
        /// 沉着
        /// </summary>
        public const int LGCommonTextContext20020 = 409544255;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80099-Context-201-2-0
        /// 净化
        /// </summary>
        public const int LGCommonTextContext20120 = 806800823;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80100-Context-202-2-0
        /// 借时
        /// </summary>
        public const int LGCommonTextContext20220 = 599787187;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80101-Context-203-2-0
        /// 回收
        /// </summary>
        public const int LGCommonTextContext20320 = 185701171;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80102-Context-204-2-0
        /// 坚定意志
        /// </summary>
        public const int LGCommonTextContext20420 = 1215155075;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80103-Context-205-2-0
        /// 急援
        /// </summary>
        public const int LGCommonTextContext20520 = 199338107;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80104-Context-206-2-0
        /// 圣域
        /// </summary>
        public const int LGCommonTextContext20620 = 708093587;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79117-Context-207-2-0
        /// 神圣
        /// </summary>
        public const int LGCommonTextContext20720 = 198651992;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80105-Context-208-2-0
        /// 圣光研习
        /// </summary>
        public const int LGCommonTextContext20820 = 844059346;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80106-Context-209-2-0
        /// 慈悲
        /// </summary>
        public const int LGCommonTextContext20920 = 1940844136;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80107-Context-210-2-0
        /// 宁神
        /// </summary>
        public const int LGCommonTextContext21020 = 43490285;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80108-Context-211-2-0
        /// 圣心
        /// </summary>
        public const int LGCommonTextContext21120 = 2041472559;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80109-Context-212-2-0
        /// 安抚
        /// </summary>
        public const int LGCommonTextContext21220 = 1913396345;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80110-Context-213-2-0
        /// 祝福
        /// </summary>
        public const int LGCommonTextContext21320 = 127119444;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80111-Context-214-2-0
        /// 愈合
        /// </summary>
        public const int LGCommonTextContext21420 = 253854738;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80112-Context-215-2-0
        /// 春泉
        /// </summary>
        public const int LGCommonTextContext21520 = 223721672;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80113-Context-216-2-0
        /// 守望
        /// </summary>
        public const int LGCommonTextContext21620 = 582515858;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80114-Context-217-2-0
        /// 余晖
        /// </summary>
        public const int LGCommonTextContext21720 = 1460311172;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80115-Context-218-2-0
        /// 光之接力
        /// </summary>
        public const int LGCommonTextContext21820 = 1546568322;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80116-Context-219-2-0
        /// 长明
        /// </summary>
        public const int LGCommonTextContext21920 = 71859024;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80117-Context-220-2-0
        /// 仁心
        /// </summary>
        public const int LGCommonTextContext22020 = 371567083;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80118-Context-221-2-0
        /// 复苏
        /// </summary>
        public const int LGCommonTextContext22120 = 1631487789;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80119-Context-222-2-0
        /// 黎明祷言
        /// </summary>
        public const int LGCommonTextContext22220 = 2044215387;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79118-Context-223-2-0
        /// 暗影
        /// </summary>
        public const int LGCommonTextContext22320 = 2121909547;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80120-Context-224-2-0
        /// 幽影
        /// </summary>
        public const int LGCommonTextContext22420 = 1660848125;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80121-Context-225-2-0
        /// 侵蚀
        /// </summary>
        public const int LGCommonTextContext22520 = 256986953;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80122-Context-226-2-0
        /// 暗幕
        /// </summary>
        public const int LGCommonTextContext22620 = 522793361;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80123-Context-227-2-0
        /// 暗言
        /// </summary>
        public const int LGCommonTextContext22720 = 1745112989;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80124-Context-228-2-0
        /// 汲取
        /// </summary>
        public const int LGCommonTextContext22820 = 774446893;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80125-Context-229-2-0
        /// 迟滞
        /// </summary>
        public const int LGCommonTextContext22920 = 938389969;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80126-Context-230-2-0
        /// 苦痛
        /// </summary>
        public const int LGCommonTextContext23020 = 662394438;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80127-Context-231-2-0
        /// 深伤
        /// </summary>
        public const int LGCommonTextContext23120 = 927622326;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80128-Context-232-2-0
        /// 衰弱
        /// </summary>
        public const int LGCommonTextContext23220 = 1355184186;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80129-Context-233-2-0
        /// 光暗轮转
        /// </summary>
        public const int LGCommonTextContext23320 = 1879399354;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80130-Context-234-2-0
        /// 赎罪
        /// </summary>
        public const int LGCommonTextContext23420 = 1499937;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80131-Context-235-2-0
        /// 转化
        /// </summary>
        public const int LGCommonTextContext23520 = 1381642641;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80132-Context-236-2-0
        /// 暗潮
        /// </summary>
        public const int LGCommonTextContext23620 = 1073179753;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80133-Context-237-2-0
        /// 回光
        /// </summary>
        public const int LGCommonTextContext23720 = 1064593929;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80134-Context-238-2-0
        /// 暮色协定
        /// </summary>
        public const int LGCommonTextContext23820 = 727206985;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79103-Context-239-2-0
        /// 盗贼
        /// </summary>
        public const int LGCommonTextContext23920 = 1706659260;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79119-Context-240-2-0
        /// 刺杀
        /// </summary>
        public const int LGCommonTextContext24020 = 1168959107;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80135-Context-241-2-0
        /// 精准
        /// </summary>
        public const int LGCommonTextContext24120 = 1361650586;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80136-Context-242-2-0
        /// 匕首专精
        /// </summary>
        public const int LGCommonTextContext24220 = 1831234518;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80138-Context-244-2-0
        /// 割裂
        /// </summary>
        public const int LGCommonTextContext24420 = 1500288914;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80139-Context-245-2-0
        /// 冷血
        /// </summary>
        public const int LGCommonTextContext24520 = 2101976658;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80140-Context-246-2-0
        /// 毒理
        /// </summary>
        public const int LGCommonTextContext24620 = 435030991;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80141-Context-247-2-0
        /// 淬毒
        /// </summary>
        public const int LGCommonTextContext24720 = 767458063;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80142-Context-248-2-0
        /// 剧毒
        /// </summary>
        public const int LGCommonTextContext24820 = 1325524527;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80143-Context-249-2-0
        /// 嗅血
        /// </summary>
        public const int LGCommonTextContext24920 = 304748591;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80144-Context-250-2-0
        /// 封喉
        /// </summary>
        public const int LGCommonTextContext25020 = 1761112216;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80145-Context-251-2-0
        /// 毒爆
        /// </summary>
        public const int LGCommonTextContext25120 = 1332174564;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80146-Context-252-2-0
        /// 催化
        /// </summary>
        public const int LGCommonTextContext25220 = 468094832;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80147-Context-253-2-0
        /// 绝杀
        /// </summary>
        public const int LGCommonTextContext25320 = 1861198124;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80148-Context-254-2-0
        /// 夺命
        /// </summary>
        public const int LGCommonTextContext25420 = 902451160;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80149-Context-255-2-0
        /// 致命配方
        /// </summary>
        public const int LGCommonTextContext25520 = 884453708;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79120-Context-256-2-0
        /// 战斗
        /// </summary>
        public const int LGCommonTextContext25620 = 1029454860;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80150-Context-257-2-0
        /// 双刃
        /// </summary>
        public const int LGCommonTextContext25720 = 128127792;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80151-Context-258-2-0
        /// 灵巧
        /// </summary>
        public const int LGCommonTextContext25820 = 1446772574;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80152-Context-259-2-0
        /// 招架
        /// </summary>
        public const int LGCommonTextContext25920 = 1325286340;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80153-Context-260-2-0
        /// 猛攻
        /// </summary>
        public const int LGCommonTextContext26020 = 27012639;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80154-Context-261-2-0
        /// 剑舞
        /// </summary>
        public const int LGCommonTextContext26120 = 1845767697;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80155-Context-262-2-0
        /// 熟手
        /// </summary>
        public const int LGCommonTextContext26220 = 2023110135;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80156-Context-263-2-0
        /// 连击
        /// </summary>
        public const int LGCommonTextContext26320 = 809759197;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80157-Context-264-2-0
        /// 双重打击
        /// </summary>
        public const int LGCommonTextContext26420 = 1170990607;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80158-Context-265-2-0
        /// 强袭
        /// </summary>
        public const int LGCommonTextContext26520 = 1573469305;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80159-Context-266-2-0
        /// 破绽
        /// </summary>
        public const int LGCommonTextContext26620 = 910301239;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80160-Context-267-2-0
        /// 剑刃乱舞
        /// </summary>
        public const int LGCommonTextContext26720 = 253672716;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80161-Context-268-2-0
        /// 横斩
        /// </summary>
        public const int LGCommonTextContext26820 = 990558858;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80162-Context-269-2-0
        /// 战意
        /// </summary>
        public const int LGCommonTextContext26920 = 1635175108;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80163-Context-270-2-0
        /// 余势
        /// </summary>
        public const int LGCommonTextContext27020 = 1569351429;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80164-Context-271-2-0
        /// 无尽剑舞
        /// </summary>
        public const int LGCommonTextContext27120 = 201141091;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79121-Context-272-2-0
        /// 敏锐
        /// </summary>
        public const int LGCommonTextContext27220 = 1205185861;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80165-Context-273-2-0
        /// 先手
        /// </summary>
        public const int LGCommonTextContext27320 = 2104734286;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80166-Context-274-2-0
        /// 轻足
        /// </summary>
        public const int LGCommonTextContext27420 = 583422122;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80167-Context-275-2-0
        /// 隐匿
        /// </summary>
        public const int LGCommonTextContext27520 = 521134106;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80168-Context-276-2-0
        /// 闪身
        /// </summary>
        public const int LGCommonTextContext27620 = 1152792206;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80169-Context-277-2-0
        /// 扰乱
        /// </summary>
        public const int LGCommonTextContext27720 = 233596838;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80170-Context-278-2-0
        /// 伺机
        /// </summary>
        public const int LGCommonTextContext27820 = 1619098013;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80171-Context-279-2-0
        /// 佯攻
        /// </summary>
        public const int LGCommonTextContext27920 = 905532589;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80172-Context-280-2-0
        /// 克制
        /// </summary>
        public const int LGCommonTextContext28020 = 55711980;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80173-Context-281-2-0
        /// 背袭
        /// </summary>
        public const int LGCommonTextContext28120 = 1782314500;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80174-Context-282-2-0
        /// 脱身
        /// </summary>
        public const int LGCommonTextContext28220 = 475514516;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80175-Context-283-2-0
        /// 暗影步
        /// </summary>
        public const int LGCommonTextContext28320 = 2030227844;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80176-Context-284-2-0
        /// 奇袭
        /// </summary>
        public const int LGCommonTextContext28420 = 423126260;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80177-Context-285-2-0
        /// 解围
        /// </summary>
        public const int LGCommonTextContext28520 = 685324572;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80178-Context-286-2-0
        /// 换影
        /// </summary>
        public const int LGCommonTextContext28620 = 879248396;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80179-Context-287-2-0
        /// 暗影接力
        /// </summary>
        public const int LGCommonTextContext28720 = 433655356;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79104-Context-288-2-0
        /// 猎人
        /// </summary>
        public const int LGCommonTextContext28820 = 1273153369;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79122-Context-289-2-0
        /// 野兽控制
        /// </summary>
        public const int LGCommonTextContext28920 = 648001886;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80180-Context-290-2-0
        /// 野性耐力
        /// </summary>
        public const int LGCommonTextContext29020 = 212164668;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80181-Context-291-2-0
        /// 荒野追猎
        /// </summary>
        public const int LGCommonTextContext29120 = 1483076280;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80182-Context-292-2-0
        /// 野外生存
        /// </summary>
        public const int LGCommonTextContext29220 = 1772174284;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80183-Context-293-2-0
        /// 共猎
        /// </summary>
        public const int LGCommonTextContext29320 = 1554801728;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80184-Context-294-2-0
        /// 厚皮
        /// </summary>
        public const int LGCommonTextContext29420 = 87014484;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80185-Context-295-2-0
        /// 野性本能
        /// </summary>
        public const int LGCommonTextContext29520 = 910707560;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80186-Context-296-2-0
        /// 战兽伙伴
        /// </summary>
        public const int LGCommonTextContext29620 = 707544324;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80187-Context-297-2-0
        /// 驯养
        /// </summary>
        public const int LGCommonTextContext29720 = 1532012608;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80188-Context-298-2-0
        /// 利爪
        /// </summary>
        public const int LGCommonTextContext29820 = 43020108;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80189-Context-299-2-0
        /// 舔舐伤口
        /// </summary>
        public const int LGCommonTextContext29920 = 49706728;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80190-Context-300-2-0
        /// 护主
        /// </summary>
        public const int LGCommonTextContext30020 = 671931555;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80191-Context-301-2-0
        /// 忠诚
        /// </summary>
        public const int LGCommonTextContext30120 = 1451511387;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80192-Context-302-2-0
        /// 默契
        /// </summary>
        public const int LGCommonTextContext30220 = 2085321783;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80193-Context-303-2-0
        /// 不离不弃
        /// </summary>
        public const int LGCommonTextContext30320 = 1910629639;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80194-Context-304-2-0
        /// 兽王怒号
        /// </summary>
        public const int LGCommonTextContext30420 = 371366667;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79123-Context-305-2-0
        /// 射击
        /// </summary>
        public const int LGCommonTextContext30520 = 2085665530;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80195-Context-306-2-0
        /// 鹰眼
        /// </summary>
        public const int LGCommonTextContext30620 = 675729926;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80196-Context-307-2-0
        /// 稳弦
        /// </summary>
        public const int LGCommonTextContext30720 = 1310501516;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80197-Context-308-2-0
        /// 节矢
        /// </summary>
        public const int LGCommonTextContext30820 = 1030944830;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80198-Context-309-2-0
        /// 致命瞄准
        /// </summary>
        public const int LGCommonTextContext30920 = 1827406936;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80199-Context-310-2-0
        /// 静步
        /// </summary>
        public const int LGCommonTextContext31020 = 141397437;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80200-Context-311-2-0
        /// 穿甲箭
        /// </summary>
        public const int LGCommonTextContext31120 = 2072087885;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80201-Context-312-2-0
        /// 猎物标记
        /// </summary>
        public const int LGCommonTextContext31220 = 1265222579;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80202-Context-313-2-0
        /// 锁定
        /// </summary>
        public const int LGCommonTextContext31320 = 184160837;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80203-Context-314-2-0
        /// 瞄准要害
        /// </summary>
        public const int LGCommonTextContext31420 = 1960396087;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80205-Context-316-2-0
        /// 报靶
        /// </summary>
        public const int LGCommonTextContext31620 = 1025204579;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80206-Context-317-2-0
        /// 集火
        /// </summary>
        public const int LGCommonTextContext31720 = 1784708493;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80207-Context-318-2-0
        /// 致命一矢
        /// </summary>
        public const int LGCommonTextContext31820 = 1595352159;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80209-Context-320-2-0
        /// 百步穿杨
        /// </summary>
        public const int LGCommonTextContext32020 = 417433782;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-79124-Context-321-2-0
        /// 生存
        /// </summary>
        public const int LGCommonTextContext32120 = 1852968781;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80210-Context-322-2-0
        /// 倒刺箭
        /// </summary>
        public const int LGCommonTextContext32220 = 1109357214;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80211-Context-323-2-0
        /// 轻装
        /// </summary>
        public const int LGCommonTextContext32320 = 837430410;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80212-Context-324-2-0
        /// 警戒
        /// </summary>
        public const int LGCommonTextContext32420 = 1969027174;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80213-Context-325-2-0
        /// 绊足
        /// </summary>
        public const int LGCommonTextContext32520 = 373306106;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80214-Context-326-2-0
        /// 撤步
        /// </summary>
        public const int LGCommonTextContext32620 = 305452758;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80215-Context-327-2-0
        /// 散射
        /// </summary>
        public const int LGCommonTextContext32720 = 1215553194;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80216-Context-328-2-0
        /// 冰霜陷阱
        /// </summary>
        public const int LGCommonTextContext32820 = 2081349630;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80217-Context-329-2-0
        /// 深寒
        /// </summary>
        public const int LGCommonTextContext32920 = 1622868282;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80218-Context-330-2-0
        /// 穿林
        /// </summary>
        public const int LGCommonTextContext33020 = 1395991309;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80219-Context-331-2-0
        /// 猎网
        /// </summary>
        public const int LGCommonTextContext33120 = 1842127437;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80220-Context-332-2-0
        /// 爆炸陷阱
        /// </summary>
        public const int LGCommonTextContext33220 = 1893769448;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80221-Context-333-2-0
        /// 火药
        /// </summary>
        public const int LGCommonTextContext33320 = 781201800;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80222-Context-334-2-0
        /// 哨兵
        /// </summary>
        public const int LGCommonTextContext33420 = 1841171804;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80223-Context-335-2-0
        /// 预设
        /// </summary>
        public const int LGCommonTextContext33520 = 1439527804;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80224-Context-336-2-0
        /// 封锁线
        /// </summary>
        public const int LGCommonTextContext33620 = 2145768008;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70002-Context-337-2-0
        /// 木材
        /// </summary>
        public const int LGCommonTextContext33720 = 1901745240;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70008-Context-338-2-0
        /// 钻石
        /// </summary>
        public const int LGCommonTextContext33820 = 1042329783;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80300-Context-339-2-0
        /// 村长
        /// </summary>
        public const int LGCommonTextContext33920 = 606145616;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80301-Context-340-2-0
        /// 村长带队，选择同行英雄
        /// </summary>
        public const int LGCommonTextContext34020 = 1478582715;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80302-Context-341-2-0
        /// 出征 {0}/{1}
        /// </summary>
        public const int LGCommonTextContext34120 = 827066981;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80303-Context-342-2-0
        /// 已复活 {0} 名队员
        /// </summary>
        public const int LGCommonTextContext34220 = 348260695;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-80304-Context-343-2-0
        /// 当前没有可复活的队员
        /// </summary>
        public const int LGCommonTextContext34320 = 138661077;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85001-Context-344-2-0
        /// 嘲讽
        /// </summary>
        public const int LGCommonTextContext34420 = 100312027;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85003-Context-346-2-0
        /// 冲锋
        /// </summary>
        public const int LGCommonTextContext34620 = 1107120191;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85004-Context-347-2-0
        /// 坚韧
        /// </summary>
        public const int LGCommonTextContext34720 = 1575243669;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85005-Context-348-2-0
        /// 破甲攻击
        /// </summary>
        public const int LGCommonTextContext34820 = 142237755;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85006-Context-349-2-0
        /// 横扫千军
        /// </summary>
        public const int LGCommonTextContext34920 = 1865857781;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85007-Context-350-2-0
        /// 挑战怒吼
        /// </summary>
        public const int LGCommonTextContext35020 = 1460812712;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85008-Context-351-2-0
        /// 挑衅
        /// </summary>
        public const int LGCommonTextContext35120 = 1965677366;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85009-Context-352-2-0
        /// 复仇
        /// </summary>
        public const int LGCommonTextContext35220 = 799194268;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85010-Context-353-2-0
        /// 破釜沉舟
        /// </summary>
        public const int LGCommonTextContext35320 = 1497111005;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85011-Context-354-2-0
        /// 强化嘲讽
        /// </summary>
        public const int LGCommonTextContext35420 = 1122223599;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85013-Context-356-2-0
        /// 血性狂暴
        /// </summary>
        public const int LGCommonTextContext35620 = 331425135;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85014-Context-357-2-0
        /// 挫志怒吼
        /// </summary>
        public const int LGCommonTextContext35720 = 2079435509;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85015-Context-358-2-0
        /// 强化盾墙
        /// </summary>
        public const int LGCommonTextContext35820 = 1128422647;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85016-Context-359-2-0
        /// 雷霆一击
        /// </summary>
        public const int LGCommonTextContext35920 = 1281193881;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85018-Context-361-2-0
        /// 震荡猛击
        /// </summary>
        public const int LGCommonTextContext36120 = 979662336;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85019-Context-362-2-0
        /// 顺劈斩
        /// </summary>
        public const int LGCommonTextContext36220 = 1894678018;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85020-Context-363-2-0
        /// 盾牌猛击
        /// </summary>
        public const int LGCommonTextContext36320 = 1209602193;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85000-Context-364-2-0
        /// 战士 · 防护
        /// </summary>
        public const int LGCommonTextContext36420 = 2109964250;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85021-Context-365-2-0
        /// 已用 {0} / {1}    剩余 {2}
        /// </summary>
        public const int LGCommonTextContext36520 = 1561233952;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85022-Context-366-2-0
        /// 推荐加点
        /// </summary>
        public const int LGCommonTextContext36620 = 478586336;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85023-Context-367-2-0
        /// 退回
        /// </summary>
        public const int LGCommonTextContext36720 = 781718524;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85024-Context-368-2-0
        /// 手
        /// </summary>
        public const int LGCommonTextContext36820 = 1138431388;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85025-Context-369-2-0
        /// 建议学习 · {0}
        /// </summary>
        public const int LGCommonTextContext36920 = 647904104;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85026-Context-370-2-0
        /// 本级天赋已分配
        /// </summary>
        public const int LGCommonTextContext37020 = 76067163;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85027-Context-371-2-0
        /// 推荐 · 守村群拉
        /// </summary>
        public const int LGCommonTextContext37120 = 437848339;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-85028-Context-372-2-0
        /// 升至 {0} 级 · 点击学习「{1}」
        /// </summary>
        public const int LGCommonTextContext37220 = 1953465191;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86000-Context-373-2-0
        /// 盗贼 · 战斗
        /// </summary>
        public const int LGCommonTextContext37320 = 99163273;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86001-Context-374-2-0
        /// 邪恶攻击
        /// </summary>
        public const int LGCommonTextContext37420 = 22522791;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86002-Context-375-2-0
        /// 精确
        /// </summary>
        public const int LGCommonTextContext37520 = 1964692565;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86003-Context-376-2-0
        /// 双持专精
        /// </summary>
        public const int LGCommonTextContext37620 = 495336119;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86004-Context-377-2-0
        /// 脚踢
        /// </summary>
        public const int LGCommonTextContext37720 = 919233977;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86005-Context-378-2-0
        /// 剔骨
        /// </summary>
        public const int LGCommonTextContext37820 = 913954671;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86006-Context-379-2-0
        /// 切割
        /// </summary>
        public const int LGCommonTextContext37920 = 1738976013;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86007-Context-380-2-0
        /// 强化邪恶攻击
        /// </summary>
        public const int LGCommonTextContext38020 = 1066395406;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86008-Context-381-2-0
        /// 强化脚踢
        /// </summary>
        public const int LGCommonTextContext38120 = 1429365608;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86009-Context-382-2-0
        /// 恶意
        /// </summary>
        public const int LGCommonTextContext38220 = 335372718;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86010-Context-383-2-0
        /// 强化剔骨
        /// </summary>
        public const int LGCommonTextContext38320 = 1458240059;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86011-Context-384-2-0
        /// 强化切割
        /// </summary>
        public const int LGCommonTextContext38420 = 1002731117;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86012-Context-385-2-0
        /// 疾跑
        /// </summary>
        public const int LGCommonTextContext38520 = 920493563;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86013-Context-386-2-0
        /// 致命偷袭
        /// </summary>
        public const int LGCommonTextContext38620 = 1553134705;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86015-Context-388-2-0
        /// 无情
        /// </summary>
        public const int LGCommonTextContext38820 = 952014677;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86017-Context-390-2-0
        /// 封印命运
        /// </summary>
        public const int LGCommonTextContext39020 = 529036446;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86018-Context-391-2-0
        /// 无情打击
        /// </summary>
        public const int LGCommonTextContext39120 = 707141272;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86019-Context-392-2-0
        /// 迅捷反应
        /// </summary>
        public const int LGCommonTextContext39220 = 968800858;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-86020-Context-393-2-0
        /// 冲动
        /// </summary>
        public const int LGCommonTextContext39320 = 34959449;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87000-Context-394-2-0
        /// 牧师 · 神圣
        /// </summary>
        public const int LGCommonTextContext39420 = 1627868023;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87001-Context-395-2-0
        /// 快速治疗
        /// </summary>
        public const int LGCommonTextContext39520 = 1388206051;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87002-Context-396-2-0
        /// 恢复
        /// </summary>
        public const int LGCommonTextContext39620 = 2079505335;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87003-Context-397-2-0
        /// 神圣专精
        /// </summary>
        public const int LGCommonTextContext39720 = 1458404795;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87004-Context-398-2-0
        /// 真言术盾
        /// </summary>
        public const int LGCommonTextContext39820 = 1597813647;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87005-Context-399-2-0
        /// 治疗链
        /// </summary>
        public const int LGCommonTextContext39920 = 1610586451;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87006-Context-400-2-0
        /// 冥想
        /// </summary>
        public const int LGCommonTextContext40020 = 466927421;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87007-Context-401-2-0
        /// 强化快疗
        /// </summary>
        public const int LGCommonTextContext40120 = 1263170645;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87008-Context-402-2-0
        /// 强化护盾
        /// </summary>
        public const int LGCommonTextContext40220 = 1073316461;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87009-Context-403-2-0
        /// 绝望祷言
        /// </summary>
        public const int LGCommonTextContext40320 = 61371437;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87011-Context-405-2-0
        /// 精神指引
        /// </summary>
        public const int LGCommonTextContext40520 = 1136892926;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87012-Context-406-2-0
        /// 驱散魔法
        /// </summary>
        public const int LGCommonTextContext40620 = 1615392010;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87014-Context-408-2-0
        /// 治疗祷言
        /// </summary>
        public const int LGCommonTextContext40820 = 1136398550;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87015-Context-409-2-0
        /// 心灵专注
        /// </summary>
        public const int LGCommonTextContext40920 = 2074610382;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87017-Context-411-2-0
        /// 危急救护
        /// </summary>
        public const int LGCommonTextContext41120 = 1631712405;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87018-Context-412-2-0
        /// 神圣节制
        /// </summary>
        public const int LGCommonTextContext41220 = 1180033773;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-87019-Context-413-2-0
        /// 苦修
        /// </summary>
        public const int LGCommonTextContext41320 = 312400649;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88000-Context-415-2-0
        /// 战士 · 武器
        /// </summary>
        public const int LGCommonTextContext41520 = 996302234;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-920016-Context-416-2-0
        /// 生机
        /// </summary>
        public const int LGCommonTextContext41620 = 1022195301;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-920017-Context-417-2-0
        /// 稳固
        /// </summary>
        public const int LGCommonTextContext41720 = 917070393;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-920018-Context-418-2-0
        /// 精修
        /// </summary>
        public const int LGCommonTextContext41820 = 627598421;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-920019-Context-419-2-0
        /// 洞察
        /// </summary>
        public const int LGCommonTextContext41920 = 45953721;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-920020-Context-420-2-0
        /// 决意
        /// </summary>
        public const int LGCommonTextContext42020 = 1775928829;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88001-Context-421-2-0
        /// 战士 · 狂怒
        /// </summary>
        public const int LGCommonTextContext42120 = 34586018;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88003-Context-427-2-0
        /// 盗贼 · 刺杀
        /// </summary>
        public const int LGCommonTextContext42720 = 88557570;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88005-Context-433-2-0
        /// 盗贼 · 敏锐
        /// </summary>
        public const int LGCommonTextContext43320 = 499579437;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88007-Context-439-2-0
        /// 牧师 · 戒律
        /// </summary>
        public const int LGCommonTextContext43920 = 85689901;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88008-Context-445-2-0
        /// 牧师 · 暗影
        /// </summary>
        public const int LGCommonTextContext44520 = 1805748399;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88009-Context-451-2-0
        /// 法师 · 冰霜
        /// </summary>
        public const int LGCommonTextContext45120 = 1770988017;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88010-Context-457-2-0
        /// 法师 · 火焰
        /// </summary>
        public const int LGCommonTextContext45720 = 798831557;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88011-Context-463-2-0
        /// 法师 · 奥术
        /// </summary>
        public const int LGCommonTextContext46320 = 1207248849;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88012-Context-469-2-0
        /// 猎人 · 野兽控制
        /// </summary>
        public const int LGCommonTextContext46920 = 665484446;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88013-Context-475-2-0
        /// 猎人 · 射击
        /// </summary>
        public const int LGCommonTextContext47520 = 619679096;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88014-Context-481-2-0
        /// 猎人 · 生存
        /// </summary>
        public const int LGCommonTextContext48120 = 589403482;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88015-Context-487-2-0
        /// 萨满 · 元素
        /// </summary>
        public const int LGCommonTextContext48720 = 695726427;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928001-Context-488-2-0
        /// 闪电过载
        /// </summary>
        public const int LGCommonTextContext48820 = 482705050;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928002-Context-489-2-0
        /// 元素集中
        /// </summary>
        public const int LGCommonTextContext48920 = 124479016;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928003-Context-490-2-0
        /// 闪电掌握
        /// </summary>
        public const int LGCommonTextContext49020 = 1720004485;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928005-Context-492-2-0
        /// 元素防护
        /// </summary>
        public const int LGCommonTextContext49220 = 505323585;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928006-Context-493-2-0
        /// 回响
        /// </summary>
        public const int LGCommonTextContext49320 = 1887325071;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928007-Context-494-2-0
        /// 雷霆轰击
        /// </summary>
        public const int LGCommonTextContext49420 = 288308653;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928008-Context-495-2-0
        /// 雷霆之怒
        /// </summary>
        public const int LGCommonTextContext49520 = 108877895;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928009-Context-496-2-0
        /// 元素精准
        /// </summary>
        public const int LGCommonTextContext49620 = 1319726529;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928010-Context-497-2-0
        /// 风暴之眼
        /// </summary>
        public const int LGCommonTextContext49720 = 1239001368;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928011-Context-498-2-0
        /// 熔火弹
        /// </summary>
        public const int LGCommonTextContext49820 = 1812518518;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928012-Context-499-2-0
        /// 灼热
        /// </summary>
        public const int LGCommonTextContext49920 = 261204620;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928013-Context-500-2-0
        /// 元素浩劫
        /// </summary>
        public const int LGCommonTextContext50020 = 1011218826;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928015-Context-502-2-0
        /// 熔岩之雨
        /// </summary>
        public const int LGCommonTextContext50220 = 1879356930;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88016-Context-508-2-0
        /// 萨满 · 增强
        /// </summary>
        public const int LGCommonTextContext50820 = 1914221752;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928101-Context-509-2-0
        /// 风怒武器
        /// </summary>
        public const int LGCommonTextContext50920 = 221017077;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928102-Context-510-2-0
        /// 盾牌掌握
        /// </summary>
        public const int LGCommonTextContext51020 = 1210119750;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928103-Context-511-2-0
        /// 雷霆重击
        /// </summary>
        public const int LGCommonTextContext51120 = 2143492578;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928104-Context-512-2-0
        /// 强化武器
        /// </summary>
        public const int LGCommonTextContext51220 = 393588834;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928106-Context-514-2-0
        /// 乱舞
        /// </summary>
        public const int LGCommonTextContext51420 = 387825958;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928107-Context-515-2-0
        /// 神力横扫
        /// </summary>
        public const int LGCommonTextContext51520 = 1210586538;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928108-Context-516-2-0
        /// 风怒
        /// </summary>
        public const int LGCommonTextContext51620 = 601358378;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928110-Context-518-2-0
        /// 守护
        /// </summary>
        public const int LGCommonTextContext51820 = 882240585;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928112-Context-520-2-0
        /// 风暴步伐
        /// </summary>
        public const int LGCommonTextContext52020 = 2089081604;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928113-Context-521-2-0
        /// 武器掌握
        /// </summary>
        public const int LGCommonTextContext52120 = 2080917768;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928114-Context-522-2-0
        /// 元素武器
        /// </summary>
        public const int LGCommonTextContext52220 = 1584569052;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928115-Context-523-2-0
        /// 终结重击
        /// </summary>
        public const int LGCommonTextContext52320 = 175821840;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88017-Context-529-2-0
        /// 萨满 · 恢复
        /// </summary>
        public const int LGCommonTextContext52920 = 827021214;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928201-Context-530-2-0
        /// 潮汐回响
        /// </summary>
        public const int LGCommonTextContext53020 = 1951995116;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928202-Context-531-2-0
        /// 先祖治疗
        /// </summary>
        public const int LGCommonTextContext53120 = 1290746450;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928203-Context-532-2-0
        /// 治疗专注
        /// </summary>
        public const int LGCommonTextContext53220 = 1409618332;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928204-Context-533-2-0
        /// 图腾掌握
        /// </summary>
        public const int LGCommonTextContext53320 = 1698496710;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928205-Context-534-2-0
        /// 法力之泉
        /// </summary>
        public const int LGCommonTextContext53420 = 1508258836;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928206-Context-535-2-0
        /// 潮汐掌握
        /// </summary>
        public const int LGCommonTextContext53520 = 831206234;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928208-Context-537-2-0
        /// 滋养
        /// </summary>
        public const int LGCommonTextContext53720 = 2063550550;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928209-Context-538-2-0
        /// 先祖坚韧
        /// </summary>
        public const int LGCommonTextContext53820 = 541406044;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928210-Context-539-2-0
        /// 治疗之道
        /// </summary>
        public const int LGCommonTextContext53920 = 1201772729;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928213-Context-542-2-0
        /// 法力之潮
        /// </summary>
        public const int LGCommonTextContext54220 = 643795670;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-928214-Context-543-2-0
        /// 清泉涌动
        /// </summary>
        public const int LGCommonTextContext54320 = 1678337568;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88018-Context-550-2-0
        /// 圣骑士 · 神圣
        /// </summary>
        public const int LGCommonTextContext55020 = 402769375;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929001-Context-551-2-0
        /// 圣光灌注
        /// </summary>
        public const int LGCommonTextContext55120 = 1513402918;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929002-Context-552-2-0
        /// 精神集中
        /// </summary>
        public const int LGCommonTextContext55220 = 1000451986;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929003-Context-553-2-0
        /// 神圣之力
        /// </summary>
        public const int LGCommonTextContext55320 = 1685288630;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929004-Context-554-2-0
        /// 治愈之光
        /// </summary>
        public const int LGCommonTextContext55420 = 804427378;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929005-Context-555-2-0
        /// 启发
        /// </summary>
        public const int LGCommonTextContext55520 = 718460254;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929006-Context-556-2-0
        /// 圣光专注
        /// </summary>
        public const int LGCommonTextContext55620 = 1979983474;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929008-Context-558-2-0
        /// 坚定信仰
        /// </summary>
        public const int LGCommonTextContext55820 = 937090514;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929009-Context-559-2-0
        /// 圣光之赐
        /// </summary>
        public const int LGCommonTextContext55920 = 1151128230;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929010-Context-560-2-0
        /// 神恩
        /// </summary>
        public const int LGCommonTextContext56020 = 1825299156;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929012-Context-562-2-0
        /// 纯净圣印
        /// </summary>
        public const int LGCommonTextContext56220 = 57429184;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929013-Context-563-2-0
        /// 神圣之光
        /// </summary>
        public const int LGCommonTextContext56320 = 239862508;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929014-Context-564-2-0
        /// 圣佑
        /// </summary>
        public const int LGCommonTextContext56420 = 1940080148;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88019-Context-571-2-0
        /// 圣骑士 · 防护
        /// </summary>
        public const int LGCommonTextContext57120 = 1219410925;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929101-Context-572-2-0
        /// 神圣之盾
        /// </summary>
        public const int LGCommonTextContext57220 = 9142406;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929104-Context-575-2-0
        /// 守护者
        /// </summary>
        public const int LGCommonTextContext57520 = 167716848;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929106-Context-577-2-0
        /// 抵御
        /// </summary>
        public const int LGCommonTextContext57720 = 570118384;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929107-Context-578-2-0
        /// 盾缘反击
        /// </summary>
        public const int LGCommonTextContext57820 = 1887700722;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929109-Context-580-2-0
        /// 防御专精
        /// </summary>
        public const int LGCommonTextContext58020 = 240365355;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929110-Context-581-2-0
        /// 正义之怒
        /// </summary>
        public const int LGCommonTextContext58120 = 1605762710;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929112-Context-583-2-0
        /// 清算
        /// </summary>
        public const int LGCommonTextContext58320 = 643191474;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929113-Context-584-2-0
        /// 圣盾
        /// </summary>
        public const int LGCommonTextContext58420 = 193272320;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929114-Context-585-2-0
        /// 强化格挡
        /// </summary>
        public const int LGCommonTextContext58520 = 931616654;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-88020-Context-592-2-0
        /// 圣骑士 · 惩戒
        /// </summary>
        public const int LGCommonTextContext59220 = 1910560010;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929201-Context-593-2-0
        /// 命令圣印
        /// </summary>
        public const int LGCommonTextContext59320 = 1590690122;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929202-Context-594-2-0
        /// 偏斜
        /// </summary>
        public const int LGCommonTextContext59420 = 1903811026;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929203-Context-595-2-0
        /// 定罪
        /// </summary>
        public const int LGCommonTextContext59520 = 953976438;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929204-Context-596-2-0
        /// 正义追击
        /// </summary>
        public const int LGCommonTextContext59620 = 1640269606;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929205-Context-597-2-0
        /// 辩护
        /// </summary>
        public const int LGCommonTextContext59720 = 763221042;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929206-Context-598-2-0
        /// 双手之力
        /// </summary>
        public const int LGCommonTextContext59820 = 53386554;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929207-Context-599-2-0
        /// 惩戒突刺
        /// </summary>
        public const int LGCommonTextContext59920 = 147415766;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929208-Context-600-2-0
        /// 神圣之怒
        /// </summary>
        public const int LGCommonTextContext60020 = 969597420;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929210-Context-602-2-0
        /// 圣洁光环
        /// </summary>
        public const int LGCommonTextContext60220 = 1735435423;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929212-Context-604-2-0
        /// 审判
        /// </summary>
        public const int LGCommonTextContext60420 = 115597647;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929214-Context-606-2-0
        /// 复仇之怒
        /// </summary>
        public const int LGCommonTextContext60620 = 1296387327;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929221-Context-613-2-0
        /// 小镇库存
        /// </summary>
        public const int LGCommonTextContext61320 = 626016821;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929222-Context-614-2-0
        /// 查看库存，准备季末防守
        /// </summary>
        public const int LGCommonTextContext61420 = 1429674325;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929223-Context-615-2-0
        /// 查看
        /// </summary>
        public const int LGCommonTextContext61520 = 1864005897;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929224-Context-616-2-0
        /// 旅店食物
        /// </summary>
        public const int LGCommonTextContext61620 = 181485057;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929225-Context-617-2-0
        /// 医院药品
        /// </summary>
        public const int LGCommonTextContext61720 = 225920797;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929226-Context-618-2-0
        /// 物品
        /// </summary>
        public const int LGCommonTextContext61820 = 1530550813;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929227-Context-619-2-0
        /// 存放位置
        /// </summary>
        public const int LGCommonTextContext61920 = 601661465;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929228-Context-620-2-0
        /// 数量
        /// </summary>
        public const int LGCommonTextContext62020 = 1056538060;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929229-Context-621-2-0
        /// 食物和药品合计仅含旅店、医院库存
        /// </summary>
        public const int LGCommonTextContext62120 = 820544648;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929230-Context-622-2-0
        /// 距季末首领来袭还有 {0} 天
        /// </summary>
        public const int LGCommonTextContext62220 = 644595703;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929231-Context-623-2-0
        /// 今日 18:00 首领来袭
        /// </summary>
        public const int LGCommonTextContext62320 = 413303563;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929232-Context-624-2-0
        /// 今日季末防守
        /// </summary>
        public const int LGCommonTextContext62420 = 1880697791;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929233-Context-625-2-0
        /// 小镇
        /// </summary>
        public const int LGCommonTextContext62520 = 152936571;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929234-Context-626-2-0
        /// 背包
        /// </summary>
        public const int LGCommonTextContext62620 = 1233917535;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929235-Context-627-2-0
        /// 村庄总览
        /// </summary>
        public const int LGCommonTextContext62720 = 290168203;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929236-Context-628-2-0
        /// 总览
        /// </summary>
        public const int LGCommonTextContext62820 = 1462314711;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929237-Context-629-2-0
        /// 英雄
        /// </summary>
        public const int LGCommonTextContext62920 = 839965131;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929238-Context-630-2-0
        /// 库存
        /// </summary>
        public const int LGCommonTextContext63020 = 343573992;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929239-Context-631-2-0
        /// 经营
        /// </summary>
        public const int LGCommonTextContext63120 = 1664289608;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929240-Context-632-2-0
        /// {0} · {1}月{2}日
        /// </summary>
        public const int LGCommonTextContext63220 = 122793821;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929241-Context-633-2-0
        /// 今日 {0:00}:{1:00}
        /// </summary>
        public const int LGCommonTextContext63320 = 1965643677;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929242-Context-634-2-0
        /// 英雄近况
        /// </summary>
        public const int LGCommonTextContext63420 = 1708967865;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929243-Context-635-2-0
        /// 全员存活
        /// </summary>
        public const int LGCommonTextContext63520 = 1420991657;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929244-Context-636-2-0
        /// 阵亡 {0} 人
        /// </summary>
        public const int LGCommonTextContext63620 = 1853518365;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929245-Context-637-2-0
        /// 村庄库存
        /// </summary>
        public const int LGCommonTextContext63720 = 320732477;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929246-Context-638-2-0
        /// 查看明细
        /// </summary>
        public const int LGCommonTextContext63820 = 871437169;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929247-Context-639-2-0
        /// 食物
        /// </summary>
        public const int LGCommonTextContext63920 = 579656929;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929248-Context-640-2-0
        /// 药剂
        /// </summary>
        public const int LGCommonTextContext64020 = 1979242764;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929249-Context-641-2-0
        /// 经营情况
        /// </summary>
        public const int LGCommonTextContext64120 = 211294796;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929250-Context-642-2-0
        /// 今日收入 {0} 金币
        /// </summary>
        public const int LGCommonTextContext64220 = 1299582999;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929251-Context-643-2-0
        /// 火堆已点燃
        /// </summary>
        public const int LGCommonTextContext64320 = 862962327;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929252-Context-644-2-0
        /// 火堆未点燃
        /// </summary>
        public const int LGCommonTextContext64420 = 1734812527;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929253-Context-645-2-0
        /// 点燃需要 {0} 块木材
        /// </summary>
        public const int LGCommonTextContext64520 = 1397611423;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929254-Context-646-2-0
        /// 剩余燃料可燃烧 {0} 小时，天亮熄灭
        /// </summary>
        public const int LGCommonTextContext64620 = 819642759;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929255-Context-647-2-0
        /// 火堆已损毁，请先修复
        /// </summary>
        public const int LGCommonTextContext64720 = 646364839;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929256-Context-648-2-0
        /// 待命
        /// </summary>
        public const int LGCommonTextContext64820 = 819770031;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929257-Context-649-2-0
        /// 巡逻中
        /// </summary>
        public const int LGCommonTextContext64920 = 780248239;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929258-Context-650-2-0
        /// 战斗中
        /// </summary>
        public const int LGCommonTextContext65020 = 328154744;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929259-Context-651-2-0
        /// 饱食度 {0}%
        /// </summary>
        public const int LGCommonTextContext65120 = 2120688356;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929260-Context-652-2-0
        /// 生命 {0}%
        /// </summary>
        public const int LGCommonTextContext65220 = 98904817;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929261-Context-653-2-0
        /// 已阵亡
        /// </summary>
        public const int LGCommonTextContext65320 = 752981893;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929262-Context-654-2-0
        /// 治疗中
        /// </summary>
        public const int LGCommonTextContext65420 = 299301701;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929263-Context-655-2-0
        /// 赶来中
        /// </summary>
        public const int LGCommonTextContext65520 = 1520555985;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929264-Context-656-2-0
        /// 复活中
        /// </summary>
        public const int LGCommonTextContext65620 = 531616865;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929265-Context-657-2-0
        /// 用餐中
        /// </summary>
        public const int LGCommonTextContext65720 = 645740381;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929266-Context-658-2-0
        /// 前往用餐
        /// </summary>
        public const int LGCommonTextContext65820 = 920035133;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929267-Context-659-2-0
        /// 伐木中
        /// </summary>
        public const int LGCommonTextContext65920 = 1802365009;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929268-Context-660-2-0
        /// {0} · {1}级{2}
        /// </summary>
        public const int LGCommonTextContext66020 = 1590565356;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929269-Context-661-2-0
        /// 村庄金币 {0}
        /// </summary>
        public const int LGCommonTextContext66120 = 1428939976;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929270-Context-662-2-0
        /// 随身金币 {0}
        /// </summary>
        public const int LGCommonTextContext66220 = 1880557055;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929271-Context-663-2-0
        /// 村长与英雄
        /// </summary>
        public const int LGCommonTextContext66320 = 1613065403;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929272-Context-664-2-0
        /// 共 {0} 人
        /// </summary>
        public const int LGCommonTextContext66420 = 94637647;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929273-Context-665-2-0
        /// 村长背包
        /// </summary>
        public const int LGCommonTextContext66520 = 1703903435;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929274-Context-666-2-0
        /// 暂无物资
        /// </summary>
        public const int LGCommonTextContext66620 = 1141331047;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929275-Context-667-2-0
        /// 今日收支
        /// </summary>
        public const int LGCommonTextContext66720 = 555003179;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929276-Context-668-2-0
        /// 销售收入
        /// </summary>
        public const int LGCommonTextContext66820 = 1950741975;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929277-Context-669-2-0
        /// 采购与工资
        /// </summary>
        public const int LGCommonTextContext66920 = 1237322027;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929278-Context-670-2-0
        /// 净收入
        /// </summary>
        public const int LGCommonTextContext67020 = 1671759936;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929279-Context-671-2-0
        /// 店铺经营
        /// </summary>
        public const int LGCommonTextContext67120 = 487971752;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929280-Context-672-2-0
        /// 村庄设施
        /// </summary>
        public const int LGCommonTextContext67220 = 238519205;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929281-Context-673-2-0
        /// 营业中
        /// </summary>
        public const int LGCommonTextContext67320 = 178813549;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929282-Context-674-2-0
        /// 休息中
        /// </summary>
        public const int LGCommonTextContext67420 = 390641153;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929283-Context-675-2-0
        /// 待修复
        /// </summary>
        public const int LGCommonTextContext67520 = 1811908849;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929284-Context-676-2-0
        /// 修复中
        /// </summary>
        public const int LGCommonTextContext67620 = 1497327989;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929285-Context-677-2-0
        /// 可使用
        /// </summary>
        public const int LGCommonTextContext67720 = 958826797;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929286-Context-678-2-0
        /// {0}生产中
        /// </summary>
        public const int LGCommonTextContext67820 = 618031321;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929287-Context-679-2-0
        /// 缺少{0}
        /// </summary>
        public const int LGCommonTextContext67920 = 421485257;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929288-Context-680-2-0
        /// 今日售出 {0} 份
        /// </summary>
        public const int LGCommonTextContext68020 = 1156076540;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929289-Context-681-2-0
        /// 收入 {0} 金币
        /// </summary>
        public const int LGCommonTextContext68120 = 1870123444;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929290-Context-682-2-0
        /// 剩余 {0} 秒
        /// </summary>
        public const int LGCommonTextContext68220 = 1490016159;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929291-Context-683-2-0
        /// 库存 {0}
        /// </summary>
        public const int LGCommonTextContext68320 = 1680399695;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929292-Context-684-2-0
        /// 尚未解锁店铺
        /// </summary>
        public const int LGCommonTextContext68420 = 1255017807;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929293-Context-685-2-0
        /// 全天营业
        /// </summary>
        public const int LGCommonTextContext68520 = 1463766119;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929294-Context-686-2-0
        /// 夜间休息
        /// </summary>
        public const int LGCommonTextContext68620 = 256472655;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929295-Context-687-2-0
        /// {0} 种物资
        /// </summary>
        public const int LGCommonTextContext68720 = 1812937247;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929296-Context-688-2-0
        /// 可雇佣英雄
        /// </summary>
        public const int LGCommonTextContext68820 = 1766816047;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929297-Context-689-2-0
        /// 接待中
        /// </summary>
        public const int LGCommonTextContext68920 = 1240403911;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929298-Context-690-2-0
        /// 已解锁 {0} 处
        /// </summary>
        public const int LGCommonTextContext69020 = 479808832;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929299-Context-691-2-0
        /// 外出中
        /// </summary>
        public const int LGCommonTextContext69120 = 316268092;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929301-Context-693-2-0
        /// 可售 {0} 份
        /// </summary>
        public const int LGCommonTextContext69320 = 986162832;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929302-Context-694-2-0
        /// 今日售出 {0} 份　收入 {1} 金币
        /// </summary>
        public const int LGCommonTextContext69420 = 1165688816;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929303-Context-695-2-0
        /// 个
        /// </summary>
        public const int LGCommonTextContext69520 = 372597332;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929304-Context-696-2-0
        /// 销售、采购与工资按游戏日统计，不含任务和战斗奖励。
        /// </summary>
        public const int LGCommonTextContext69620 = 1154445860;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929305-Context-697-2-0
        /// 缺货
        /// </summary>
        public const int LGCommonTextContext69720 = 1705153600;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929306-Context-698-2-0
        /// 全员在村
        /// </summary>
        public const int LGCommonTextContext69820 = 192795888;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929307-Context-699-2-0
        /// 未出战
        /// </summary>
        public const int LGCommonTextContext69920 = 278235036;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929308-Context-700-2-0
        /// 点火需 {0} 块木材
        /// </summary>
        public const int LGCommonTextContext70020 = 250601956;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929309-Context-701-2-0
        /// 工资申请中
        /// </summary>
        public const int LGCommonTextContext70120 = 154036108;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929310-Context-702-2-0
        /// 可供英雄购买
        /// </summary>
        public const int LGCommonTextContext70220 = 409138075;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929311-Context-703-2-0
        /// 等待治疗
        /// </summary>
        public const int LGCommonTextContext70320 = 1018293611;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929312-Context-704-2-0
        /// 可营业
        /// </summary>
        public const int LGCommonTextContext70420 = 1061825499;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929313-Context-705-2-0
        /// 救援中
        /// </summary>
        public const int LGCommonTextContext70520 = 1140215795;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78202-Context-706-2-0
        /// 传动锯轴
        /// </summary>
        public const int LGCommonTextContext70620 = 1752551662;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78203-Context-707-2-0
        /// 精钢锯片
        /// </summary>
        public const int LGCommonTextContext70720 = 1805256662;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78204-Context-708-2-0
        /// 军用风箱
        /// </summary>
        public const int LGCommonTextContext70820 = 1638817090;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78205-Context-709-2-0
        /// 精密飞梭
        /// </summary>
        public const int LGCommonTextContext70920 = 473778610;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78206-Context-710-2-0
        /// 织机机芯
        /// </summary>
        public const int LGCommonTextContext71020 = 191343597;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78207-Context-711-2-0
        /// 升降绞盘
        /// </summary>
        public const int LGCommonTextContext71120 = 1668851849;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78208-Context-712-2-0
        /// 宝石切割轮
        /// </summary>
        public const int LGCommonTextContext71220 = 1985132153;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78209-Context-713-2-0
        /// 金库锁芯
        /// </summary>
        public const int LGCommonTextContext71320 = 559411773;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78211-Context-714-2-0
        /// 商铺门闩
        /// </summary>
        public const int LGCommonTextContext71420 = 761454321;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78212-Context-715-2-0
        /// 医用支架
        /// </summary>
        public const int LGCommonTextContext71520 = 785564279;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78213-Context-716-2-0
        /// 安魂石
        /// </summary>
        public const int LGCommonTextContext71620 = 1281381737;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78214-Context-717-2-0
        /// 旅店炉架
        /// </summary>
        public const int LGCommonTextContext71720 = 595834427;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78215-Context-718-2-0
        /// 狮鹫哨架
        /// </summary>
        public const int LGCommonTextContext71820 = 322812441;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78217-Context-720-2-0
        /// 还缺{0}
        /// </summary>
        public const int LGCommonTextContext72020 = 858884540;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78218-Context-721-2-0
        /// 前往拾取
        /// </summary>
        public const int LGCommonTextContext72120 = 782152390;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78219-Context-722-2-0
        /// 继续追击
        /// </summary>
        public const int LGCommonTextContext72220 = 1635116012;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78220-Context-723-2-0
        /// 已入库    {0}
        /// </summary>
        public const int LGCommonTextContext72320 = 554431911;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78221-Context-724-2-0
        /// 靠近拾取{0}
        /// </summary>
        public const int LGCommonTextContext72420 = 1555704133;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78222-Context-725-2-0
        /// 已拾取{0}
        /// </summary>
        public const int LGCommonTextContext72520 = 1610507319;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78223-Context-726-2-0
        /// {0}需要    {1}
        /// </summary>
        public const int LGCommonTextContext72620 = 1433898009;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78224-Context-727-2-0
        /// 第{0}关 {1}
        /// </summary>
        public const int LGCommonTextContext72720 = 1765627847;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929314-Context-728-2-0
        /// 战力 {0} / {1}
        /// </summary>
        public const int LGCommonTextContext72820 = 1975098239;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929315-Context-729-2-0
        /// 日薪 {0} 金币
        /// </summary>
        public const int LGCommonTextContext72920 = 1825726371;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-929316-Context-730-2-0
        /// 村长，请给我发放 {0} 金币的工资。
        /// </summary>
        public const int LGCommonTextContext73020 = 1973948404;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-78210-Context-731-2-0
        /// 未加工宝石
        /// </summary>
        public const int LGCommonTextContext73120 = 191110447;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930100-Context-732-2-0
        /// 商品
        /// </summary>
        public const int LGCommonTextContext73220 = 2118225929;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930101-Context-733-2-0
        /// 打造
        /// </summary>
        public const int LGCommonTextContext73320 = 464912329;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930102-Context-734-2-0
        /// 订单
        /// </summary>
        public const int LGCommonTextContext73420 = 1603570021;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930103-Context-735-2-0
        /// 升级
        /// </summary>
        public const int LGCommonTextContext73520 = 438398821;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930104-Context-736-2-0
        /// {0}  {1}     金币  {2}
        /// </summary>
        public const int LGCommonTextContext73620 = 49379145;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930105-Context-737-2-0
        /// 商品图册
        /// </summary>
        public const int LGCommonTextContext73720 = 1884938921;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930106-Context-738-2-0
        /// 参考价
        /// </summary>
        public const int LGCommonTextContext73820 = 351071181;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930108-Context-740-2-0
        /// {0} 金币
        /// </summary>
        public const int LGCommonTextContext74020 = 682995632;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930109-Context-741-2-0
        /// {0} 级工坊
        /// </summary>
        public const int LGCommonTextContext74120 = 1061617568;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930110-Context-742-2-0
        /// 备料
        /// </summary>
        public const int LGCommonTextContext74220 = 213365511;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930111-Context-743-2-0
        /// 查看配方
        /// </summary>
        public const int LGCommonTextContext74320 = 306891479;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930112-Context-744-2-0
        /// 材料来源
        /// </summary>
        public const int LGCommonTextContext74420 = 50908695;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930113-Context-745-2-0
        /// 查看商品
        /// </summary>
        public const int LGCommonTextContext74520 = 1703999271;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930114-Context-746-2-0
        /// 打造预览
        /// </summary>
        public const int LGCommonTextContext74620 = 987460151;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930115-Context-747-2-0
        /// {0}用量
        /// </summary>
        public const int LGCommonTextContext74720 = 1994556103;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930116-Context-748-2-0
        /// 材料充足
        /// </summary>
        public const int LGCommonTextContext74820 = 729678503;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930117-Context-749-2-0
        /// 缺 {0} 份
        /// </summary>
        public const int LGCommonTextContext74920 = 1964691783;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930118-Context-750-2-0
        /// 缺 {0} 金币
        /// </summary>
        public const int LGCommonTextContext75020 = 759783640;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930119-Context-751-2-0
        /// 仅供预览，暂不出售
        /// </summary>
        public const int LGCommonTextContext75120 = 1093396244;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930120-Context-752-2-0
        /// 打造尚未开放
        /// </summary>
        public const int LGCommonTextContext75220 = 1173055193;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930121-Context-753-2-0
        /// {0} × {1}    加工费 {2} 金币
        /// </summary>
        public const int LGCommonTextContext75320 = 1503776413;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930122-Context-754-2-0
        /// {0}库存 {1} 份    持有 {2} 金币
        /// </summary>
        public const int LGCommonTextContext75420 = 1199383477;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930123-Context-755-2-0
        /// {0}    背包中有 {1} 件
        /// </summary>
        public const int LGCommonTextContext75520 = 1963769505;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930124-Context-756-2-0
        /// 职业相符    {0}     战力 {1} / {2}
        /// </summary>
        public const int LGCommonTextContext75620 = 841760489;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930125-Context-757-2-0
        /// 暂无职业相符的英雄
        /// </summary>
        public const int LGCommonTextContext75720 = 1921574005;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930126-Context-758-2-0
        /// 战力不足    {0}     战力 {1} / {2}
        /// </summary>
        public const int LGCommonTextContext75820 = 1409089549;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930127-Context-759-2-0
        /// {0} 件
        /// </summary>
        public const int LGCommonTextContext75920 = 183590977;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930128-Context-760-2-0
        /// 顾客订单
        /// </summary>
        public const int LGCommonTextContext76020 = 1280559508;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930129-Context-761-2-0
        /// 等待顾客
        /// </summary>
        public const int LGCommonTextContext76120 = 180512256;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930130-Context-762-2-0
        /// 顾客正在赶来
        /// </summary>
        public const int LGCommonTextContext76220 = 449277571;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930131-Context-763-2-0
        /// 正在接待
        /// </summary>
        public const int LGCommonTextContext76320 = 784258383;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930132-Context-764-2-0
        /// 正在结账
        /// </summary>
        public const int LGCommonTextContext76420 = 1640809827;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930133-Context-765-2-0
        /// 顾客离店
        /// </summary>
        public const int LGCommonTextContext76520 = 1977964319;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930134-Context-766-2-0
        /// 待补货
        /// </summary>
        public const int LGCommonTextContext76620 = 1466235067;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930135-Context-767-2-0
        /// 每单消耗 {0} × 1，收入 {1} 金币
        /// </summary>
        public const int LGCommonTextContext76720 = 1515444735;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930136-Context-768-2-0
        /// 今日成交
        /// </summary>
        public const int LGCommonTextContext76820 = 492608251;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930137-Context-769-2-0
        /// 共 {0} 单
        /// </summary>
        public const int LGCommonTextContext76920 = 1514724815;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930139-Context-771-2-0
        /// {0}补货
        /// </summary>
        public const int LGCommonTextContext77120 = 1706777628;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930140-Context-772-2-0
        /// 第 {0} 章 · 第 {1} 关
        /// </summary>
        public const int LGCommonTextContext77220 = 1661831993;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930141-Context-773-2-0
        /// 营业与补货
        /// </summary>
        public const int LGCommonTextContext77320 = 181952913;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930142-Context-774-2-0
        /// 暂无委托
        /// </summary>
        public const int LGCommonTextContext77420 = 176991669;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930143-Context-775-2-0
        /// 等待读信
        /// </summary>
        public const int LGCommonTextContext77520 = 1836432629;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930144-Context-776-2-0
        /// 待出征
        /// </summary>
        public const int LGCommonTextContext77620 = 1925740681;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930145-Context-777-2-0
        /// 已完成
        /// </summary>
        public const int LGCommonTextContext77720 = 984724593;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930146-Context-778-2-0
        /// 库存 {0} 份
        /// </summary>
        public const int LGCommonTextContext77820 = 476586445;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930147-Context-779-2-0
        /// 接到补货委托后，前往狮鹫驿站出征。
        /// </summary>
        public const int LGCommonTextContext77920 = 78963181;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930148-Context-780-2-0
        /// {0}来自补货委托「{1}」
        /// </summary>
        public const int LGCommonTextContext78020 = 754733528;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930149-Context-781-2-0
        /// 工坊升级预览
        /// </summary>
        public const int LGCommonTextContext78120 = 1000990720;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930150-Context-782-2-0
        /// 新增 {0} 款商品
        /// </summary>
        public const int LGCommonTextContext78220 = 1438946815;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930151-Context-783-2-0
        /// 新增商品
        /// </summary>
        public const int LGCommonTextContext78320 = 272898783;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930152-Context-784-2-0
        /// 升级尚未开放
        /// </summary>
        public const int LGCommonTextContext78420 = 320297783;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930153-Context-785-2-0
        /// 普通
        /// </summary>
        public const int LGCommonTextContext78520 = 1710173711;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930154-Context-786-2-0
        /// 优秀
        /// </summary>
        public const int LGCommonTextContext78620 = 977928335;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930155-Context-787-2-0
        /// 精良
        /// </summary>
        public const int LGCommonTextContext78720 = 1850212527;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930156-Context-788-2-0
        /// 史诗
        /// </summary>
        public const int LGCommonTextContext78820 = 994746695;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930157-Context-789-2-0
        /// 传说
        /// </summary>
        public const int LGCommonTextContext78920 = 48647135;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930159-Context-791-2-0
        /// {0} · {1} 级工艺
        /// </summary>
        public const int LGCommonTextContext79120 = 1445433404;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930160-Context-792-2-0
        /// 暂未接单
        /// </summary>
        public const int LGCommonTextContext79220 = 262655929;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930161-Context-793-2-0
        /// 店主送信中
        /// </summary>
        public const int LGCommonTextContext79320 = 1152003181;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930162-Context-794-2-0
        /// 待领取
        /// </summary>
        public const int LGCommonTextContext79420 = 352696277;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-930163-Context-795-2-0
        /// 暂未开放
        /// </summary>
        public const int LGCommonTextContext79520 = 1517409337;
        /// <summary>
        /// LG-DeathConfig-Death-1-Title-3-3-0
        /// 战斗阵亡
        /// </summary>
        public const int LGDeathTitle330 = 1008701318;
        /// <summary>
        /// LG-DeathConfig-Death-1-Source-3-8-0
        /// 不消耗材料或金币
        /// </summary>
        public const int LGDeathSource380 = 782046414;
        /// <summary>
        /// LG-DeathConfig-Death-2-Title-4-3-0
        /// 饥饿死亡
        /// </summary>
        public const int LGDeathTitle430 = 1655010834;
        /// <summary>
        /// LG-DeathConfig-Death-2-Source-4-8-0
        /// 旅店购买或采集野浆果
        /// </summary>
        public const int LGDeathSource480 = 846228036;
        /// <summary>
        /// LG-DeathConfig-Death-3-Title-5-3-0
        /// 中毒死亡
        /// </summary>
        public const int LGDeathTitle530 = 1122726190;
        /// <summary>
        /// LG-DeathConfig-Death-3-Source-5-8-0
        /// 前往医院购买
        /// </summary>
        public const int LGDeathSource580 = 471419902;
        /// <summary>
        /// LG-DeathConfig-Death-4-Title-6-3-0
        /// 冻死
        /// </summary>
        public const int LGDeathTitle630 = 854771850;
        /// <summary>
        /// LG-DeathConfig-Death-4-Source-6-8-0
        /// 前往伐木区砍树
        /// </summary>
        public const int LGDeathSource680 = 1374650448;
        /// <summary>
        /// LG-DeathConfig-Death-5-Title-7-3-0
        /// 烧伤死亡
        /// </summary>
        public const int LGDeathTitle730 = 224644158;
        /// <summary>
        /// LG-DeathConfig-Death-5-Source-7-8-0
        /// 前往水井打水
        /// </summary>
        public const int LGDeathSource780 = 1653978710;
        /// <summary>
        /// LG-DeathConfig-Death-6-Title-8-3-0
        /// 意外死亡
        /// </summary>
        public const int LGDeathTitle830 = 2101966834;
        /// <summary>
        /// LG-DeathConfig-Death-6-Source-8-8-0
        /// 前往旅店购买
        /// </summary>
        public const int LGDeathSource880 = 887452916;
        /// <summary>
        /// LG-DeathConfig-Death-7-Title-9-3-0
        /// 历史阵亡
        /// </summary>
        public const int LGDeathTitle930 = 250428006;
        /// <summary>
        /// LG-DeathConfig-Death-7-Source-9-8-0
        /// 旧存档未记录死因
        /// </summary>
        public const int LGDeathSource980 = 1518730246;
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
        /// LG-FacilityConfig-Facility-11-Name-13-2-0
        /// 伐木场
        /// </summary>
        public const int LGFacilityName1320 = 71915634;
        /// <summary>
        /// LG-FacilityConfig-Facility-11-NpcName-13-18-0
        /// 伐木工
        /// </summary>
        public const int LGFacilityNpcName13180 = 2117329748;
        /// <summary>
        /// LG-FacilityConfig-Facility-12-Name-14-2-0
        /// 银行
        /// </summary>
        public const int LGFacilityName1420 = 279068414;
        /// <summary>
        /// LG-FacilityConfig-Facility-13-Name-15-2-0
        /// 收银台
        /// </summary>
        public const int LGFacilityName1520 = 205401326;
        /// <summary>
        /// LG-FacilityConfig-Facility-13-NpcName-15-18-0
        /// 收银员
        /// </summary>
        public const int LGFacilityNpcName15180 = 317451480;
        /// <summary>
        /// LG-FacilityConfig-Facility-14-Name-16-2-0
        /// 生命之泉
        /// </summary>
        public const int LGFacilityName1620 = 1177181234;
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
        /// LG-LegacyLanguageConfig-LegacyLanguage-30002-EN-125-2-0
        /// 强化体格
        /// </summary>
        public const int LGLegacyLanguageEN12520 = 1644575325;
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
        /// 手持法杖向地面区域引导冰雨3秒，移动打断施法。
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
        /// LG-LegacyLanguageConfig-LegacyLanguage-49003-CN-321-3-0
        /// 援护
        /// </summary>
        public const int LGLegacyLanguageCN32130 = 1966327043;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-49004-CN-322-3-0
        /// 急救绷带
        /// </summary>
        public const int LGLegacyLanguageCN32230 = 413187201;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-49005-CN-323-3-0
        /// 持续包扎伤口3秒，移动会中断包扎。
        /// </summary>
        public const int LGLegacyLanguageCN32330 = 119997263;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-49006-CN-324-3-0
        /// 松树种子
        /// </summary>
        public const int LGLegacyLanguageCN32430 = 443613401;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61012-CN-325-3-0
        /// 霜鬃狼
        /// </summary>
        public const int LGLegacyLanguageCN32530 = 1212787323;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61013-CN-326-3-0
        /// 棕山熊
        /// </summary>
        public const int LGLegacyLanguageCN32630 = 723168019;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61014-CN-327-3-0
        /// 荒牙野猪
        /// </summary>
        public const int LGLegacyLanguageCN32730 = 1951528951;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61015-CN-328-3-0
        /// 金角雄鹿
        /// </summary>
        public const int LGLegacyLanguageCN32830 = 1085835263;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61016-CN-329-3-0
        /// 赤尾狐
        /// </summary>
        public const int LGLegacyLanguageCN32930 = 585715163;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61017-CN-330-3-0
        /// 林纹虎
        /// </summary>
        public const int LGLegacyLanguageCN33030 = 1289999288;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61018-CN-331-3-0
        /// 日鬃狮
        /// </summary>
        public const int LGLegacyLanguageCN33130 = 125565256;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61019-CN-332-3-0
        /// 砂斑鬣狗
        /// </summary>
        public const int LGLegacyLanguageCN33230 = 613722796;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61020-CN-333-3-0
        /// 岩背猩猩
        /// </summary>
        public const int LGLegacyLanguageCN33330 = 505389571;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61021-CN-334-3-0
        /// 卷角公羊
        /// </summary>
        public const int LGLegacyLanguageCN33430 = 2034237043;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61022-CN-335-3-0
        /// 蛛巢猎手
        /// </summary>
        public const int LGLegacyLanguageCN33530 = 1953679751;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61023-CN-336-3-0
        /// 钩尾蝎
        /// </summary>
        public const int LGLegacyLanguageCN33630 = 2123163439;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61024-CN-337-3-0
        /// 重甲虫
        /// </summary>
        public const int LGLegacyLanguageCN33730 = 962945851;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61025-CN-338-3-0
        /// 长针胡蜂
        /// </summary>
        public const int LGLegacyLanguageCN33830 = 150571451;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61026-CN-339-3-0
        /// 巨螯蟹
        /// </summary>
        public const int LGLegacyLanguageCN33930 = 1020282807;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61027-CN-340-3-0
        /// 夜行蝠
        /// </summary>
        public const int LGLegacyLanguageCN34030 = 99825182;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61028-CN-341-3-0
        /// 林间枭
        /// </summary>
        public const int LGLegacyLanguageCN34130 = 121094426;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61029-CN-342-3-0
        /// 秃鹫
        /// </summary>
        public const int LGLegacyLanguageCN34230 = 1986708066;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61030-CN-343-3-0
        /// 河湾鳄
        /// </summary>
        public const int LGLegacyLanguageCN34330 = 1482560883;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61031-CN-344-3-0
        /// 礁岩龟
        /// </summary>
        public const int LGLegacyLanguageCN34430 = 1945274835;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61032-CN-345-3-0
        /// 赤冠迅猛龙
        /// </summary>
        public const int LGLegacyLanguageCN34530 = 880663319;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61033-CN-346-3-0
        /// 晶刺蜥蜴
        /// </summary>
        public const int LGLegacyLanguageCN34630 = 788719951;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61034-CN-347-3-0
        /// 三首水怪
        /// </summary>
        public const int LGLegacyLanguageCN34730 = 1706570443;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61035-CN-348-3-0
        /// 彩翎风蛇
        /// </summary>
        public const int LGLegacyLanguageCN34830 = 1764134651;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61036-CN-349-3-0
        /// 翡翠鹰身女妖
        /// </summary>
        public const int LGLegacyLanguageCN34930 = 513479207;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61037-CN-350-3-0
        /// 矿洞鼠人
        /// </summary>
        public const int LGLegacyLanguageCN35030 = 1239071492;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61038-CN-351-3-0
        /// 赤鬃豺狼人
        /// </summary>
        public const int LGLegacyLanguageCN35130 = 1472634652;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61039-CN-352-3-0
        /// 苔皮食人魔
        /// </summary>
        public const int LGLegacyLanguageCN35230 = 1312211264;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61040-CN-353-3-0
        /// 岩晶元素
        /// </summary>
        public const int LGLegacyLanguageCN35330 = 1504041711;
        /// <summary>
        /// LG-LegacyLanguageConfig-LegacyLanguage-61041-CN-354-3-0
        /// 熔火元素
        /// </summary>
        public const int LGLegacyLanguageCN35430 = 655117495;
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
        /// LG-TalentAttrConfig-TalentAttr-2000101-Prompt-22-6-0
        /// 英勇攻击增伤3%
        /// </summary>
        public const int LGTalentAttrPrompt2260 = 693598955;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000102-Prompt-23-6-0
        /// 英勇攻击增伤6%
        /// </summary>
        public const int LGTalentAttrPrompt2360 = 1319418417;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000103-Prompt-24-6-0
        /// 英勇攻击增伤9%
        /// </summary>
        public const int LGTalentAttrPrompt2460 = 1912088815;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000104-Prompt-25-6-0
        /// 英勇攻击增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt2560 = 99239449;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000105-Prompt-26-6-0
        /// 英勇攻击增伤15%
        /// </summary>
        public const int LGTalentAttrPrompt2660 = 679842987;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000201-Prompt-27-6-0
        /// 横扫附加5秒流血，每秒造成攻击力3%的伤害
        /// </summary>
        public const int LGTalentAttrPrompt2760 = 1308731997;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000202-Prompt-28-6-0
        /// 横扫附加5秒流血，每秒造成攻击力6%的伤害
        /// </summary>
        public const int LGTalentAttrPrompt2860 = 1254823873;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000203-Prompt-29-6-0
        /// 横扫附加5秒流血，每秒造成攻击力9%的伤害
        /// </summary>
        public const int LGTalentAttrPrompt2960 = 1619931897;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000301-Prompt-30-6-0
        /// 冲锋距离增加10%，不扩大索敌
        /// </summary>
        public const int LGTalentAttrPrompt3060 = 1714465182;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000302-Prompt-31-6-0
        /// 冲锋距离增加20%，不扩大索敌
        /// </summary>
        public const int LGTalentAttrPrompt3160 = 1904733360;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000401-Prompt-32-6-0
        /// 命中率增加2点
        /// </summary>
        public const int LGTalentAttrPrompt3260 = 1563557381;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000402-Prompt-33-6-0
        /// 命中率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt3360 = 456399463;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000403-Prompt-34-6-0
        /// 命中率增加6点
        /// </summary>
        public const int LGTalentAttrPrompt3460 = 1254655125;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000501-Prompt-35-6-0
        /// 冲锋后4秒内下一次横扫增伤15%
        /// </summary>
        public const int LGTalentAttrPrompt3560 = 1606103439;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000502-Prompt-36-6-0
        /// 冲锋后4秒内下一次横扫增伤30%
        /// </summary>
        public const int LGTalentAttrPrompt3660 = 1225284967;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000601-Prompt-37-6-0
        /// 对生命高于70%的敌人增伤3%
        /// </summary>
        public const int LGTalentAttrPrompt3760 = 825605020;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000602-Prompt-38-6-0
        /// 对生命高于70%的敌人增伤6%
        /// </summary>
        public const int LGTalentAttrPrompt3860 = 1456394216;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000603-Prompt-39-6-0
        /// 对生命高于70%的敌人增伤9%
        /// </summary>
        public const int LGTalentAttrPrompt3960 = 465607876;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000604-Prompt-40-6-0
        /// 对生命高于70%的敌人增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt4060 = 249821597;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000605-Prompt-41-6-0
        /// 对生命高于70%的敌人增伤15%
        /// </summary>
        public const int LGTalentAttrPrompt4160 = 2012239849;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000701-Prompt-42-6-0
        /// 英勇攻击降低目标防御12%，持续6秒，冷却8秒
        /// </summary>
        public const int LGTalentAttrPrompt4260 = 1237393211;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000801-Prompt-43-6-0
        /// 破甲击额外降低3%防御
        /// </summary>
        public const int LGTalentAttrPrompt4360 = 1946436025;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000802-Prompt-44-6-0
        /// 破甲击额外降低6%防御
        /// </summary>
        public const int LGTalentAttrPrompt4460 = 649795873;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000803-Prompt-45-6-0
        /// 破甲击额外降低9%防御
        /// </summary>
        public const int LGTalentAttrPrompt4560 = 1178585269;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000901-Prompt-46-6-0
        /// 对破甲目标增伤3%
        /// </summary>
        public const int LGTalentAttrPrompt4660 = 1131598985;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000902-Prompt-47-6-0
        /// 对破甲目标增伤6%
        /// </summary>
        public const int LGTalentAttrPrompt4760 = 582831559;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000903-Prompt-48-6-0
        /// 对破甲目标增伤9%
        /// </summary>
        public const int LGTalentAttrPrompt4860 = 1115217301;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000904-Prompt-49-6-0
        /// 对破甲目标增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt4960 = 1839119631;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2000905-Prompt-50-6-0
        /// 对破甲目标增伤15%
        /// </summary>
        public const int LGTalentAttrPrompt5060 = 570749414;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001001-Prompt-51-6-0
        /// 流血延长1秒
        /// </summary>
        public const int LGTalentAttrPrompt5160 = 659722715;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001002-Prompt-52-6-0
        /// 流血延长2秒
        /// </summary>
        public const int LGTalentAttrPrompt5260 = 972959687;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001003-Prompt-53-6-0
        /// 流血延长3秒
        /// </summary>
        public const int LGTalentAttrPrompt5360 = 653832815;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001101-Prompt-54-6-0
        /// 每10秒，单体近战命中向3米内另一名敌人复制50%实伤
        /// </summary>
        public const int LGTalentAttrPrompt5460 = 1126390711;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001201-Prompt-55-6-0
        /// 横扫追击复制比例增加10点
        /// </summary>
        public const int LGTalentAttrPrompt5560 = 1012298033;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001202-Prompt-56-6-0
        /// 横扫追击复制比例增加20点
        /// </summary>
        public const int LGTalentAttrPrompt5660 = 583728005;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001203-Prompt-57-6-0
        /// 横扫追击复制比例增加30点
        /// </summary>
        public const int LGTalentAttrPrompt5760 = 1269668885;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001301-Prompt-58-6-0
        /// 斩杀对低于30%生命目标附加攻击力12%的伤害
        /// </summary>
        public const int LGTalentAttrPrompt5860 = 1182169213;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001302-Prompt-59-6-0
        /// 斩杀对低于30%生命目标附加攻击力24%的伤害
        /// </summary>
        public const int LGTalentAttrPrompt5960 = 1892330315;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001303-Prompt-60-6-0
        /// 斩杀对低于30%生命目标附加攻击力36%的伤害
        /// </summary>
        public const int LGTalentAttrPrompt6060 = 178412548;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001304-Prompt-61-6-0
        /// 斩杀对低于30%生命目标附加攻击力48%的伤害
        /// </summary>
        public const int LGTalentAttrPrompt6160 = 1696985150;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001305-Prompt-62-6-0
        /// 斩杀对低于30%生命目标附加攻击力60%的伤害
        /// </summary>
        public const int LGTalentAttrPrompt6260 = 1645727648;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001401-Prompt-63-6-0
        /// 斩杀击败敌人后冲锋剩余冷却减少3秒
        /// </summary>
        public const int LGTalentAttrPrompt6360 = 1633142998;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001402-Prompt-64-6-0
        /// 斩杀击败敌人后冲锋剩余冷却减少6秒
        /// </summary>
        public const int LGTalentAttrPrompt6460 = 545313458;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001501-Prompt-65-6-0
        /// 破甲击追加160%攻击伤害，目标低于30%生命时结算并清除本人剩余流血
        /// </summary>
        public const int LGTalentAttrPrompt6560 = 1420540135;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010101-Prompt-66-6-0
        /// 近战暴击率增加1点
        /// </summary>
        public const int LGTalentAttrPrompt6660 = 780175048;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010102-Prompt-67-6-0
        /// 近战暴击率增加2点
        /// </summary>
        public const int LGTalentAttrPrompt6760 = 1416257718;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010103-Prompt-68-6-0
        /// 近战暴击率增加3点
        /// </summary>
        public const int LGTalentAttrPrompt6860 = 2050659348;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010104-Prompt-69-6-0
        /// 近战暴击率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt6960 = 1044737822;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010105-Prompt-70-6-0
        /// 近战暴击率增加5点
        /// </summary>
        public const int LGTalentAttrPrompt7060 = 1519069867;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010201-Prompt-71-6-0
        /// 受直接伤害后攻击提高3%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt7160 = 1225804293;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010202-Prompt-72-6-0
        /// 受直接伤害后攻击提高6%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt7260 = 2118642973;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010203-Prompt-73-6-0
        /// 受直接伤害后攻击提高9%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt7360 = 1671803249;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010301-Prompt-74-6-0
        /// 击杀后移动速度提高10%，持续3秒
        /// </summary>
        public const int LGTalentAttrPrompt7460 = 319644157;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010302-Prompt-75-6-0
        /// 击杀后移动速度提高20%，持续3秒
        /// </summary>
        public const int LGTalentAttrPrompt7560 = 1115353399;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010401-Prompt-76-6-0
        /// 近战暴击倍率增加8点
        /// </summary>
        public const int LGTalentAttrPrompt7660 = 679104054;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010402-Prompt-77-6-0
        /// 近战暴击倍率增加16点
        /// </summary>
        public const int LGTalentAttrPrompt7760 = 1704517808;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010403-Prompt-78-6-0
        /// 近战暴击倍率增加24点
        /// </summary>
        public const int LGTalentAttrPrompt7860 = 217825670;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010501-Prompt-79-6-0
        /// 生命低于40%时受到直接伤害降低5%
        /// </summary>
        public const int LGTalentAttrPrompt7960 = 842384480;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010502-Prompt-80-6-0
        /// 生命低于40%时受到直接伤害降低10%
        /// </summary>
        public const int LGTalentAttrPrompt8060 = 523417093;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010601-Prompt-81-6-0
        /// 英勇攻击有4%概率追加40%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt8160 = 1389406810;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010602-Prompt-82-6-0
        /// 英勇攻击有8%概率追加40%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt8260 = 942881054;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010603-Prompt-83-6-0
        /// 英勇攻击有12%概率追加40%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt8360 = 556337626;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010604-Prompt-84-6-0
        /// 英勇攻击有16%概率追加40%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt8460 = 1636143846;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010605-Prompt-85-6-0
        /// 英勇攻击有20%概率追加40%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt8560 = 1273655546;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010701-Prompt-86-6-0
        /// 近战命中叠加1层狂热，每层增加3%攻击，最多5层，5秒未命中清空
        /// </summary>
        public const int LGTalentAttrPrompt8660 = 1265450404;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010801-Prompt-87-6-0
        /// 狂热保留时间延长1秒
        /// </summary>
        public const int LGTalentAttrPrompt8760 = 262986418;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010802-Prompt-88-6-0
        /// 狂热保留时间延长2秒
        /// </summary>
        public const int LGTalentAttrPrompt8860 = 1192289082;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010803-Prompt-89-6-0
        /// 狂热保留时间延长3秒
        /// </summary>
        public const int LGTalentAttrPrompt8960 = 1432822662;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010901-Prompt-90-6-0
        /// 每秒首次受击有10%概率使下一击增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt9060 = 1195183953;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010902-Prompt-91-6-0
        /// 每秒首次受击有20%概率使下一击增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt9160 = 523483039;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010903-Prompt-92-6-0
        /// 每秒首次受击有30%概率使下一击增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt9260 = 478150925;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010904-Prompt-93-6-0
        /// 每秒首次受击有40%概率使下一击增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt9360 = 1439192151;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2010905-Prompt-94-6-0
        /// 每秒首次受击有50%概率使下一击增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt9460 = 1886696193;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011001-Prompt-95-6-0
        /// 横扫命中至少3人使其攻击降低4%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt9560 = 1811391596;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011002-Prompt-96-6-0
        /// 横扫命中至少3人使其攻击降低8%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt9660 = 1153893808;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011003-Prompt-97-6-0
        /// 横扫命中至少3人使其攻击降低12%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt9760 = 2001649704;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011101-Prompt-98-6-0
        /// 满层后下一次近战命中消耗5层狂热，追加80%攻击伤害，回复自身5%最大生命
        /// </summary>
        public const int LGTalentAttrPrompt9860 = 1041610304;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011201-Prompt-99-6-0
        /// 饮血额外恢复1%最大生命
        /// </summary>
        public const int LGTalentAttrPrompt9960 = 21431946;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011202-Prompt-100-6-0
        /// 饮血额外恢复2%最大生命
        /// </summary>
        public const int LGTalentAttrPrompt10060 = 525073708;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011203-Prompt-101-6-0
        /// 饮血额外恢复3%最大生命
        /// </summary>
        public const int LGTalentAttrPrompt10160 = 1821719150;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011301-Prompt-102-6-0
        /// 低于半血时近战增伤4%
        /// </summary>
        public const int LGTalentAttrPrompt10260 = 549970508;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011302-Prompt-103-6-0
        /// 低于半血时近战增伤8%
        /// </summary>
        public const int LGTalentAttrPrompt10360 = 1432629152;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011303-Prompt-104-6-0
        /// 低于半血时近战增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt10460 = 690339104;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011304-Prompt-105-6-0
        /// 低于半血时近战增伤16%
        /// </summary>
        public const int LGTalentAttrPrompt10560 = 2002424908;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011305-Prompt-106-6-0
        /// 低于半血时近战增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt10660 = 244354420;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011401-Prompt-107-6-0
        /// 击杀后4秒内下一次近战距离增加0.5米
        /// </summary>
        public const int LGTalentAttrPrompt10760 = 2110537096;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011402-Prompt-108-6-0
        /// 击杀后4秒内下一次近战距离增加1米
        /// </summary>
        public const int LGTalentAttrPrompt10860 = 192654790;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2011501-Prompt-109-6-0
        /// 饮血后狂暴6秒，攻击提高20%，近战额外获得1层狂热，冷却20秒
        /// </summary>
        public const int LGTalentAttrPrompt10960 = 1482088643;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020101-Prompt-110-6-0
        /// 持盾格挡率增加2点
        /// </summary>
        public const int LGTalentAttrPrompt11060 = 423135525;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020102-Prompt-111-6-0
        /// 持盾格挡率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt11160 = 988286545;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020103-Prompt-112-6-0
        /// 持盾格挡率增加6点
        /// </summary>
        public const int LGTalentAttrPrompt11260 = 2106528569;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020104-Prompt-113-6-0
        /// 持盾格挡率增加8点
        /// </summary>
        public const int LGTalentAttrPrompt11360 = 786103285;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020105-Prompt-114-6-0
        /// 持盾格挡率增加10点
        /// </summary>
        public const int LGTalentAttrPrompt11460 = 1781155365;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020201-Prompt-115-6-0
        /// 防御提高5%
        /// </summary>
        public const int LGTalentAttrPrompt11560 = 687396109;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020202-Prompt-116-6-0
        /// 防御提高10%
        /// </summary>
        public const int LGTalentAttrPrompt11660 = 1260668851;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020203-Prompt-117-6-0
        /// 防御提高15%
        /// </summary>
        public const int LGTalentAttrPrompt11760 = 1314413621;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020301-Prompt-118-6-0
        /// 受到减速的时间缩短15%
        /// </summary>
        public const int LGTalentAttrPrompt11860 = 2014895691;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020302-Prompt-119-6-0
        /// 受到减速的时间缩短30%
        /// </summary>
        public const int LGTalentAttrPrompt11960 = 1757780619;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020401-Prompt-120-6-0
        /// 闪避率增加2点
        /// </summary>
        public const int LGTalentAttrPrompt12060 = 1484261763;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020402-Prompt-121-6-0
        /// 闪避率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt12160 = 344374235;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020403-Prompt-122-6-0
        /// 闪避率增加6点
        /// </summary>
        public const int LGTalentAttrPrompt12260 = 710383463;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020501-Prompt-123-6-0
        /// 友方建筑4米内减伤5%
        /// </summary>
        public const int LGTalentAttrPrompt12360 = 50019731;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020502-Prompt-124-6-0
        /// 友方建筑4米内减伤10%
        /// </summary>
        public const int LGTalentAttrPrompt12460 = 1817945649;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020601-Prompt-125-6-0
        /// 近战伤害仇恨提高10%
        /// </summary>
        public const int LGTalentAttrPrompt12560 = 756725638;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020602-Prompt-126-6-0
        /// 近战伤害仇恨提高20%
        /// </summary>
        public const int LGTalentAttrPrompt12660 = 601713644;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020603-Prompt-127-6-0
        /// 近战伤害仇恨提高30%
        /// </summary>
        public const int LGTalentAttrPrompt12760 = 1562709738;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020604-Prompt-128-6-0
        /// 近战伤害仇恨提高40%
        /// </summary>
        public const int LGTalentAttrPrompt12860 = 95397428;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020605-Prompt-129-6-0
        /// 近战伤害仇恨提高50%
        /// </summary>
        public const int LGTalentAttrPrompt12960 = 167275430;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020701-Prompt-130-6-0
        /// 冲锋抵达后嘲讽3米内最多3名普通敌人3秒，冷却12秒
        /// </summary>
        public const int LGTalentAttrPrompt13060 = 641723645;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020801-Prompt-131-6-0
        /// 嘲讽半径增加0.5米
        /// </summary>
        public const int LGTalentAttrPrompt13160 = 610996245;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020802-Prompt-132-6-0
        /// 嘲讽半径增加1米
        /// </summary>
        public const int LGTalentAttrPrompt13260 = 78454363;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020803-Prompt-133-6-0
        /// 嘲讽半径增加1.5米
        /// </summary>
        public const int LGTalentAttrPrompt13360 = 639262725;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020901-Prompt-134-6-0
        /// 持盾格挡后反击3米内的攻击者，造成12%攻击伤害，冷却2秒
        /// </summary>
        public const int LGTalentAttrPrompt13460 = 1719950027;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020902-Prompt-135-6-0
        /// 持盾格挡后反击3米内的攻击者，造成24%攻击伤害，冷却2秒
        /// </summary>
        public const int LGTalentAttrPrompt13560 = 75219027;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020903-Prompt-136-6-0
        /// 持盾格挡后反击3米内的攻击者，造成36%攻击伤害，冷却2秒
        /// </summary>
        public const int LGTalentAttrPrompt13660 = 985804423;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020904-Prompt-137-6-0
        /// 持盾格挡后反击3米内的攻击者，造成48%攻击伤害，冷却2秒
        /// </summary>
        public const int LGTalentAttrPrompt13760 = 1136366471;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2020905-Prompt-138-6-0
        /// 持盾格挡后反击3米内的攻击者，造成60%攻击伤害，冷却2秒
        /// </summary>
        public const int LGTalentAttrPrompt13860 = 1692576195;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021001-Prompt-139-6-0
        /// 最大生命提高4%
        /// </summary>
        public const int LGTalentAttrPrompt13960 = 655075522;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021002-Prompt-140-6-0
        /// 最大生命提高8%
        /// </summary>
        public const int LGTalentAttrPrompt14060 = 190061493;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021003-Prompt-141-6-0
        /// 最大生命提高12%
        /// </summary>
        public const int LGTalentAttrPrompt14160 = 193893955;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021101-Prompt-142-6-0
        /// 持盾且生命跌破40%时获得20%最大生命护盾，持续6秒，冷却30秒
        /// </summary>
        public const int LGTalentAttrPrompt14260 = 88356617;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021201-Prompt-143-6-0
        /// 盾墙额外吸收3%最大生命的伤害
        /// </summary>
        public const int LGTalentAttrPrompt14360 = 1573366905;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021202-Prompt-144-6-0
        /// 盾墙额外吸收6%最大生命的伤害
        /// </summary>
        public const int LGTalentAttrPrompt14460 = 1788952671;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021203-Prompt-145-6-0
        /// 盾墙额外吸收9%最大生命的伤害
        /// </summary>
        public const int LGTalentAttrPrompt14560 = 1428269405;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021301-Prompt-146-6-0
        /// 4米内建筑减伤3%，同类取最高
        /// </summary>
        public const int LGTalentAttrPrompt14660 = 1595160035;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021302-Prompt-147-6-0
        /// 4米内建筑减伤6%，同类取最高
        /// </summary>
        public const int LGTalentAttrPrompt14760 = 1333303375;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021303-Prompt-148-6-0
        /// 4米内建筑减伤9%，同类取最高
        /// </summary>
        public const int LGTalentAttrPrompt14860 = 1612884763;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021304-Prompt-149-6-0
        /// 4米内建筑减伤12%，同类取最高
        /// </summary>
        public const int LGTalentAttrPrompt14960 = 350186959;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021305-Prompt-150-6-0
        /// 4米内建筑减伤15%，同类取最高
        /// </summary>
        public const int LGTalentAttrPrompt15060 = 749952348;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021401-Prompt-151-6-0
        /// 6米内建筑受击使冲锋剩余冷却减少1秒，冷却6秒
        /// </summary>
        public const int LGTalentAttrPrompt15160 = 496454124;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021402-Prompt-152-6-0
        /// 6米内建筑受击使冲锋剩余冷却减少2秒，冷却6秒
        /// </summary>
        public const int LGTalentAttrPrompt15260 = 593861274;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2021501-Prompt-153-6-0
        /// 盾墙触发时嘲讽4米内最多5个普通敌人3秒，并为范围内建筑和其他英雄减伤30%，持续6秒
        /// </summary>
        public const int LGTalentAttrPrompt15360 = 1386837375;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100101-Prompt-154-6-0
        /// 智力提高2%
        /// </summary>
        public const int LGTalentAttrPrompt15460 = 1534927120;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100102-Prompt-155-6-0
        /// 智力提高4%
        /// </summary>
        public const int LGTalentAttrPrompt15560 = 641029240;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100103-Prompt-156-6-0
        /// 智力提高6%
        /// </summary>
        public const int LGTalentAttrPrompt15660 = 25903632;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100104-Prompt-157-6-0
        /// 智力提高8%
        /// </summary>
        public const int LGTalentAttrPrompt15760 = 1841075296;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100105-Prompt-158-6-0
        /// 智力提高10%
        /// </summary>
        public const int LGTalentAttrPrompt15860 = 1790582080;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100201-Prompt-159-6-0
        /// 最大法力提高5%
        /// </summary>
        public const int LGTalentAttrPrompt15960 = 691097708;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100202-Prompt-160-6-0
        /// 最大法力提高10%
        /// </summary>
        public const int LGTalentAttrPrompt16060 = 1121483723;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100203-Prompt-161-6-0
        /// 最大法力提高15%
        /// </summary>
        public const int LGTalentAttrPrompt16160 = 1784217145;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100301-Prompt-162-6-0
        /// 法术命中率增加2点
        /// </summary>
        public const int LGTalentAttrPrompt16260 = 498220927;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100302-Prompt-163-6-0
        /// 法术命中率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt16360 = 1156448411;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100401-Prompt-164-6-0
        /// 伤害法术消耗降低4%
        /// </summary>
        public const int LGTalentAttrPrompt16460 = 1005752790;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100402-Prompt-165-6-0
        /// 伤害法术消耗降低8%
        /// </summary>
        public const int LGTalentAttrPrompt16560 = 1699256114;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100403-Prompt-166-6-0
        /// 伤害法术消耗降低12%
        /// </summary>
        public const int LGTalentAttrPrompt16660 = 1208213614;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100501-Prompt-167-6-0
        /// 瞬移术冷却缩短1秒
        /// </summary>
        public const int LGTalentAttrPrompt16760 = 1403785062;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100502-Prompt-168-6-0
        /// 瞬移术冷却缩短2秒
        /// </summary>
        public const int LGTalentAttrPrompt16860 = 1239459324;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100601-Prompt-169-6-0
        /// 法力高于70%时法术增伤3%
        /// </summary>
        public const int LGTalentAttrPrompt16960 = 1059330343;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100602-Prompt-170-6-0
        /// 法力高于70%时法术增伤6%
        /// </summary>
        public const int LGTalentAttrPrompt17060 = 1783345874;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100603-Prompt-171-6-0
        /// 法力高于70%时法术增伤9%
        /// </summary>
        public const int LGTalentAttrPrompt17160 = 2041051124;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100604-Prompt-172-6-0
        /// 法力高于70%时法术增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt17260 = 1033719446;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100605-Prompt-173-6-0
        /// 法力高于70%时法术增伤15%
        /// </summary>
        public const int LGTalentAttrPrompt17360 = 350078364;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100701-Prompt-174-6-0
        /// 累计消耗20%最大法力后，下一次伤害法术免费，最多储存1次
        /// </summary>
        public const int LGTalentAttrPrompt17460 = 298978408;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100801-Prompt-175-6-0
        /// 消耗回响时恢复2%最大法力
        /// </summary>
        public const int LGTalentAttrPrompt17560 = 370395372;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100802-Prompt-176-6-0
        /// 消耗回响时恢复4%最大法力
        /// </summary>
        public const int LGTalentAttrPrompt17660 = 590844274;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100803-Prompt-177-6-0
        /// 消耗回响时恢复6%最大法力
        /// </summary>
        public const int LGTalentAttrPrompt17760 = 72613184;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100901-Prompt-178-6-0
        /// 生命跌破40%时获得4%最大法力护盾，持续5秒，冷却20秒
        /// </summary>
        public const int LGTalentAttrPrompt17860 = 976196102;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100902-Prompt-179-6-0
        /// 生命跌破40%时获得8%最大法力护盾，持续5秒，冷却20秒
        /// </summary>
        public const int LGTalentAttrPrompt17960 = 794844570;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100903-Prompt-180-6-0
        /// 生命跌破40%时获得12%最大法力护盾，持续5秒，冷却20秒
        /// </summary>
        public const int LGTalentAttrPrompt18060 = 1501778363;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100904-Prompt-181-6-0
        /// 生命跌破40%时获得16%最大法力护盾，持续5秒，冷却20秒
        /// </summary>
        public const int LGTalentAttrPrompt18160 = 499379127;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2100905-Prompt-182-6-0
        /// 生命跌破40%时获得20%最大法力护盾，持续5秒，冷却20秒
        /// </summary>
        public const int LGTalentAttrPrompt18260 = 223276627;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101001-Prompt-183-6-0
        /// 站定2秒后法术暴击率增加2点，移动清除
        /// </summary>
        public const int LGTalentAttrPrompt18360 = 1906581718;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101002-Prompt-184-6-0
        /// 站定2秒后法术暴击率增加4点，移动清除
        /// </summary>
        public const int LGTalentAttrPrompt18460 = 2023586308;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101003-Prompt-185-6-0
        /// 站定2秒后法术暴击率增加6点，移动清除
        /// </summary>
        public const int LGTalentAttrPrompt18560 = 278422670;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101101-Prompt-186-6-0
        /// 每第4次非引导单体伤害法术命中追加50%实伤，每次施法限计一次
        /// </summary>
        public const int LGTalentAttrPrompt18660 = 1811726132;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101201-Prompt-187-6-0
        /// 复写比例增加10点
        /// </summary>
        public const int LGTalentAttrPrompt18760 = 1351250808;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101202-Prompt-188-6-0
        /// 复写比例增加20点
        /// </summary>
        public const int LGTalentAttrPrompt18860 = 561809494;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101203-Prompt-189-6-0
        /// 复写比例增加30点
        /// </summary>
        public const int LGTalentAttrPrompt18960 = 1910661128;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101301-Prompt-190-6-0
        /// 法力低于35%时自然回蓝提高12%
        /// </summary>
        public const int LGTalentAttrPrompt19060 = 1929218517;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101302-Prompt-191-6-0
        /// 法力低于35%时自然回蓝提高24%
        /// </summary>
        public const int LGTalentAttrPrompt19160 = 493889857;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101303-Prompt-192-6-0
        /// 法力低于35%时自然回蓝提高36%
        /// </summary>
        public const int LGTalentAttrPrompt19260 = 753778297;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101304-Prompt-193-6-0
        /// 法力低于35%时自然回蓝提高48%
        /// </summary>
        public const int LGTalentAttrPrompt19360 = 1983914373;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101305-Prompt-194-6-0
        /// 法力低于35%时自然回蓝提高60%
        /// </summary>
        public const int LGTalentAttrPrompt19460 = 1791405925;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101401-Prompt-195-6-0
        /// 瞬移后4秒内下一次伤害法术增伤10%
        /// </summary>
        public const int LGTalentAttrPrompt19560 = 1599097185;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101402-Prompt-196-6-0
        /// 瞬移后4秒内下一次伤害法术增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt19660 = 794068919;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2101501-Prompt-197-6-0
        /// 消耗回响时使其他伤害法术剩余冷却减少2秒，下一次符合条件的法术必触发复写并重置计数，冷却12秒
        /// </summary>
        public const int LGTalentAttrPrompt19760 = 1706265502;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110101-Prompt-198-6-0
        /// 火球术直接伤害提高4%
        /// </summary>
        public const int LGTalentAttrPrompt19860 = 1235200805;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110102-Prompt-199-6-0
        /// 火球术直接伤害提高8%
        /// </summary>
        public const int LGTalentAttrPrompt19960 = 1966556497;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110103-Prompt-200-6-0
        /// 火球术直接伤害提高12%
        /// </summary>
        public const int LGTalentAttrPrompt20060 = 476762555;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110104-Prompt-201-6-0
        /// 火球术直接伤害提高16%
        /// </summary>
        public const int LGTalentAttrPrompt20160 = 796640059;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110105-Prompt-202-6-0
        /// 火球术直接伤害提高20%
        /// </summary>
        public const int LGTalentAttrPrompt20260 = 2039430111;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110201-Prompt-203-6-0
        /// 火焰直接暴击率增加2点
        /// </summary>
        public const int LGTalentAttrPrompt20360 = 2059524219;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110202-Prompt-204-6-0
        /// 火焰直接暴击率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt20460 = 2073090949;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110203-Prompt-205-6-0
        /// 火焰直接暴击率增加6点
        /// </summary>
        public const int LGTalentAttrPrompt20560 = 630262403;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110301-Prompt-206-6-0
        /// 火球术击杀后恢复2%最大法力
        /// </summary>
        public const int LGTalentAttrPrompt20660 = 422361653;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110302-Prompt-207-6-0
        /// 火球术击杀后恢复4%最大法力
        /// </summary>
        public const int LGTalentAttrPrompt20760 = 1496638465;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110401-Prompt-208-6-0
        /// 火雨每跳伤害提高5%
        /// </summary>
        public const int LGTalentAttrPrompt20860 = 524788392;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110402-Prompt-209-6-0
        /// 火雨每跳伤害提高10%
        /// </summary>
        public const int LGTalentAttrPrompt20960 = 418853460;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110403-Prompt-210-6-0
        /// 火雨每跳伤害提高15%
        /// </summary>
        public const int LGTalentAttrPrompt21060 = 1176255719;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110501-Prompt-211-6-0
        /// 火球术溅射2米内另一名敌人，造成12%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt21160 = 1177328891;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110502-Prompt-212-6-0
        /// 火球术溅射2米内另一名敌人，造成24%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt21260 = 232192277;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110601-Prompt-213-6-0
        /// 火焰法术消耗降低3%
        /// </summary>
        public const int LGTalentAttrPrompt21360 = 927212058;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110602-Prompt-214-6-0
        /// 火焰法术消耗降低6%
        /// </summary>
        public const int LGTalentAttrPrompt21460 = 47557556;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110603-Prompt-215-6-0
        /// 火焰法术消耗降低9%
        /// </summary>
        public const int LGTalentAttrPrompt21560 = 1807030278;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110604-Prompt-216-6-0
        /// 火焰法术消耗降低12%
        /// </summary>
        public const int LGTalentAttrPrompt21660 = 1968839300;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110605-Prompt-217-6-0
        /// 火焰法术消耗降低15%
        /// </summary>
        public const int LGTalentAttrPrompt21760 = 382400738;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110701-Prompt-218-6-0
        /// 火球术使目标灼烧4秒，每秒造成12%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt21860 = 2100265714;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110801-Prompt-219-6-0
        /// 引燃每跳追加3%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt21960 = 1238765518;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110802-Prompt-220-6-0
        /// 引燃每跳追加6%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt22060 = 1707107209;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110803-Prompt-221-6-0
        /// 引燃每跳追加9%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt22160 = 225493063;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110901-Prompt-222-6-0
        /// 火焰直接命中使目标火抗降低2点，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt22260 = 1857914873;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110902-Prompt-223-6-0
        /// 火焰直接命中使目标火抗降低4点，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt22360 = 1503880949;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110903-Prompt-224-6-0
        /// 火焰直接命中使目标火抗降低6点，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt22460 = 417225093;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110904-Prompt-225-6-0
        /// 火焰直接命中使目标火抗降低8点，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt22560 = 1362096017;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2110905-Prompt-226-6-0
        /// 火焰直接命中使目标火抗降低10点，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt22660 = 1589976865;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111001-Prompt-227-6-0
        /// 对持续受伤目标的火球术直接伤害提高5%
        /// </summary>
        public const int LGTalentAttrPrompt22760 = 526565416;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111002-Prompt-228-6-0
        /// 对持续受伤目标的火球术直接伤害提高10%
        /// </summary>
        public const int LGTalentAttrPrompt22860 = 2117538306;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111003-Prompt-229-6-0
        /// 对持续受伤目标的火球术直接伤害提高15%
        /// </summary>
        public const int LGTalentAttrPrompt22960 = 2020945020;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111101-Prompt-230-6-0
        /// 火球术命中本人灼烧目标，向3米内最多2个未灼烧目标复制剩余灼烧，冷却3秒
        /// </summary>
        public const int LGTalentAttrPrompt23060 = 1614165845;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111201-Prompt-231-6-0
        /// 扩散距离增加0.5米
        /// </summary>
        public const int LGTalentAttrPrompt23160 = 196939645;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111202-Prompt-232-6-0
        /// 扩散距离增加1米
        /// </summary>
        public const int LGTalentAttrPrompt23260 = 1634135271;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111203-Prompt-233-6-0
        /// 扩散距离增加1.5米
        /// </summary>
        public const int LGTalentAttrPrompt23360 = 874366385;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111301-Prompt-234-6-0
        /// 火雨对灼烧目标增伤5%
        /// </summary>
        public const int LGTalentAttrPrompt23460 = 1082675947;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111302-Prompt-235-6-0
        /// 火雨对灼烧目标增伤10%
        /// </summary>
        public const int LGTalentAttrPrompt23560 = 1824409799;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111303-Prompt-236-6-0
        /// 火雨对灼烧目标增伤15%
        /// </summary>
        public const int LGTalentAttrPrompt23660 = 479233211;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111304-Prompt-237-6-0
        /// 火雨对灼烧目标增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt23760 = 1034037095;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111305-Prompt-238-6-0
        /// 火雨对灼烧目标增伤25%
        /// </summary>
        public const int LGTalentAttrPrompt23860 = 9166331;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111401-Prompt-239-6-0
        /// 灼烧目标死亡时对3米内最多4个敌人造成30%攻击伤害，冷却2秒
        /// </summary>
        public const int LGTalentAttrPrompt23960 = 1157581175;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111402-Prompt-240-6-0
        /// 灼烧目标死亡时对3米内最多4个敌人造成60%攻击伤害，冷却2秒
        /// </summary>
        public const int LGTalentAttrPrompt24060 = 933856280;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2111501-Prompt-241-6-0
        /// 火雨首跳引燃最多6人，末跳结算并移除本人的剩余灼烧。提前中断没有末跳
        /// </summary>
        public const int LGTalentAttrPrompt24160 = 1584016685;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120101-Prompt-242-6-0
        /// 冰霜风暴增伤4%
        /// </summary>
        public const int LGTalentAttrPrompt24260 = 1885468828;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120102-Prompt-243-6-0
        /// 冰霜风暴增伤8%
        /// </summary>
        public const int LGTalentAttrPrompt24360 = 1515912828;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120103-Prompt-244-6-0
        /// 冰霜风暴增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt24460 = 1396806684;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120104-Prompt-245-6-0
        /// 冰霜风暴增伤16%
        /// </summary>
        public const int LGTalentAttrPrompt24560 = 1117414140;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120105-Prompt-246-6-0
        /// 冰霜风暴增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt24660 = 110184580;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120201-Prompt-247-6-0
        /// 受到近战攻击后令攻击者减速8%，持续2秒
        /// </summary>
        public const int LGTalentAttrPrompt24760 = 2109821728;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120202-Prompt-248-6-0
        /// 受到近战攻击后令攻击者减速16%，持续2秒
        /// </summary>
        public const int LGTalentAttrPrompt24860 = 924218466;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120203-Prompt-249-6-0
        /// 受到近战攻击后令攻击者减速24%，持续2秒
        /// </summary>
        public const int LGTalentAttrPrompt24960 = 1128419956;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120301-Prompt-250-6-0
        /// 冰霜风暴消耗降低10%
        /// </summary>
        public const int LGTalentAttrPrompt25060 = 1240976773;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120302-Prompt-251-6-0
        /// 冰霜风暴消耗降低20%
        /// </summary>
        public const int LGTalentAttrPrompt25160 = 990038269;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120401-Prompt-252-6-0
        /// 对移动受限的目标直接增伤4%
        /// </summary>
        public const int LGTalentAttrPrompt25260 = 24098336;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120402-Prompt-253-6-0
        /// 对移动受限的目标直接增伤8%
        /// </summary>
        public const int LGTalentAttrPrompt25360 = 255838312;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120403-Prompt-254-6-0
        /// 对移动受限的目标直接增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt25460 = 587073088;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120501-Prompt-255-6-0
        /// 瞬移后获得6%最大生命护盾，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt25560 = 311769076;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120502-Prompt-256-6-0
        /// 瞬移后获得12%最大生命护盾，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt25660 = 1628065006;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120601-Prompt-257-6-0
        /// 冰霜暴击率增加1点
        /// </summary>
        public const int LGTalentAttrPrompt25760 = 2067622649;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120602-Prompt-258-6-0
        /// 冰霜暴击率增加2点
        /// </summary>
        public const int LGTalentAttrPrompt25860 = 1042771155;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120603-Prompt-259-6-0
        /// 冰霜暴击率增加3点
        /// </summary>
        public const int LGTalentAttrPrompt25960 = 841563713;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120604-Prompt-260-6-0
        /// 冰霜暴击率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt26060 = 339088322;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120605-Prompt-261-6-0
        /// 冰霜暴击率增加5点
        /// </summary>
        public const int LGTalentAttrPrompt26160 = 478838988;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120701-Prompt-262-6-0
        /// 冰霜风暴首次命中每名敌人令其减速30%，持续3秒
        /// </summary>
        public const int LGTalentAttrPrompt26260 = 776800184;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120801-Prompt-263-6-0
        /// 寒潮延长0.5秒
        /// </summary>
        public const int LGTalentAttrPrompt26360 = 1405154300;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120802-Prompt-264-6-0
        /// 寒潮延长1秒
        /// </summary>
        public const int LGTalentAttrPrompt26460 = 1236470326;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120803-Prompt-265-6-0
        /// 寒潮延长1.5秒
        /// </summary>
        public const int LGTalentAttrPrompt26560 = 351502032;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120901-Prompt-266-6-0
        /// 电击术命中减速目标追加10%攻击伤害，冷却3秒
        /// </summary>
        public const int LGTalentAttrPrompt26660 = 1827591554;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120902-Prompt-267-6-0
        /// 电击术命中减速目标追加20%攻击伤害，冷却3秒
        /// </summary>
        public const int LGTalentAttrPrompt26760 = 754287742;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120903-Prompt-268-6-0
        /// 电击术命中减速目标追加30%攻击伤害，冷却3秒
        /// </summary>
        public const int LGTalentAttrPrompt26860 = 1590771722;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120904-Prompt-269-6-0
        /// 电击术命中减速目标追加40%攻击伤害，冷却3秒
        /// </summary>
        public const int LGTalentAttrPrompt26960 = 703414086;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2120905-Prompt-270-6-0
        /// 电击术命中减速目标追加50%攻击伤害，冷却3秒
        /// </summary>
        public const int LGTalentAttrPrompt27060 = 2119378665;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121001-Prompt-271-6-0
        /// 风暴结束留下半径3米霜地1秒，减速25%
        /// </summary>
        public const int LGTalentAttrPrompt27160 = 1335307424;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121002-Prompt-272-6-0
        /// 风暴结束留下半径3米霜地2秒，减速25%
        /// </summary>
        public const int LGTalentAttrPrompt27260 = 1421346890;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121003-Prompt-273-6-0
        /// 风暴结束留下半径3米霜地3秒，减速25%
        /// </summary>
        public const int LGTalentAttrPrompt27360 = 654801264;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121101-Prompt-274-6-0
        /// 同次风暴第3次命中同一敌人时定身1秒，每目标一次，首领改为减速15%
        /// </summary>
        public const int LGTalentAttrPrompt27460 = 483101506;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121201-Prompt-275-6-0
        /// 定身延长0.2秒
        /// </summary>
        public const int LGTalentAttrPrompt27560 = 47506586;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121202-Prompt-276-6-0
        /// 定身延长0.4秒
        /// </summary>
        public const int LGTalentAttrPrompt27660 = 629466980;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121203-Prompt-277-6-0
        /// 定身延长0.6秒
        /// </summary>
        public const int LGTalentAttrPrompt27760 = 1387948106;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121301-Prompt-278-6-0
        /// 风暴命中至少3人返还本次冷却的5%，每次施法限一次
        /// </summary>
        public const int LGTalentAttrPrompt27860 = 908927988;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121302-Prompt-279-6-0
        /// 风暴命中至少3人返还本次冷却的10%，每次施法限一次
        /// </summary>
        public const int LGTalentAttrPrompt27960 = 1260473920;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121303-Prompt-280-6-0
        /// 风暴命中至少3人返还本次冷却的15%，每次施法限一次
        /// </summary>
        public const int LGTalentAttrPrompt28060 = 147128653;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121304-Prompt-281-6-0
        /// 风暴命中至少3人返还本次冷却的20%，每次施法限一次
        /// </summary>
        public const int LGTalentAttrPrompt28160 = 1737315217;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121305-Prompt-282-6-0
        /// 风暴命中至少3人返还本次冷却的25%，每次施法限一次
        /// </summary>
        public const int LGTalentAttrPrompt28260 = 820516345;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121401-Prompt-283-6-0
        /// 生命跌破30%时获得10%最大生命护盾，持续5秒，冷却25秒
        /// </summary>
        public const int LGTalentAttrPrompt28360 = 476026261;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121402-Prompt-284-6-0
        /// 生命跌破30%时获得20%最大生命护盾，持续5秒，冷却25秒
        /// </summary>
        public const int LGTalentAttrPrompt28460 = 1702922255;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121501-Prompt-285-6-0
        /// 冰缚首次触发时生成4米冰环5秒，圈内敌人减速40%，受到远程直接伤害提高12%，冷却15秒
        /// </summary>
        public const int LGTalentAttrPrompt28560 = 1797636418;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200101-Prompt-286-6-0
        /// 最大法力提高3%
        /// </summary>
        public const int LGTalentAttrPrompt28660 = 2098030951;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200102-Prompt-287-6-0
        /// 最大法力提高6%
        /// </summary>
        public const int LGTalentAttrPrompt28760 = 233855767;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200103-Prompt-288-6-0
        /// 最大法力提高9%
        /// </summary>
        public const int LGTalentAttrPrompt28860 = 1728747395;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200104-Prompt-289-6-0
        /// 最大法力提高12%
        /// </summary>
        public const int LGTalentAttrPrompt28960 = 1870086755;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200201-Prompt-291-6-0
        /// 治疗法术耗蓝降低4%
        /// </summary>
        public const int LGTalentAttrPrompt29160 = 743152760;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200202-Prompt-292-6-0
        /// 治疗法术耗蓝降低8%
        /// </summary>
        public const int LGTalentAttrPrompt29260 = 1109692714;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200203-Prompt-293-6-0
        /// 治疗法术耗蓝降低12%
        /// </summary>
        public const int LGTalentAttrPrompt29360 = 2106328104;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200301-Prompt-294-6-0
        /// 受到暴击伤害降低10%
        /// </summary>
        public const int LGTalentAttrPrompt29460 = 373782146;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200302-Prompt-295-6-0
        /// 受到暴击伤害降低20%
        /// </summary>
        public const int LGTalentAttrPrompt29560 = 1375267178;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200401-Prompt-296-6-0
        /// 精神提高4%
        /// </summary>
        public const int LGTalentAttrPrompt29660 = 2072666547;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200402-Prompt-297-6-0
        /// 精神提高8%
        /// </summary>
        public const int LGTalentAttrPrompt29760 = 1965291275;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200403-Prompt-298-6-0
        /// 精神提高12%
        /// </summary>
        public const int LGTalentAttrPrompt29860 = 655172351;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200501-Prompt-299-6-0
        /// 治疗暴击后恢复2%最大法力，冷却5秒
        /// </summary>
        public const int LGTalentAttrPrompt29960 = 1471887587;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200502-Prompt-300-6-0
        /// 治疗暴击后恢复4%最大法力，冷却5秒
        /// </summary>
        public const int LGTalentAttrPrompt30060 = 1711445365;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200601-Prompt-301-6-0
        /// 受治疗目标防御提高3%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt30160 = 1801307386;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200602-Prompt-302-6-0
        /// 受治疗目标防御提高6%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt30260 = 1523973860;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200603-Prompt-303-6-0
        /// 受治疗目标防御提高9%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt30360 = 1253461318;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200604-Prompt-304-6-0
        /// 受治疗目标防御提高12%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt30460 = 1197860884;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200605-Prompt-305-6-0
        /// 受治疗目标防御提高15%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt30560 = 1901503330;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200701-Prompt-306-6-0
        /// 治疗术附加目标最大生命8%的护盾，持续6秒，每目标冷却8秒
        /// </summary>
        public const int LGTalentAttrPrompt30660 = 1281800294;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200801-Prompt-307-6-0
        /// 光盾额外吸收目标最大生命2%的伤害
        /// </summary>
        public const int LGTalentAttrPrompt30760 = 979409246;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200802-Prompt-308-6-0
        /// 光盾额外吸收目标最大生命4%的伤害
        /// </summary>
        public const int LGTalentAttrPrompt30860 = 1663905680;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200803-Prompt-309-6-0
        /// 光盾额外吸收目标最大生命6%的伤害
        /// </summary>
        public const int LGTalentAttrPrompt30960 = 1782916830;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200901-Prompt-310-6-0
        /// 治疗仇恨降低8%
        /// </summary>
        public const int LGTalentAttrPrompt31060 = 1207393067;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200902-Prompt-311-6-0
        /// 治疗仇恨降低16%
        /// </summary>
        public const int LGTalentAttrPrompt31160 = 1329021495;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200903-Prompt-312-6-0
        /// 治疗仇恨降低24%
        /// </summary>
        public const int LGTalentAttrPrompt31260 = 2038608087;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200904-Prompt-313-6-0
        /// 治疗仇恨降低32%
        /// </summary>
        public const int LGTalentAttrPrompt31360 = 1208388147;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2200905-Prompt-314-6-0
        /// 治疗仇恨降低40%
        /// </summary>
        public const int LGTalentAttrPrompt31460 = 696108019;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201001-Prompt-315-6-0
        /// 生命输送首目标减速剩余时间缩短25%
        /// </summary>
        public const int LGTalentAttrPrompt31560 = 482983218;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201002-Prompt-316-6-0
        /// 生命输送首目标减速剩余时间缩短50%
        /// </summary>
        public const int LGTalentAttrPrompt31660 = 697900508;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201003-Prompt-317-6-0
        /// 生命输送首目标减速剩余时间缩短75%
        /// </summary>
        public const int LGTalentAttrPrompt31760 = 1582016862;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201101-Prompt-318-6-0
        /// 光盾破裂后6秒内下一次治疗术冷却缩短3秒，冷却10秒
        /// </summary>
        public const int LGTalentAttrPrompt31860 = 2059563528;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201201-Prompt-319-6-0
        /// 光盾破裂恢复施法者2%最大法力
        /// </summary>
        public const int LGTalentAttrPrompt31960 = 318376388;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201202-Prompt-320-6-0
        /// 光盾破裂恢复施法者4%最大法力
        /// </summary>
        public const int LGTalentAttrPrompt32060 = 803303607;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201203-Prompt-321-6-0
        /// 光盾破裂恢复施法者6%最大法力
        /// </summary>
        public const int LGTalentAttrPrompt32160 = 13816937;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201301-Prompt-322-6-0
        /// 有盾目标受到本人治疗提高4%
        /// </summary>
        public const int LGTalentAttrPrompt32260 = 1516977499;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201302-Prompt-323-6-0
        /// 有盾目标受到本人治疗提高8%
        /// </summary>
        public const int LGTalentAttrPrompt32360 = 1039746315;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201303-Prompt-324-6-0
        /// 有盾目标受到本人治疗提高12%
        /// </summary>
        public const int LGTalentAttrPrompt32460 = 609835307;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201304-Prompt-325-6-0
        /// 有盾目标受到本人治疗提高16%
        /// </summary>
        public const int LGTalentAttrPrompt32560 = 200026491;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201305-Prompt-326-6-0
        /// 有盾目标受到本人治疗提高20%
        /// </summary>
        public const int LGTalentAttrPrompt32660 = 2045183531;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201401-Prompt-327-6-0
        /// 8米内其他英雄生命跌破20%时获得其最大生命10%的护盾4秒，冷却25秒
        /// </summary>
        public const int LGTalentAttrPrompt32760 = 677486563;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201402-Prompt-328-6-0
        /// 8米内其他英雄生命跌破20%时获得其最大生命20%的护盾4秒，冷却25秒
        /// </summary>
        public const int LGTalentAttrPrompt32860 = 1796215845;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201501-Prompt-329-6-0
        /// 光盾被打破后生成半径4米庇护区6秒，友方英雄及建筑减伤20%，冷却22秒
        /// </summary>
        public const int LGTalentAttrPrompt32960 = 407581640;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210101-Prompt-330-6-0
        /// 治疗术治疗量提高4%
        /// </summary>
        public const int LGTalentAttrPrompt33060 = 38798816;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210102-Prompt-331-6-0
        /// 治疗术治疗量提高8%
        /// </summary>
        public const int LGTalentAttrPrompt33160 = 355963444;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210103-Prompt-332-6-0
        /// 治疗术治疗量提高12%
        /// </summary>
        public const int LGTalentAttrPrompt33260 = 1168977896;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210104-Prompt-333-6-0
        /// 治疗术治疗量提高16%
        /// </summary>
        public const int LGTalentAttrPrompt33360 = 1129706420;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210105-Prompt-334-6-0
        /// 治疗术治疗量提高20%
        /// </summary>
        public const int LGTalentAttrPrompt33460 = 1866608440;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210201-Prompt-335-6-0
        /// 治疗低于35%生命的英雄时治疗量提高8%
        /// </summary>
        public const int LGTalentAttrPrompt33560 = 978051320;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210202-Prompt-336-6-0
        /// 治疗低于35%生命的英雄时治疗量提高16%
        /// </summary>
        public const int LGTalentAttrPrompt33660 = 950238882;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210203-Prompt-337-6-0
        /// 治疗低于35%生命的英雄时治疗量提高24%
        /// </summary>
        public const int LGTalentAttrPrompt33760 = 1941592404;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210301-Prompt-338-6-0
        /// 生命输送消耗降低8%
        /// </summary>
        public const int LGTalentAttrPrompt33860 = 1452500502;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210302-Prompt-339-6-0
        /// 生命输送消耗降低16%
        /// </summary>
        public const int LGTalentAttrPrompt33960 = 510006262;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210401-Prompt-340-6-0
        /// 治疗暴击率增加2点
        /// </summary>
        public const int LGTalentAttrPrompt34060 = 897690062;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210402-Prompt-341-6-0
        /// 治疗暴击率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt34160 = 390716750;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210403-Prompt-342-6-0
        /// 治疗暴击率增加6点
        /// </summary>
        public const int LGTalentAttrPrompt34260 = 2118459134;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210501-Prompt-343-6-0
        /// 治疗术令目标减伤5%，持续3秒
        /// </summary>
        public const int LGTalentAttrPrompt34360 = 233032602;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210502-Prompt-344-6-0
        /// 治疗术令目标减伤10%，持续3秒
        /// </summary>
        public const int LGTalentAttrPrompt34460 = 1253154308;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210601-Prompt-345-6-0
        /// 生命输送每跳治疗提高3%
        /// </summary>
        public const int LGTalentAttrPrompt34560 = 811558559;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210602-Prompt-346-6-0
        /// 生命输送每跳治疗提高6%
        /// </summary>
        public const int LGTalentAttrPrompt34660 = 1672966321;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210603-Prompt-347-6-0
        /// 生命输送每跳治疗提高9%
        /// </summary>
        public const int LGTalentAttrPrompt34760 = 865904687;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210604-Prompt-348-6-0
        /// 生命输送每跳治疗提高12%
        /// </summary>
        public const int LGTalentAttrPrompt34860 = 711570565;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210605-Prompt-349-6-0
        /// 生命输送每跳治疗提高15%
        /// </summary>
        public const int LGTalentAttrPrompt34960 = 457338127;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210701-Prompt-350-6-0
        /// 治疗术有效治疗量的24%在4秒内分4次追加，重复刷新
        /// </summary>
        public const int LGTalentAttrPrompt35060 = 1978516828;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210801-Prompt-351-6-0
        /// 愈合总治疗比例增加6点
        /// </summary>
        public const int LGTalentAttrPrompt35160 = 1396753452;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210802-Prompt-352-6-0
        /// 愈合总治疗比例增加12点
        /// </summary>
        public const int LGTalentAttrPrompt35260 = 1958886942;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210803-Prompt-353-6-0
        /// 愈合总治疗比例增加18点
        /// </summary>
        public const int LGTalentAttrPrompt35360 = 645958224;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210901-Prompt-354-6-0
        /// 治疗其他英雄时治疗术效果提高3%
        /// </summary>
        public const int LGTalentAttrPrompt35460 = 585801938;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210902-Prompt-355-6-0
        /// 治疗其他英雄时治疗术效果提高6%
        /// </summary>
        public const int LGTalentAttrPrompt35560 = 623647218;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210903-Prompt-356-6-0
        /// 治疗其他英雄时治疗术效果提高9%
        /// </summary>
        public const int LGTalentAttrPrompt35660 = 246159354;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210904-Prompt-357-6-0
        /// 治疗其他英雄时治疗术效果提高12%
        /// </summary>
        public const int LGTalentAttrPrompt35760 = 2146006210;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2210905-Prompt-358-6-0
        /// 治疗其他英雄时治疗术效果提高15%
        /// </summary>
        public const int LGTalentAttrPrompt35860 = 690020650;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211001-Prompt-359-6-0
        /// 过量治疗的10%转为护盾，上限为目标最大生命10%，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt35960 = 1018471507;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211002-Prompt-360-6-0
        /// 过量治疗的20%转为护盾，上限为目标最大生命10%，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt36060 = 1102046000;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211003-Prompt-361-6-0
        /// 过量治疗的30%转为护盾，上限为目标最大生命10%，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt36160 = 1135981694;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211101-Prompt-362-6-0
        /// 生命输送额外跳跃1次，治疗量为上一跳65%，优先未命中的缺血英雄
        /// </summary>
        public const int LGTalentAttrPrompt36260 = 1348706400;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211201-Prompt-363-6-0
        /// 额外一跳比例增加8点
        /// </summary>
        public const int LGTalentAttrPrompt36360 = 1593597704;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211202-Prompt-364-6-0
        /// 额外一跳比例增加16点
        /// </summary>
        public const int LGTalentAttrPrompt36460 = 62592882;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211203-Prompt-365-6-0
        /// 额外一跳比例增加24点
        /// </summary>
        public const int LGTalentAttrPrompt36560 = 847344064;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211301-Prompt-366-6-0
        /// 8米内至少2名英雄低于半血时治疗提高4%
        /// </summary>
        public const int LGTalentAttrPrompt36660 = 479224050;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211302-Prompt-367-6-0
        /// 8米内至少2名英雄低于半血时治疗提高8%
        /// </summary>
        public const int LGTalentAttrPrompt36760 = 1162238558;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211303-Prompt-368-6-0
        /// 8米内至少2名英雄低于半血时治疗提高12%
        /// </summary>
        public const int LGTalentAttrPrompt36860 = 122530878;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211304-Prompt-369-6-0
        /// 8米内至少2名英雄低于半血时治疗提高16%
        /// </summary>
        public const int LGTalentAttrPrompt36960 = 1332827010;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211305-Prompt-370-6-0
        /// 8米内至少2名英雄低于半血时治疗提高20%
        /// </summary>
        public const int LGTalentAttrPrompt37060 = 955291497;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211401-Prompt-371-6-0
        /// 生命输送有效治疗至少3人时返还本次耗蓝15%
        /// </summary>
        public const int LGTalentAttrPrompt37160 = 1445944945;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211402-Prompt-372-6-0
        /// 生命输送有效治疗至少3人时返还本次耗蓝30%
        /// </summary>
        public const int LGTalentAttrPrompt37260 = 1121097627;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2211501-Prompt-373-6-0
        /// 8米内至少2名英雄低于40%生命时，为最多5名存活英雄各恢复18%最大生命，冷却45秒
        /// </summary>
        public const int LGTalentAttrPrompt37360 = 2023061642;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220101-Prompt-374-6-0
        /// 毒球术直接增伤4%
        /// </summary>
        public const int LGTalentAttrPrompt37460 = 839605391;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220102-Prompt-375-6-0
        /// 毒球术直接增伤8%
        /// </summary>
        public const int LGTalentAttrPrompt37560 = 140142931;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220103-Prompt-376-6-0
        /// 毒球术直接增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt37660 = 2146149955;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220104-Prompt-377-6-0
        /// 毒球术直接增伤16%
        /// </summary>
        public const int LGTalentAttrPrompt37760 = 512957407;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220105-Prompt-378-6-0
        /// 毒球术直接增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt37860 = 968713095;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220201-Prompt-379-6-0
        /// 毒球术降低目标暗抗3点，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt37960 = 1057176535;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220202-Prompt-380-6-0
        /// 毒球术降低目标暗抗6点，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt38060 = 207937928;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220203-Prompt-381-6-0
        /// 毒球术降低目标暗抗9点，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt38160 = 129615558;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220301-Prompt-382-6-0
        /// 伤害仇恨降低10%
        /// </summary>
        public const int LGTalentAttrPrompt38260 = 2050824680;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220302-Prompt-383-6-0
        /// 伤害仇恨降低20%
        /// </summary>
        public const int LGTalentAttrPrompt38360 = 1018112936;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220401-Prompt-384-6-0
        /// 毒球术暴击率增加2点
        /// </summary>
        public const int LGTalentAttrPrompt38460 = 646965937;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220402-Prompt-385-6-0
        /// 毒球术暴击率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt38560 = 666834529;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220403-Prompt-386-6-0
        /// 毒球术暴击率增加6点
        /// </summary>
        public const int LGTalentAttrPrompt38660 = 1869136213;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220501-Prompt-387-6-0
        /// 毒球术命中恢复1%最大法力，冷却3秒
        /// </summary>
        public const int LGTalentAttrPrompt38760 = 1740344561;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220502-Prompt-388-6-0
        /// 毒球术命中恢复2%最大法力，冷却3秒
        /// </summary>
        public const int LGTalentAttrPrompt38860 = 1232431515;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220601-Prompt-389-6-0
        /// 毒球术减速4%，持续2秒
        /// </summary>
        public const int LGTalentAttrPrompt38960 = 94861168;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220602-Prompt-390-6-0
        /// 毒球术减速8%，持续2秒
        /// </summary>
        public const int LGTalentAttrPrompt39060 = 1792941153;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220603-Prompt-391-6-0
        /// 毒球术减速12%，持续2秒
        /// </summary>
        public const int LGTalentAttrPrompt39160 = 1680200811;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220604-Prompt-392-6-0
        /// 毒球术减速16%，持续2秒
        /// </summary>
        public const int LGTalentAttrPrompt39260 = 1352541145;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220605-Prompt-393-6-0
        /// 毒球术减速20%，持续2秒
        /// </summary>
        public const int LGTalentAttrPrompt39360 = 1229143807;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220701-Prompt-394-6-0
        /// 毒球术附加5秒暗影伤害，每秒造成9%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt39460 = 669813155;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220801-Prompt-395-6-0
        /// 苦痛每跳增加2%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt39560 = 737446451;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220802-Prompt-396-6-0
        /// 苦痛每跳增加4%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt39660 = 1681461141;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220803-Prompt-397-6-0
        /// 苦痛每跳增加6%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt39760 = 1958628291;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220901-Prompt-398-6-0
        /// 毒球术使敌人对建筑和英雄伤害降低2%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt39860 = 1874732317;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220902-Prompt-399-6-0
        /// 毒球术使敌人对建筑和英雄伤害降低4%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt39960 = 1677263469;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220903-Prompt-400-6-0
        /// 毒球术使敌人对建筑和英雄伤害降低6%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt40060 = 68107479;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220904-Prompt-401-6-0
        /// 毒球术使敌人对建筑和英雄伤害降低8%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt40160 = 93031515;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2220905-Prompt-402-6-0
        /// 毒球术使敌人对建筑和英雄伤害降低10%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt40260 = 827493843;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221001-Prompt-403-6-0
        /// 毒球术命中后6秒内下一次治疗术耗蓝降低10%
        /// </summary>
        public const int LGTalentAttrPrompt40360 = 1900568578;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221002-Prompt-404-6-0
        /// 毒球术命中后6秒内下一次治疗术耗蓝降低20%
        /// </summary>
        public const int LGTalentAttrPrompt40460 = 125980808;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221003-Prompt-405-6-0
        /// 毒球术命中后6秒内下一次治疗术耗蓝降低30%
        /// </summary>
        public const int LGTalentAttrPrompt40560 = 1763182726;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221101-Prompt-406-6-0
        /// 毒球术直接实伤的25%治疗8米内生命比例最低的英雄，单次上限为目标最大生命5%
        /// </summary>
        public const int LGTalentAttrPrompt40660 = 1798170428;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221201-Prompt-407-6-0
        /// 赎罪转化比例增加5点，上限不变
        /// </summary>
        public const int LGTalentAttrPrompt40760 = 1682539856;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221202-Prompt-408-6-0
        /// 赎罪转化比例增加10点，上限不变
        /// </summary>
        public const int LGTalentAttrPrompt40860 = 878516846;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221203-Prompt-409-6-0
        /// 赎罪转化比例增加15点，上限不变
        /// </summary>
        public const int LGTalentAttrPrompt40960 = 1786662164;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221301-Prompt-410-6-0
        /// 毒球术对本人苦痛目标增伤4%
        /// </summary>
        public const int LGTalentAttrPrompt41060 = 1912858865;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221302-Prompt-411-6-0
        /// 毒球术对本人苦痛目标增伤8%
        /// </summary>
        public const int LGTalentAttrPrompt41160 = 333072541;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221303-Prompt-412-6-0
        /// 毒球术对本人苦痛目标增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt41260 = 13502593;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221304-Prompt-413-6-0
        /// 毒球术对本人苦痛目标增伤16%
        /// </summary>
        public const int LGTalentAttrPrompt41360 = 1924337045;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221305-Prompt-414-6-0
        /// 毒球术对本人苦痛目标增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt41460 = 1456098641;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221401-Prompt-415-6-0
        /// 苦痛目标死亡时，6米内生命比例最低的2名英雄各恢复3%最大生命，冷却6秒
        /// </summary>
        public const int LGTalentAttrPrompt41560 = 506029357;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221402-Prompt-416-6-0
        /// 苦痛目标死亡时，6米内生命比例最低的2名英雄各恢复6%最大生命，冷却6秒
        /// </summary>
        public const int LGTalentAttrPrompt41660 = 1572700019;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2221501-Prompt-417-6-0
        /// 苦痛每跳也触发15%转化的赎罪，毒球术直接命中的赎罪额外治疗第2名英雄，治疗量减半
        /// </summary>
        public const int LGTalentAttrPrompt41760 = 733858782;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300101-Prompt-418-6-0
        /// 双剑刺杀命中率增加2点
        /// </summary>
        public const int LGTalentAttrPrompt41860 = 1241202453;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300102-Prompt-419-6-0
        /// 双剑刺杀命中率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt41960 = 796935841;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300103-Prompt-420-6-0
        /// 双剑刺杀命中率增加6点
        /// </summary>
        public const int LGTalentAttrPrompt42060 = 638512552;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300104-Prompt-421-6-0
        /// 双剑刺杀命中率增加8点
        /// </summary>
        public const int LGTalentAttrPrompt42160 = 361810524;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300105-Prompt-422-6-0
        /// 双剑刺杀命中率增加10点
        /// </summary>
        public const int LGTalentAttrPrompt42260 = 1123850072;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300201-Prompt-423-6-0
        /// 双剑刺杀增伤5%
        /// </summary>
        public const int LGTalentAttrPrompt42360 = 631881664;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300202-Prompt-424-6-0
        /// 双剑刺杀增伤10%
        /// </summary>
        public const int LGTalentAttrPrompt42460 = 883549798;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300203-Prompt-425-6-0
        /// 双剑刺杀增伤15%
        /// </summary>
        public const int LGTalentAttrPrompt42560 = 106624092;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300301-Prompt-426-6-0
        /// 追击低于30%生命敌人时移速提高10%
        /// </summary>
        public const int LGTalentAttrPrompt42660 = 2078340306;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300302-Prompt-427-6-0
        /// 追击低于30%生命敌人时移速提高20%
        /// </summary>
        public const int LGTalentAttrPrompt42760 = 208800954;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300401-Prompt-428-6-0
        /// 绞喉附加6秒流血，每秒造成3%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt42860 = 996220559;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300402-Prompt-429-6-0
        /// 绞喉附加6秒流血，每秒造成6%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt42960 = 25300519;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300403-Prompt-430-6-0
        /// 绞喉附加6秒流血，每秒造成9%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt43060 = 1581581496;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300501-Prompt-431-6-0
        /// 怒斩对低于30%生命目标增伤15%
        /// </summary>
        public const int LGTalentAttrPrompt43160 = 828346152;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300502-Prompt-432-6-0
        /// 怒斩对低于30%生命目标增伤30%
        /// </summary>
        public const int LGTalentAttrPrompt43260 = 66795910;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300701-Prompt-438-6-0
        /// 乱砍直接命中叠1层毒，最多3层，每层每秒造成5%攻击伤害，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt43860 = 1847578969;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300801-Prompt-439-6-0
        /// 每层毒每跳增加1%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt43960 = 910927217;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300802-Prompt-440-6-0
        /// 每层毒每跳增加2%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt44060 = 1219243230;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300803-Prompt-441-6-0
        /// 每层毒每跳增加3%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt44160 = 1957321276;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300901-Prompt-442-6-0
        /// 对流血或中毒目标直接增伤3%
        /// </summary>
        public const int LGTalentAttrPrompt44260 = 442373666;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300902-Prompt-443-6-0
        /// 对流血或中毒目标直接增伤6%
        /// </summary>
        public const int LGTalentAttrPrompt44360 = 2091247898;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300903-Prompt-444-6-0
        /// 对流血或中毒目标直接增伤9%
        /// </summary>
        public const int LGTalentAttrPrompt44460 = 767006842;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300904-Prompt-445-6-0
        /// 对流血或中毒目标直接增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt44560 = 1589923322;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2300905-Prompt-446-6-0
        /// 对流血或中毒目标直接增伤15%
        /// </summary>
        public const int LGTalentAttrPrompt44660 = 12476586;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301001-Prompt-447-6-0
        /// 绞喉降低目标受治疗量15%，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt44760 = 782180059;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301002-Prompt-448-6-0
        /// 绞喉降低目标受治疗量30%，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt44860 = 1019661145;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301003-Prompt-449-6-0
        /// 绞喉降低目标受治疗量45%，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt44960 = 2128559843;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301101-Prompt-450-6-0
        /// 双剑刺杀消耗本人全部毒层，每层追加30%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt45060 = 1445983406;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301201-Prompt-451-6-0
        /// 毒爆每层增加6%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt45160 = 253094114;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301202-Prompt-452-6-0
        /// 毒爆每层增加12%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt45260 = 2108179552;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301203-Prompt-453-6-0
        /// 毒爆每层增加18%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt45360 = 1930727026;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301301-Prompt-454-6-0
        /// 对低于25%生命敌人的近战暴击倍率增加8点
        /// </summary>
        public const int LGTalentAttrPrompt45460 = 2033017176;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301302-Prompt-455-6-0
        /// 对低于25%生命敌人的近战暴击倍率增加16点
        /// </summary>
        public const int LGTalentAttrPrompt45560 = 1395562480;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301303-Prompt-456-6-0
        /// 对低于25%生命敌人的近战暴击倍率增加24点
        /// </summary>
        public const int LGTalentAttrPrompt45660 = 976234716;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301304-Prompt-457-6-0
        /// 对低于25%生命敌人的近战暴击倍率增加32点
        /// </summary>
        public const int LGTalentAttrPrompt45760 = 369929012;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301305-Prompt-458-6-0
        /// 对低于25%生命敌人的近战暴击倍率增加40点
        /// </summary>
        public const int LGTalentAttrPrompt45860 = 229416976;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301401-Prompt-459-6-0
        /// 击杀后双剑刺杀剩余冷却减少2秒
        /// </summary>
        public const int LGTalentAttrPrompt45960 = 1093362304;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301402-Prompt-460-6-0
        /// 击杀后双剑刺杀剩余冷却减少4秒
        /// </summary>
        public const int LGTalentAttrPrompt46060 = 1497637663;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301501-Prompt-461-6-0
        /// 满层毒爆后保留1层毒，目标低于30%生命时追加120%攻击伤害，附伤冷却6秒
        /// </summary>
        public const int LGTalentAttrPrompt46160 = 523822370;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310101-Prompt-462-6-0
        /// 乱砍增伤4%
        /// </summary>
        public const int LGTalentAttrPrompt46260 = 1141136277;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310102-Prompt-463-6-0
        /// 乱砍增伤8%
        /// </summary>
        public const int LGTalentAttrPrompt46360 = 195476901;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310103-Prompt-464-6-0
        /// 乱砍增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt46460 = 770003417;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310104-Prompt-465-6-0
        /// 乱砍增伤16%
        /// </summary>
        public const int LGTalentAttrPrompt46560 = 797140729;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310105-Prompt-466-6-0
        /// 乱砍增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt46660 = 1137897741;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310301-Prompt-470-6-0
        /// 被近战命中时有5%概率减免本次一半伤害
        /// </summary>
        public const int LGTalentAttrPrompt47060 = 376228912;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310302-Prompt-471-6-0
        /// 被近战命中时有10%概率减免本次一半伤害
        /// </summary>
        public const int LGTalentAttrPrompt47160 = 269341888;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310401-Prompt-472-6-0
        /// 猛击增伤6%
        /// </summary>
        public const int LGTalentAttrPrompt47260 = 175019157;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310402-Prompt-473-6-0
        /// 猛击增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt47360 = 1839502149;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310403-Prompt-474-6-0
        /// 猛击增伤18%
        /// </summary>
        public const int LGTalentAttrPrompt47460 = 988189041;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310501-Prompt-475-6-0
        /// 狂风斩最大命中数增加1
        /// </summary>
        public const int LGTalentAttrPrompt47560 = 268683901;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310502-Prompt-476-6-0
        /// 狂风斩最大命中数增加2
        /// </summary>
        public const int LGTalentAttrPrompt47660 = 2071975843;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310601-Prompt-477-6-0
        /// 近战命中率增加1点
        /// </summary>
        public const int LGTalentAttrPrompt47760 = 598214776;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310602-Prompt-478-6-0
        /// 近战命中率增加2点
        /// </summary>
        public const int LGTalentAttrPrompt47860 = 541140294;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310603-Prompt-479-6-0
        /// 近战命中率增加3点
        /// </summary>
        public const int LGTalentAttrPrompt47960 = 1734451220;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310604-Prompt-480-6-0
        /// 近战命中率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt48060 = 494296931;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310605-Prompt-481-6-0
        /// 近战命中率增加5点
        /// </summary>
        public const int LGTalentAttrPrompt48160 = 724630413;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310701-Prompt-482-6-0
        /// 乱砍每次施放命中得1点连击，最多3点。双剑刺杀命中消耗全部，每点增伤15%，脱战6秒清空
        /// </summary>
        public const int LGTalentAttrPrompt48260 = 620601165;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310801-Prompt-483-6-0
        /// 乱砍每次首次暴击有30%概率额外获得1点连击
        /// </summary>
        public const int LGTalentAttrPrompt48360 = 723850801;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310802-Prompt-484-6-0
        /// 乱砍每次首次暴击有60%概率额外获得1点连击
        /// </summary>
        public const int LGTalentAttrPrompt48460 = 721413647;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310803-Prompt-485-6-0
        /// 乱砍每次首次暴击有90%概率额外获得1点连击
        /// </summary>
        public const int LGTalentAttrPrompt48560 = 583300673;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310901-Prompt-486-6-0
        /// 狂风斩增伤4%
        /// </summary>
        public const int LGTalentAttrPrompt48660 = 1334885503;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310902-Prompt-487-6-0
        /// 狂风斩增伤8%
        /// </summary>
        public const int LGTalentAttrPrompt48760 = 1701086531;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310903-Prompt-488-6-0
        /// 狂风斩增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt48860 = 1621779499;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310904-Prompt-489-6-0
        /// 狂风斩增伤16%
        /// </summary>
        public const int LGTalentAttrPrompt48960 = 1025256663;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2310905-Prompt-490-6-0
        /// 狂风斩增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt49060 = 1413157664;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311001-Prompt-491-6-0
        /// 猛击后4秒内下一次双剑刺杀对该目标增伤8%
        /// </summary>
        public const int LGTalentAttrPrompt49160 = 1405848593;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311002-Prompt-492-6-0
        /// 猛击后4秒内下一次双剑刺杀对该目标增伤16%
        /// </summary>
        public const int LGTalentAttrPrompt49260 = 1459895727;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311003-Prompt-493-6-0
        /// 猛击后4秒内下一次双剑刺杀对该目标增伤24%
        /// </summary>
        public const int LGTalentAttrPrompt49360 = 1526406245;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311101-Prompt-494-6-0
        /// 消耗3点连击后5秒内，单体近战命中向3米内另一敌人复制35%实伤，冷却10秒
        /// </summary>
        public const int LGTalentAttrPrompt49460 = 1883805475;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311201-Prompt-495-6-0
        /// 乱舞复制比例增加5点
        /// </summary>
        public const int LGTalentAttrPrompt49560 = 1181910827;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311202-Prompt-496-6-0
        /// 乱舞复制比例增加10点
        /// </summary>
        public const int LGTalentAttrPrompt49660 = 1284385825;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311203-Prompt-497-6-0
        /// 乱舞复制比例增加15点
        /// </summary>
        public const int LGTalentAttrPrompt49760 = 1490362319;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311301-Prompt-498-6-0
        /// 连续命中同一目标3次时攻击提高3%，持续5秒，不叠加
        /// </summary>
        public const int LGTalentAttrPrompt49860 = 1999794741;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311302-Prompt-499-6-0
        /// 连续命中同一目标3次时攻击提高6%，持续5秒，不叠加
        /// </summary>
        public const int LGTalentAttrPrompt49960 = 913707361;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311303-Prompt-500-6-0
        /// 连续命中同一目标3次时攻击提高9%，持续5秒，不叠加
        /// </summary>
        public const int LGTalentAttrPrompt50060 = 500054797;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311304-Prompt-501-6-0
        /// 连续命中同一目标3次时攻击提高12%，持续5秒，不叠加
        /// </summary>
        public const int LGTalentAttrPrompt50160 = 1522314813;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311305-Prompt-502-6-0
        /// 连续命中同一目标3次时攻击提高15%，持续5秒，不叠加
        /// </summary>
        public const int LGTalentAttrPrompt50260 = 1700334389;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311401-Prompt-503-6-0
        /// 消耗3点连击有50%概率返还1点，冷却6秒
        /// </summary>
        public const int LGTalentAttrPrompt50360 = 721733389;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311402-Prompt-504-6-0
        /// 消耗3点连击有100%概率返还1点，冷却6秒
        /// </summary>
        public const int LGTalentAttrPrompt50460 = 2015398579;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2311501-Prompt-505-6-0
        /// 乱舞额外波及1人，期间狂风斩每次命中至少2人可获得1点连击
        /// </summary>
        public const int LGTalentAttrPrompt50560 = 624343866;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320101-Prompt-506-6-0
        /// 对每名敌人首次近战直接伤害提高6%，同目标冷却10秒
        /// </summary>
        public const int LGTalentAttrPrompt50660 = 1009865803;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320102-Prompt-507-6-0
        /// 对每名敌人首次近战直接伤害提高12%，同目标冷却10秒
        /// </summary>
        public const int LGTalentAttrPrompt50760 = 646318375;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320103-Prompt-508-6-0
        /// 对每名敌人首次近战直接伤害提高18%，同目标冷却10秒
        /// </summary>
        public const int LGTalentAttrPrompt50860 = 423429603;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320104-Prompt-509-6-0
        /// 对每名敌人首次近战直接伤害提高24%，同目标冷却10秒
        /// </summary>
        public const int LGTalentAttrPrompt50960 = 1207419487;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320105-Prompt-510-6-0
        /// 对每名敌人首次近战直接伤害提高30%，同目标冷却10秒
        /// </summary>
        public const int LGTalentAttrPrompt51060 = 2019645460;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320201-Prompt-511-6-0
        /// 追击速度提高5%，不影响手动移动
        /// </summary>
        public const int LGTalentAttrPrompt51160 = 1956843272;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320202-Prompt-512-6-0
        /// 追击速度提高10%，不影响手动移动
        /// </summary>
        public const int LGTalentAttrPrompt51260 = 1777055494;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320203-Prompt-513-6-0
        /// 追击速度提高15%，不影响手动移动
        /// </summary>
        public const int LGTalentAttrPrompt51360 = 244571140;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320301-Prompt-514-6-0
        /// 直接伤害仇恨降低12%
        /// </summary>
        public const int LGTalentAttrPrompt51460 = 149153058;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320302-Prompt-515-6-0
        /// 直接伤害仇恨降低24%
        /// </summary>
        public const int LGTalentAttrPrompt51560 = 1835974286;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320401-Prompt-516-6-0
        /// 闪避后4秒内下一次近战增伤8%
        /// </summary>
        public const int LGTalentAttrPrompt51660 = 611497047;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320402-Prompt-517-6-0
        /// 闪避后4秒内下一次近战增伤16%
        /// </summary>
        public const int LGTalentAttrPrompt51760 = 95022555;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320403-Prompt-518-6-0
        /// 闪避后4秒内下一次近战增伤24%
        /// </summary>
        public const int LGTalentAttrPrompt51860 = 863436543;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320501-Prompt-519-6-0
        /// 攻击正在追击其他英雄的敌人增伤6%
        /// </summary>
        public const int LGTalentAttrPrompt51960 = 733347983;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320502-Prompt-520-6-0
        /// 攻击正在追击其他英雄的敌人增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt52060 = 1947222672;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320601-Prompt-521-6-0
        /// 对生命高于70%的目标暴击率增加2点
        /// </summary>
        public const int LGTalentAttrPrompt52160 = 2077028891;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320602-Prompt-522-6-0
        /// 对生命高于70%的目标暴击率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt52260 = 767741521;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320603-Prompt-523-6-0
        /// 对生命高于70%的目标暴击率增加6点
        /// </summary>
        public const int LGTalentAttrPrompt52360 = 404806859;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320604-Prompt-524-6-0
        /// 对生命高于70%的目标暴击率增加8点
        /// </summary>
        public const int LGTalentAttrPrompt52460 = 824381557;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320605-Prompt-525-6-0
        /// 对生命高于70%的目标暴击率增加10点
        /// </summary>
        public const int LGTalentAttrPrompt52560 = 778710843;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320701-Prompt-526-6-0
        /// 仇恨第一且附近有其他存活英雄时，在该敌人上的仇恨降低35%，冷却15秒
        /// </summary>
        public const int LGTalentAttrPrompt52660 = 1985225979;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320801-Prompt-527-6-0
        /// 佯攻冷却缩短2秒
        /// </summary>
        public const int LGTalentAttrPrompt52760 = 1183618771;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320802-Prompt-528-6-0
        /// 佯攻冷却缩短4秒
        /// </summary>
        public const int LGTalentAttrPrompt52860 = 1515801297;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320803-Prompt-529-6-0
        /// 佯攻冷却缩短6秒
        /// </summary>
        public const int LGTalentAttrPrompt52960 = 1137875663;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320901-Prompt-530-6-0
        /// 位于目标背后120度扇区时直接增伤5%
        /// </summary>
        public const int LGTalentAttrPrompt53060 = 443536002;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320902-Prompt-531-6-0
        /// 位于目标背后120度扇区时直接增伤10%
        /// </summary>
        public const int LGTalentAttrPrompt53160 = 67761606;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320903-Prompt-532-6-0
        /// 位于目标背后120度扇区时直接增伤15%
        /// </summary>
        public const int LGTalentAttrPrompt53260 = 2065912602;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320904-Prompt-533-6-0
        /// 位于目标背后120度扇区时直接增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt53360 = 1730256350;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2320905-Prompt-534-6-0
        /// 位于目标背后120度扇区时直接增伤25%
        /// </summary>
        public const int LGTalentAttrPrompt53460 = 941865394;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321001-Prompt-535-6-0
        /// 生命跌破30%时闪避率增加8点，持续4秒，冷却25秒
        /// </summary>
        public const int LGTalentAttrPrompt53560 = 1330890619;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321002-Prompt-536-6-0
        /// 生命跌破30%时闪避率增加16点，持续4秒，冷却25秒
        /// </summary>
        public const int LGTalentAttrPrompt53660 = 2077064681;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321003-Prompt-537-6-0
        /// 生命跌破30%时闪避率增加24点，持续4秒，冷却25秒
        /// </summary>
        public const int LGTalentAttrPrompt53760 = 1358056131;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321101-Prompt-538-6-0
        /// 自动救援时沿合法路径快速接近攻击队友的敌人，最多5米，冷却12秒。手动输入立即取消
        /// </summary>
        public const int LGTalentAttrPrompt53860 = 2005766433;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321201-Prompt-539-6-0
        /// 暗影步抵达后3秒内下一次近战增伤10%
        /// </summary>
        public const int LGTalentAttrPrompt53960 = 1228066341;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321202-Prompt-540-6-0
        /// 暗影步抵达后3秒内下一次近战增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt54060 = 1731969170;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321203-Prompt-541-6-0
        /// 暗影步抵达后3秒内下一次近战增伤30%
        /// </summary>
        public const int LGTalentAttrPrompt54160 = 1943493556;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321301-Prompt-542-6-0
        /// 命中正在伤害友军的目标使其伤害降低2%，持续3秒
        /// </summary>
        public const int LGTalentAttrPrompt54260 = 1645731514;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321302-Prompt-543-6-0
        /// 命中正在伤害友军的目标使其伤害降低4%，持续3秒
        /// </summary>
        public const int LGTalentAttrPrompt54360 = 545766562;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321303-Prompt-544-6-0
        /// 命中正在伤害友军的目标使其伤害降低6%，持续3秒
        /// </summary>
        public const int LGTalentAttrPrompt54460 = 1883636342;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321304-Prompt-545-6-0
        /// 命中正在伤害友军的目标使其伤害降低8%，持续3秒
        /// </summary>
        public const int LGTalentAttrPrompt54560 = 1253459038;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321305-Prompt-546-6-0
        /// 命中正在伤害友军的目标使其伤害降低10%，持续3秒
        /// </summary>
        public const int LGTalentAttrPrompt54660 = 600690770;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321401-Prompt-547-6-0
        /// 击杀后暗影步剩余冷却减少3秒
        /// </summary>
        public const int LGTalentAttrPrompt54760 = 604223794;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321402-Prompt-548-6-0
        /// 击杀后暗影步剩余冷却减少6秒
        /// </summary>
        public const int LGTalentAttrPrompt54860 = 1825615096;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2321501-Prompt-549-6-0
        /// 击杀后6秒内下一次双剑刺杀追加120%攻击伤害，本次攻击不产生仇恨，冷却10秒
        /// </summary>
        public const int LGTalentAttrPrompt54960 = 1081294681;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400101-Prompt-550-6-0
        /// 猎人及战兽最大生命提高3%
        /// </summary>
        public const int LGTalentAttrPrompt55060 = 2092819663;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400102-Prompt-551-6-0
        /// 猎人及战兽最大生命提高6%
        /// </summary>
        public const int LGTalentAttrPrompt55160 = 1329515071;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400103-Prompt-552-6-0
        /// 猎人及战兽最大生命提高9%
        /// </summary>
        public const int LGTalentAttrPrompt55260 = 2026958147;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400104-Prompt-553-6-0
        /// 猎人及战兽最大生命提高12%
        /// </summary>
        public const int LGTalentAttrPrompt55360 = 472406923;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400105-Prompt-554-6-0
        /// 猎人及战兽最大生命提高15%
        /// </summary>
        public const int LGTalentAttrPrompt55460 = 1998650279;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400201-Prompt-555-6-0
        /// 猎人及战兽追击速度提高4%
        /// </summary>
        public const int LGTalentAttrPrompt55560 = 888585859;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400202-Prompt-556-6-0
        /// 猎人及战兽追击速度提高8%
        /// </summary>
        public const int LGTalentAttrPrompt55660 = 518308761;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400203-Prompt-557-6-0
        /// 猎人及战兽追击速度提高12%
        /// </summary>
        public const int LGTalentAttrPrompt55760 = 1738944651;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400301-Prompt-558-6-0
        /// 猎人持续伤害减免10%
        /// </summary>
        public const int LGTalentAttrPrompt55860 = 658922593;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400302-Prompt-559-6-0
        /// 猎人持续伤害减免20%
        /// </summary>
        public const int LGTalentAttrPrompt55960 = 1756797077;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400401-Prompt-560-6-0
        /// 射击命中后猎人及战兽对该目标增伤3%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt56060 = 536912353;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400402-Prompt-561-6-0
        /// 射击命中后猎人及战兽对该目标增伤6%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt56160 = 676903789;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400403-Prompt-562-6-0
        /// 射击命中后猎人及战兽对该目标增伤9%，持续4秒
        /// </summary>
        public const int LGTalentAttrPrompt56260 = 728519661;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400501-Prompt-563-6-0
        /// 猎人和战兽防御提高6%
        /// </summary>
        public const int LGTalentAttrPrompt56360 = 660457901;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400502-Prompt-564-6-0
        /// 猎人和战兽防御提高12%
        /// </summary>
        public const int LGTalentAttrPrompt56460 = 2108641371;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400601-Prompt-565-6-0
        /// 猎人及战兽直接暴击率增加1点
        /// </summary>
        public const int LGTalentAttrPrompt56560 = 1050428976;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400602-Prompt-566-6-0
        /// 猎人及战兽直接暴击率增加2点
        /// </summary>
        public const int LGTalentAttrPrompt56660 = 262929470;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400603-Prompt-567-6-0
        /// 猎人及战兽直接暴击率增加3点
        /// </summary>
        public const int LGTalentAttrPrompt56760 = 1586706796;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400604-Prompt-568-6-0
        /// 猎人及战兽直接暴击率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt56860 = 2086695966;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400605-Prompt-569-6-0
        /// 猎人及战兽直接暴击率增加5点
        /// </summary>
        public const int LGTalentAttrPrompt56960 = 550758328;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400701-Prompt-570-6-0
        /// 召唤1只守卫兽，继承主人45%最大生命、35%攻击、60%防御，跟随并攻击主人目标，死亡30秒后重返，仅持弓有效
        /// </summary>
        public const int LGTalentAttrPrompt57060 = 1017420591;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400801-Prompt-571-6-0
        /// 战兽最大生命继承比例增加5点
        /// </summary>
        public const int LGTalentAttrPrompt57160 = 1914866027;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400802-Prompt-572-6-0
        /// 战兽最大生命继承比例增加10点
        /// </summary>
        public const int LGTalentAttrPrompt57260 = 894202929;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400803-Prompt-573-6-0
        /// 战兽最大生命继承比例增加15点
        /// </summary>
        public const int LGTalentAttrPrompt57360 = 790326539;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400901-Prompt-574-6-0
        /// 战兽普攻增伤6%
        /// </summary>
        public const int LGTalentAttrPrompt57460 = 298842449;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400902-Prompt-575-6-0
        /// 战兽普攻增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt57560 = 777549485;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400903-Prompt-576-6-0
        /// 战兽普攻增伤18%
        /// </summary>
        public const int LGTalentAttrPrompt57660 = 1881709293;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400904-Prompt-577-6-0
        /// 战兽普攻增伤24%
        /// </summary>
        public const int LGTalentAttrPrompt57760 = 421839209;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2400905-Prompt-578-6-0
        /// 战兽普攻增伤30%
        /// </summary>
        public const int LGTalentAttrPrompt57860 = 621324753;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401001-Prompt-579-6-0
        /// 战兽脱战后每秒回复3%最大生命
        /// </summary>
        public const int LGTalentAttrPrompt57960 = 601258304;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401002-Prompt-580-6-0
        /// 战兽脱战后每秒回复6%最大生命
        /// </summary>
        public const int LGTalentAttrPrompt58060 = 1040740915;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401003-Prompt-581-6-0
        /// 战兽脱战后每秒回复9%最大生命
        /// </summary>
        public const int LGTalentAttrPrompt58160 = 1328976401;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401101-Prompt-582-6-0
        /// 主人遭近战攻击时战兽嘲讽攻击者3秒并获得自身最大生命15%护盾4秒，冷却12秒
        /// </summary>
        public const int LGTalentAttrPrompt58260 = 896580575;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401201-Prompt-583-6-0
        /// 护主冷却缩短1秒
        /// </summary>
        public const int LGTalentAttrPrompt58360 = 850556507;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401202-Prompt-584-6-0
        /// 护主冷却缩短2秒
        /// </summary>
        public const int LGTalentAttrPrompt58460 = 1789746825;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401203-Prompt-585-6-0
        /// 护主冷却缩短3秒
        /// </summary>
        public const int LGTalentAttrPrompt58560 = 1342112375;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401301-Prompt-586-6-0
        /// 战兽命中后主人对同一目标下一发射击增伤4%，保留4秒
        /// </summary>
        public const int LGTalentAttrPrompt58660 = 1940563685;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401302-Prompt-587-6-0
        /// 战兽命中后主人对同一目标下一发射击增伤8%，保留4秒
        /// </summary>
        public const int LGTalentAttrPrompt58760 = 1428082309;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401303-Prompt-588-6-0
        /// 战兽命中后主人对同一目标下一发射击增伤12%，保留4秒
        /// </summary>
        public const int LGTalentAttrPrompt58860 = 903591005;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401304-Prompt-589-6-0
        /// 战兽命中后主人对同一目标下一发射击增伤16%，保留4秒
        /// </summary>
        public const int LGTalentAttrPrompt58960 = 1348257533;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401305-Prompt-590-6-0
        /// 战兽命中后主人对同一目标下一发射击增伤20%，保留4秒
        /// </summary>
        public const int LGTalentAttrPrompt59060 = 31758026;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401401-Prompt-591-6-0
        /// 战兽重返时间缩短5秒
        /// </summary>
        public const int LGTalentAttrPrompt59160 = 1950284742;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401402-Prompt-592-6-0
        /// 战兽重返时间缩短10秒
        /// </summary>
        public const int LGTalentAttrPrompt59260 = 1109261804;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2401501-Prompt-593-6-0
        /// 主人与战兽连续命中同一目标共6次后，双方增伤30%，战兽免疫控制，持续8秒，冷却30秒
        /// </summary>
        public const int LGTalentAttrPrompt59360 = 446118317;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410101-Prompt-594-6-0
        /// 远程命中率增加1点，不扩大索敌
        /// </summary>
        public const int LGTalentAttrPrompt59460 = 23238266;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410102-Prompt-595-6-0
        /// 远程命中率增加2点，不扩大索敌
        /// </summary>
        public const int LGTalentAttrPrompt59560 = 1944518662;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410103-Prompt-596-6-0
        /// 远程命中率增加3点，不扩大索敌
        /// </summary>
        public const int LGTalentAttrPrompt59660 = 844881402;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410104-Prompt-597-6-0
        /// 远程命中率增加4点，不扩大索敌
        /// </summary>
        public const int LGTalentAttrPrompt59760 = 1671770438;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410105-Prompt-598-6-0
        /// 远程命中率增加5点，不扩大索敌
        /// </summary>
        public const int LGTalentAttrPrompt59860 = 1618168186;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410201-Prompt-599-6-0
        /// 瞄准射击增伤5%
        /// </summary>
        public const int LGTalentAttrPrompt59960 = 1347446570;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410202-Prompt-600-6-0
        /// 瞄准射击增伤10%
        /// </summary>
        public const int LGTalentAttrPrompt60060 = 1050873454;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410203-Prompt-601-6-0
        /// 瞄准射击增伤15%
        /// </summary>
        public const int LGTalentAttrPrompt60160 = 2114257376;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410301-Prompt-602-6-0
        /// 射击类技能耗蓝降低8%
        /// </summary>
        public const int LGTalentAttrPrompt60260 = 371554794;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410302-Prompt-603-6-0
        /// 射击类技能耗蓝降低16%
        /// </summary>
        public const int LGTalentAttrPrompt60360 = 1003640174;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410401-Prompt-604-6-0
        /// 远程暴击率增加2点
        /// </summary>
        public const int LGTalentAttrPrompt60460 = 1494604859;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410402-Prompt-605-6-0
        /// 远程暴击率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt60560 = 1839231199;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410403-Prompt-606-6-0
        /// 远程暴击率增加6点
        /// </summary>
        public const int LGTalentAttrPrompt60660 = 487054083;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410501-Prompt-607-6-0
        /// 站定1.5秒后远程直接增伤6%，移动清除
        /// </summary>
        public const int LGTalentAttrPrompt60760 = 664163339;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410502-Prompt-608-6-0
        /// 站定1.5秒后远程直接增伤12%，移动清除
        /// </summary>
        public const int LGTalentAttrPrompt60860 = 7314285;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410601-Prompt-609-6-0
        /// 射击忽略目标3%防御
        /// </summary>
        public const int LGTalentAttrPrompt60960 = 1103937170;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410602-Prompt-610-6-0
        /// 射击忽略目标6%防御
        /// </summary>
        public const int LGTalentAttrPrompt61060 = 1894083735;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410603-Prompt-611-6-0
        /// 射击忽略目标9%防御
        /// </summary>
        public const int LGTalentAttrPrompt61160 = 166837509;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410604-Prompt-612-6-0
        /// 射击忽略目标12%防御
        /// </summary>
        public const int LGTalentAttrPrompt61260 = 466558483;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410605-Prompt-613-6-0
        /// 射击忽略目标15%防御
        /// </summary>
        public const int LGTalentAttrPrompt61360 = 1724041277;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410701-Prompt-614-6-0
        /// 射击首次命中标记目标8秒，自身对其直接增伤12%。同时仅标记1人
        /// </summary>
        public const int LGTalentAttrPrompt61460 = 792386649;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410801-Prompt-615-6-0
        /// 标记持续时间延长2秒
        /// </summary>
        public const int LGTalentAttrPrompt61560 = 1128484021;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410802-Prompt-616-6-0
        /// 标记持续时间延长4秒
        /// </summary>
        public const int LGTalentAttrPrompt61660 = 1726468927;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410803-Prompt-617-6-0
        /// 标记持续时间延长6秒
        /// </summary>
        public const int LGTalentAttrPrompt61760 = 1660842705;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410901-Prompt-618-6-0
        /// 瞄准射击对标记目标暴击率增加4点
        /// </summary>
        public const int LGTalentAttrPrompt61860 = 1056712019;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410902-Prompt-619-6-0
        /// 瞄准射击对标记目标暴击率增加8点
        /// </summary>
        public const int LGTalentAttrPrompt61960 = 1143961071;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410903-Prompt-620-6-0
        /// 瞄准射击对标记目标暴击率增加12点
        /// </summary>
        public const int LGTalentAttrPrompt62060 = 1794766510;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410904-Prompt-621-6-0
        /// 瞄准射击对标记目标暴击率增加16点
        /// </summary>
        public const int LGTalentAttrPrompt62160 = 534016154;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2410905-Prompt-622-6-0
        /// 瞄准射击对标记目标暴击率增加20点
        /// </summary>
        public const int LGTalentAttrPrompt62260 = 595773006;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411001-Prompt-623-6-0
        /// 凝神射击命中后瞄准射击剩余冷却减少1秒，每次施放限一次
        /// </summary>
        public const int LGTalentAttrPrompt62360 = 96373711;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411002-Prompt-624-6-0
        /// 凝神射击命中后瞄准射击剩余冷却减少2秒，每次施放限一次
        /// </summary>
        public const int LGTalentAttrPrompt62460 = 850223425;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411003-Prompt-625-6-0
        /// 凝神射击命中后瞄准射击剩余冷却减少3秒，每次施放限一次
        /// </summary>
        public const int LGTalentAttrPrompt62560 = 708804119;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411101-Prompt-626-6-0
        /// 其他友方英雄对标记目标直接增伤8%，同类不叠加
        /// </summary>
        public const int LGTalentAttrPrompt62660 = 474911025;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411201-Prompt-627-6-0
        /// 报靶增伤比例增加2点
        /// </summary>
        public const int LGTalentAttrPrompt62760 = 1386193021;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411202-Prompt-628-6-0
        /// 报靶增伤比例增加4点
        /// </summary>
        public const int LGTalentAttrPrompt62860 = 1782520447;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411203-Prompt-629-6-0
        /// 报靶增伤比例增加6点
        /// </summary>
        public const int LGTalentAttrPrompt62960 = 2117723661;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411301-Prompt-630-6-0
        /// 瞄准射击对低于30%生命敌人追加15%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt63060 = 431953776;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411302-Prompt-631-6-0
        /// 瞄准射击对低于30%生命敌人追加30%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt63160 = 669255028;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411303-Prompt-632-6-0
        /// 瞄准射击对低于30%生命敌人追加45%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt63260 = 1208048812;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411304-Prompt-633-6-0
        /// 瞄准射击对低于30%生命敌人追加60%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt63360 = 355892080;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411305-Prompt-634-6-0
        /// 瞄准射击对低于30%生命敌人追加75%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt63460 = 1472268048;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411401-Prompt-635-6-0
        /// 标记目标死亡时将剩余标记转给3米内最近的合法目标，冷却4秒
        /// </summary>
        public const int LGTalentAttrPrompt63560 = 1364560340;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411402-Prompt-636-6-0
        /// 标记目标死亡时将剩余标记转给6米内最近的合法目标，冷却4秒
        /// </summary>
        public const int LGTalentAttrPrompt63660 = 1443485646;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2411501-Prompt-637-6-0
        /// 每第4次直接射击命中追加追踪箭造成110%攻击伤害。对标记目标再弹向4米内另一敌人，伤害减半
        /// </summary>
        public const int LGTalentAttrPrompt63760 = 526250199;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420101-Prompt-638-6-0
        /// 一箭穿心减速5%，持续3秒，同目标冷却5秒
        /// </summary>
        public const int LGTalentAttrPrompt63860 = 1500569958;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420102-Prompt-639-6-0
        /// 一箭穿心减速10%，持续3秒，同目标冷却5秒
        /// </summary>
        public const int LGTalentAttrPrompt63960 = 560853670;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420103-Prompt-640-6-0
        /// 一箭穿心减速15%，持续3秒，同目标冷却5秒
        /// </summary>
        public const int LGTalentAttrPrompt64060 = 230967463;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420104-Prompt-641-6-0
        /// 一箭穿心减速20%，持续3秒，同目标冷却5秒
        /// </summary>
        public const int LGTalentAttrPrompt64160 = 1486464279;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420105-Prompt-642-6-0
        /// 一箭穿心减速25%，持续3秒，同目标冷却5秒
        /// </summary>
        public const int LGTalentAttrPrompt64260 = 1679265971;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420301-Prompt-646-6-0
        /// 对正在攻击建筑的敌人直接射击增伤8%
        /// </summary>
        public const int LGTalentAttrPrompt64660 = 62658825;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420302-Prompt-647-6-0
        /// 对正在攻击建筑的敌人直接射击增伤16%
        /// </summary>
        public const int LGTalentAttrPrompt64760 = 2019303277;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420401-Prompt-648-6-0
        /// 对减速目标射击增伤5%
        /// </summary>
        public const int LGTalentAttrPrompt64860 = 1547643140;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420402-Prompt-649-6-0
        /// 对减速目标射击增伤10%
        /// </summary>
        public const int LGTalentAttrPrompt64960 = 135377624;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420403-Prompt-650-6-0
        /// 对减速目标射击增伤15%
        /// </summary>
        public const int LGTalentAttrPrompt65060 = 1921985227;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420501-Prompt-651-6-0
        /// 敌人进入2米内时自身移速提高10%，持续3秒，冷却10秒
        /// </summary>
        public const int LGTalentAttrPrompt65160 = 1027694015;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420502-Prompt-652-6-0
        /// 敌人进入2米内时自身移速提高20%，持续3秒，冷却10秒
        /// </summary>
        public const int LGTalentAttrPrompt65260 = 1353217065;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420601-Prompt-653-6-0
        /// 乱箭飞舞增伤4%
        /// </summary>
        public const int LGTalentAttrPrompt65360 = 1728389182;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420602-Prompt-654-6-0
        /// 乱箭飞舞增伤8%
        /// </summary>
        public const int LGTalentAttrPrompt65460 = 1942128704;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420603-Prompt-655-6-0
        /// 乱箭飞舞增伤12%
        /// </summary>
        public const int LGTalentAttrPrompt65560 = 13182650;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420604-Prompt-656-6-0
        /// 乱箭飞舞增伤16%
        /// </summary>
        public const int LGTalentAttrPrompt65660 = 262937688;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420605-Prompt-657-6-0
        /// 乱箭飞舞增伤20%
        /// </summary>
        public const int LGTalentAttrPrompt65760 = 1728785446;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420701-Prompt-658-6-0
        /// 首名进入自身6米内的敌人在脚下触发半径3米陷阱，区域减速30%，持续5秒，冷却16秒
        /// </summary>
        public const int LGTalentAttrPrompt65860 = 544753862;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420801-Prompt-659-6-0
        /// 陷阱减速幅度增加5点
        /// </summary>
        public const int LGTalentAttrPrompt65960 = 82503778;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420802-Prompt-660-6-0
        /// 陷阱减速幅度增加10点
        /// </summary>
        public const int LGTalentAttrPrompt66060 = 328133685;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420803-Prompt-661-6-0
        /// 陷阱减速幅度增加15点
        /// </summary>
        public const int LGTalentAttrPrompt66160 = 1350591091;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420901-Prompt-662-6-0
        /// 一箭穿心额外穿透1人，追加首目标实伤的15%，不能穿越场景阻挡
        /// </summary>
        public const int LGTalentAttrPrompt66260 = 87199317;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420902-Prompt-663-6-0
        /// 一箭穿心额外穿透1人，追加首目标实伤的30%，不能穿越场景阻挡
        /// </summary>
        public const int LGTalentAttrPrompt66360 = 715354289;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420903-Prompt-664-6-0
        /// 一箭穿心额外穿透1人，追加首目标实伤的45%，不能穿越场景阻挡
        /// </summary>
        public const int LGTalentAttrPrompt66460 = 542119113;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420904-Prompt-665-6-0
        /// 一箭穿心额外穿透1人，追加首目标实伤的60%，不能穿越场景阻挡
        /// </summary>
        public const int LGTalentAttrPrompt66560 = 1928923749;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2420905-Prompt-666-6-0
        /// 一箭穿心额外穿透1人，追加首目标实伤的75%，不能穿越场景阻挡
        /// </summary>
        public const int LGTalentAttrPrompt66660 = 945694493;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421001-Prompt-667-6-0
        /// 一箭穿心对已减速敌人定身0.4秒，首领免疫，冷却8秒
        /// </summary>
        public const int LGTalentAttrPrompt66760 = 727596188;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421002-Prompt-668-6-0
        /// 一箭穿心对已减速敌人定身0.8秒，首领免疫，冷却8秒
        /// </summary>
        public const int LGTalentAttrPrompt66860 = 306225654;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421003-Prompt-669-6-0
        /// 一箭穿心对已减速敌人定身1.2秒，首领免疫，冷却8秒
        /// </summary>
        public const int LGTalentAttrPrompt66960 = 882731768;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421101-Prompt-670-6-0
        /// 冰霜陷阱结束时对圈内最多5人造成100%攻击的火焰伤害
        /// </summary>
        public const int LGTalentAttrPrompt67060 = 1067334561;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421201-Prompt-671-6-0
        /// 爆炸陷阱追加20%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt67160 = 940514617;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421202-Prompt-672-6-0
        /// 爆炸陷阱追加40%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt67260 = 1047379043;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421203-Prompt-673-6-0
        /// 爆炸陷阱追加60%攻击伤害
        /// </summary>
        public const int LGTalentAttrPrompt67360 = 337754733;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421301-Prompt-674-6-0
        /// 4米内友方建筑受击时远程直接增伤4%，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt67460 = 1639922871;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421302-Prompt-675-6-0
        /// 4米内友方建筑受击时远程直接增伤8%，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt67560 = 1012799083;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421303-Prompt-676-6-0
        /// 4米内友方建筑受击时远程直接增伤12%，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt67660 = 469203743;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421304-Prompt-677-6-0
        /// 4米内友方建筑受击时远程直接增伤16%，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt67760 = 2077867859;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421305-Prompt-678-6-0
        /// 4米内友方建筑受击时远程直接增伤20%，持续5秒
        /// </summary>
        public const int LGTalentAttrPrompt67860 = 838580679;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421401-Prompt-679-6-0
        /// 冰霜陷阱冷却缩短2秒
        /// </summary>
        public const int LGTalentAttrPrompt67960 = 1532390555;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421402-Prompt-680-6-0
        /// 冰霜陷阱冷却缩短4秒
        /// </summary>
        public const int LGTalentAttrPrompt68060 = 1473875044;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2421501-Prompt-681-6-0
        /// 乱箭飞舞命中至少3名不同敌人时，在首个命中点生成额外冰霜陷阱，可爆炸，不消耗常规陷阱冷却，冷却18秒
        /// </summary>
        public const int LGTalentAttrPrompt68160 = 54006881;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2500101-Prompt-682-6-0
        /// 优先保护受袭队友，强制敌人攻击自己 3 秒。追平最高仇恨后额外获得攻击力 6 倍的仇恨，冷却 10 秒。
        /// </summary>
        public const int LGTalentAttrPrompt68260 = 887769186;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2500201-Prompt-683-6-0
        /// 首级学会盾牌格挡，持盾消耗 10 怒强化下一次格挡。每级常驻格挡率增加 2 个百分点。
        /// </summary>
        public const int LGTalentAttrPrompt68360 = 1686315214;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2500301-Prompt-688-6-0
        /// 战斗中也能冲锋。沿路径冲向 4 至 14 米内的敌人，眩晕 2 秒，获得 15 怒气，并额外建立攻击力 5 倍的仇恨。
        /// </summary>
        public const int LGTalentAttrPrompt68860 = 841057142;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2500401-Prompt-689-6-0
        /// 每级提高 2% 装备护甲，适合承受连续物理攻击。
        /// </summary>
        public const int LGTalentAttrPrompt68960 = 197331066;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2500501-Prompt-694-6-0
        /// 首级消耗 15 怒削弱护甲，最多叠 5 层。每升一级少耗 1 怒，满级消耗 11 怒。
        /// </summary>
        public const int LGTalentAttrPrompt69460 = 650645521;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2500601-Prompt-699-6-0
        /// 英勇攻击额外命中 3 米内最多 2 个敌人，优先攻击仇恨失控或不稳的目标，造成 40% 伤害和 4 倍伤害仇恨。
        /// </summary>
        public const int LGTalentAttrPrompt69960 = 490325045;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2500602-Prompt-700-6-0
        /// 英勇攻击额外命中 3 米内最多 2 个敌人，优先攻击仇恨失控或不稳的目标，造成 50% 伤害和 4 倍伤害仇恨。
        /// </summary>
        public const int LGTalentAttrPrompt70060 = 1268613667;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2500603-Prompt-701-6-0
        /// 英勇攻击额外命中 3 米内最多 2 个敌人，优先攻击仇恨失控或不稳的目标，造成 60% 伤害和 4 倍伤害仇恨。
        /// </summary>
        public const int LGTalentAttrPrompt70160 = 1125665173;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2500604-Prompt-702-6-0
        /// 英勇攻击额外命中 3 米内最多 2 个敌人，优先攻击仇恨失控或不稳的目标，造成 70% 伤害和 4 倍伤害仇恨。
        /// </summary>
        public const int LGTalentAttrPrompt70260 = 1968409427;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2500605-Prompt-703-6-0
        /// 英勇攻击额外命中 3 米内最多 2 个敌人，优先攻击仇恨失控或不稳的目标，造成 80% 伤害和 4 倍伤害仇恨。
        /// </summary>
        public const int LGTalentAttrPrompt70360 = 1975205441;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2500701-Prompt-704-6-0
        /// 强制 6 米内可嘲讽敌人攻击自己 6 秒，额外建立攻击力 3 倍的仇恨。可自动救援或手动释放，冷却 60 秒。
        /// </summary>
        public const int LGTalentAttrPrompt70460 = 1897837449;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2500801-Prompt-705-6-0
        /// 每级提高 3% 常规仇恨，满级提高 15%。不增加强制攻击时间。
        /// </summary>
        public const int LGTalentAttrPrompt70560 = 355384565;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2500901-Prompt-710-6-0
        /// 格挡、招架或闪避后消耗 5 怒反击，优先接住漏怪。每次升级额外仇恨提高 10%。
        /// </summary>
        public const int LGTalentAttrPrompt71060 = 382305466;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2501001-Prompt-715-6-0
        /// 血量低于 30% 时临时获得最大生命的 30%，持续 10 秒，冷却 90 秒。
        /// </summary>
        public const int LGTalentAttrPrompt71560 = 1757602051;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2501101-Prompt-716-6-0
        /// 每级使单体嘲讽冷却缩短 1 秒。只要求学会嘲讽，不要求挑战怒吼。
        /// </summary>
        public const int LGTalentAttrPrompt71660 = 868378139;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2501201-Prompt-721-6-0
        /// 持盾减伤 60%，持续 6 秒，无需怒气，冷却 90 秒。
        /// </summary>
        public const int LGTalentAttrPrompt72160 = 368438794;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2501301-Prompt-722-6-0
        /// 入战缺怒且生命高于 60% 时，消耗 3% 最大生命获得 10 怒。升级每次多获 2 怒，冷却 60 秒。
        /// </summary>
        public const int LGTalentAttrPrompt72260 = 564457322;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2501401-Prompt-727-6-0
        /// 附近至少 2 名敌人时，消耗 10 怒降低敌人 10% 攻击力并建立群体仇恨。每次升级提高 15% 初始仇恨。
        /// </summary>
        public const int LGTalentAttrPrompt72760 = 23148670;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2501501-Prompt-732-6-0
        /// 每级使盾墙冷却缩短 6 秒，满级冷却 60 秒。
        /// </summary>
        public const int LGTalentAttrPrompt73260 = 1165285161;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2501601-Prompt-737-6-0
        /// 消耗 20 怒震击最多 4 名敌人，降低攻速 10%。每次升级减少 2 怒消耗。
        /// </summary>
        public const int LGTalentAttrPrompt73760 = 332026273;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2501701-Prompt-742-6-0
        /// 每级提高 1 个百分点闪避率。成功闪避可触发复仇。
        /// </summary>
        public const int LGTalentAttrPrompt74260 = 1078106352;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2501801-Prompt-747-6-0
        /// 优先打断敌人施法，击晕普通敌人 3 秒，冷却 30 秒。首领免疫眩晕时仍造成伤害。
        /// </summary>
        public const int LGTalentAttrPrompt74760 = 602212808;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2501901-Prompt-748-6-0
        /// 怒气达到 45 时消耗 20 怒，额外攻击一个未受控的目标。每次升级增加 20% 副目标仇恨。
        /// </summary>
        public const int LGTalentAttrPrompt74860 = 576497548;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2502001-Prompt-753-6-0
        /// 持盾消耗 20 怒造成攻击力 180% 加格挡率点数的伤害和高额仇恨。冷却 6 秒。
        /// </summary>
        public const int LGTalentAttrPrompt75360 = 1214481892;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600101-Prompt-754-6-0
        /// 消耗 45 能量，造成 110% 武器伤害，命中获得 1 个连击点。
        /// </summary>
        public const int LGTalentAttrPrompt75460 = 1711302411;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600102-Prompt-755-6-0
        /// 消耗 45 能量，造成 120% 武器伤害，命中获得 1 个连击点。
        /// </summary>
        public const int LGTalentAttrPrompt75560 = 798089023;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600103-Prompt-756-6-0
        /// 消耗 45 能量，造成 130% 武器伤害，命中获得 1 个连击点。
        /// </summary>
        public const int LGTalentAttrPrompt75660 = 1268848215;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600104-Prompt-757-6-0
        /// 消耗 45 能量，造成 140% 武器伤害，命中获得 1 个连击点。
        /// </summary>
        public const int LGTalentAttrPrompt75760 = 1064714011;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600105-Prompt-758-6-0
        /// 消耗 45 能量，造成 150% 武器伤害，命中获得 1 个连击点。
        /// </summary>
        public const int LGTalentAttrPrompt75860 = 1765527131;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600201-Prompt-759-6-0
        /// 每级提高 1% 命中率，让连击更稳定。
        /// </summary>
        public const int LGTalentAttrPrompt75960 = 1753028363;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600301-Prompt-764-6-0
        /// 每级提高副手武器伤害 10%，最高提高 50%。
        /// </summary>
        public const int LGTalentAttrPrompt76460 = 368194690;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600401-Prompt-769-6-0
        /// 优先打断附近的治疗和危险法术，封锁同系施法 5 秒。消耗 25 能量，冷却 10 秒。
        /// </summary>
        public const int LGTalentAttrPrompt76960 = 1369780154;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600501-Prompt-770-6-0
        /// 消耗 35 能量和全部连击点，造成高额物理伤害。每个连击点提供 35% 武器伤害。
        /// </summary>
        public const int LGTalentAttrPrompt77060 = 871184177;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600502-Prompt-771-6-0
        /// 消耗 35 能量和全部连击点，造成高额物理伤害。每个连击点提供 40% 武器伤害。
        /// </summary>
        public const int LGTalentAttrPrompt77160 = 1912254737;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600503-Prompt-772-6-0
        /// 消耗 35 能量和全部连击点，造成高额物理伤害。每个连击点提供 45% 武器伤害。
        /// </summary>
        public const int LGTalentAttrPrompt77260 = 1479493573;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600504-Prompt-773-6-0
        /// 消耗 35 能量和全部连击点，造成高额物理伤害。每个连击点提供 50% 武器伤害。
        /// </summary>
        public const int LGTalentAttrPrompt77360 = 171845381;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600505-Prompt-774-6-0
        /// 消耗 35 能量和全部连击点，造成高额物理伤害。每个连击点提供 55% 武器伤害。
        /// </summary>
        public const int LGTalentAttrPrompt77460 = 2009952489;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600601-Prompt-775-6-0
        /// 消耗 25 能量和全部连击点，攻速提高 10%。每个连击点延长 3 秒。
        /// </summary>
        public const int LGTalentAttrPrompt77560 = 394528077;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600602-Prompt-776-6-0
        /// 消耗 25 能量和全部连击点，攻速提高 15%。每个连击点延长 3 秒。
        /// </summary>
        public const int LGTalentAttrPrompt77660 = 1362241175;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600603-Prompt-777-6-0
        /// 消耗 25 能量和全部连击点，攻速提高 20%。每个连击点延长 3 秒。
        /// </summary>
        public const int LGTalentAttrPrompt77760 = 1289871669;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600604-Prompt-778-6-0
        /// 消耗 25 能量和全部连击点，攻速提高 25%。每个连击点延长 3 秒。
        /// </summary>
        public const int LGTalentAttrPrompt77860 = 578859723;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600605-Prompt-779-6-0
        /// 消耗 25 能量和全部连击点，攻速提高 30%。每个连击点延长 3 秒。
        /// </summary>
        public const int LGTalentAttrPrompt77960 = 40091885;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600701-Prompt-780-6-0
        /// 每级减少邪恶攻击 2 点能量消耗，满级只需 35 能量。
        /// </summary>
        public const int LGTalentAttrPrompt78060 = 277309244;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600801-Prompt-785-6-0
        /// 打断成功后，额外沉默目标 1 秒。免疫沉默的首领仍可被打断指定技能。
        /// </summary>
        public const int LGTalentAttrPrompt78560 = 1515724472;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600802-Prompt-786-6-0
        /// 打断成功后，额外沉默目标 2 秒。免疫沉默的首领仍可被打断指定技能。
        /// </summary>
        public const int LGTalentAttrPrompt78660 = 550577338;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2600901-Prompt-787-6-0
        /// 每级提高物理暴击率 1%。
        /// </summary>
        public const int LGTalentAttrPrompt78760 = 157361895;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2601001-Prompt-792-6-0
        /// 每级提高剔骨伤害 5%。适合优先击杀敌方施法者。
        /// </summary>
        public const int LGTalentAttrPrompt79260 = 91487323;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2601101-Prompt-797-6-0
        /// 每级延长切割持续时间 10%，减少维持攻速所需的连击点。
        /// </summary>
        public const int LGTalentAttrPrompt79760 = 1341174605;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2601201-Prompt-802-6-0
        /// 发现可以赶上打断的危险施法时，移速提高 70%，持续 3 秒。冷却 30 秒。
        /// </summary>
        public const int LGTalentAttrPrompt80260 = 1483295641;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2601301-Prompt-803-6-0
        /// 每级提高邪恶攻击和剔骨的暴击伤害 6%。
        /// </summary>
        public const int LGTalentAttrPrompt80360 = 860701447;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2601401-Prompt-808-6-0
        /// 面对多个敌人时提高 20% 攻速，近战攻击可波及一个额外目标。持续 12 秒，冷却 60 秒。
        /// </summary>
        public const int LGTalentAttrPrompt80860 = 752693733;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2601501-Prompt-809-6-0
        /// 释放终结技后，每级有 12% 几率保留 1 个连击点。
        /// </summary>
        public const int LGTalentAttrPrompt80960 = 700890543;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2601601-Prompt-814-6-0
        /// 仇恨接近当前坦克时主动降低自身 30% 仇恨。消耗 20 能量，冷却 10 秒。
        /// </summary>
        public const int LGTalentAttrPrompt81460 = 1603658942;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2601701-Prompt-815-6-0
        /// 邪恶攻击暴击时，每级有 20% 几率额外获得 1 个连击点。
        /// </summary>
        public const int LGTalentAttrPrompt81560 = 816368596;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2601801-Prompt-820-6-0
        /// 每个连击点提供 10% 的回能几率。满级五星终结技必定回复 25 能量。
        /// </summary>
        public const int LGTalentAttrPrompt82060 = 1167433019;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2601802-Prompt-821-6-0
        /// 每个连击点提供 20% 的回能几率。满级五星终结技必定回复 25 能量。
        /// </summary>
        public const int LGTalentAttrPrompt82160 = 1326430795;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2601901-Prompt-822-6-0
        /// 每级减少脚踢冷却时间 1 秒。满级时，脚踢的冷却时间缩短至 7 秒。
        /// </summary>
        public const int LGTalentAttrPrompt82260 = 300785084;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2602001-Prompt-825-6-0
        /// 能量恢复速度提高 100%，持续 15 秒。遭遇精英、首领或密集敌群时自动开启，冷却 90 秒。
        /// </summary>
        public const int LGTalentAttrPrompt82560 = 931374221;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700101-Prompt-826-6-0
        /// 队友生命低于 65% 时，优先治疗生命比例最低者。恢复 110% 法强的生命。
        /// </summary>
        public const int LGTalentAttrPrompt82660 = 2001582824;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700102-Prompt-827-6-0
        /// 队友生命低于 65% 时，优先治疗生命比例最低者。恢复 120% 法强的生命。
        /// </summary>
        public const int LGTalentAttrPrompt82760 = 1358650668;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700103-Prompt-828-6-0
        /// 队友生命低于 65% 时，优先治疗生命比例最低者。恢复 130% 法强的生命。
        /// </summary>
        public const int LGTalentAttrPrompt82860 = 633936664;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700104-Prompt-829-6-0
        /// 队友生命低于 65% 时，优先治疗生命比例最低者。恢复 140% 法强的生命。
        /// </summary>
        public const int LGTalentAttrPrompt82960 = 1586621988;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700105-Prompt-830-6-0
        /// 队友生命低于 65% 时，优先治疗生命比例最低者。恢复 150% 法强的生命。
        /// </summary>
        public const int LGTalentAttrPrompt83060 = 1586062971;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700201-Prompt-831-6-0
        /// 持续受伤的队友生命低于 85% 时施放。每 2 秒恢复 12% 法强的生命，持续 8 秒。
        /// </summary>
        public const int LGTalentAttrPrompt83160 = 715915983;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700202-Prompt-832-6-0
        /// 持续受伤的队友生命低于 85% 时施放。每 2 秒恢复 15% 法强的生命，持续 8 秒。
        /// </summary>
        public const int LGTalentAttrPrompt83260 = 2048349085;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700203-Prompt-833-6-0
        /// 持续受伤的队友生命低于 85% 时施放。每 2 秒恢复 18% 法强的生命，持续 8 秒。
        /// </summary>
        public const int LGTalentAttrPrompt83360 = 2016103147;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700204-Prompt-834-6-0
        /// 持续受伤的队友生命低于 85% 时施放。每 2 秒恢复 21% 法强的生命，持续 8 秒。
        /// </summary>
        public const int LGTalentAttrPrompt83460 = 1225630357;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700205-Prompt-835-6-0
        /// 持续受伤的队友生命低于 85% 时施放。每 2 秒恢复 24% 法强的生命，持续 8 秒。
        /// </summary>
        public const int LGTalentAttrPrompt83560 = 549890207;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700301-Prompt-836-6-0
        /// 每级提高 1% 治疗暴击率。持续治疗也能暴击。
        /// </summary>
        public const int LGTalentAttrPrompt83660 = 1654707123;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700401-Prompt-841-6-0
        /// 优先保护正被多个敌人攻击的队友。吸收 100% 法强的伤害，持续 6 秒，同一目标 12 秒内只能获得一次。
        /// </summary>
        public const int LGTalentAttrPrompt84160 = 991280790;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700501-Prompt-842-6-0
        /// 至少两人生命低于 80% 时，从伤势最重者开始治疗，最多治疗 3 人。首跳为 100% 法强，每跳衰减 25%。
        /// </summary>
        public const int LGTalentAttrPrompt84260 = 80924158;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700502-Prompt-843-6-0
        /// 至少两人生命低于 80% 时，从伤势最重者开始治疗，最多治疗 3 人。首跳为 110% 法强，每跳衰减 25%。
        /// </summary>
        public const int LGTalentAttrPrompt84360 = 941165206;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700503-Prompt-844-6-0
        /// 至少两人生命低于 80% 时，从伤势最重者开始治疗，最多治疗 3 人。首跳为 120% 法强，每跳衰减 25%。
        /// </summary>
        public const int LGTalentAttrPrompt84460 = 33060038;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700504-Prompt-845-6-0
        /// 至少两人生命低于 80% 时，从伤势最重者开始治疗，最多治疗 3 人。首跳为 130% 法强，每跳衰减 25%。
        /// </summary>
        public const int LGTalentAttrPrompt84560 = 1478093494;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700505-Prompt-846-6-0
        /// 至少两人生命低于 80% 时，从伤势最重者开始治疗，最多治疗 3 人。首跳为 140% 法强，每跳衰减 25%。
        /// </summary>
        public const int LGTalentAttrPrompt84660 = 229295798;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700601-Prompt-847-6-0
        /// 战斗中每 5 秒额外恢复最大法力值的 0.4%。
        /// </summary>
        public const int LGTalentAttrPrompt84760 = 1136214786;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700602-Prompt-848-6-0
        /// 战斗中每 5 秒额外恢复最大法力值的 0.8%。
        /// </summary>
        public const int LGTalentAttrPrompt84860 = 324517432;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700603-Prompt-849-6-0
        /// 战斗中每 5 秒额外恢复最大法力值的 1.2%。
        /// </summary>
        public const int LGTalentAttrPrompt84960 = 1116125454;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700604-Prompt-850-6-0
        /// 战斗中每 5 秒额外恢复最大法力值的 1.6%。
        /// </summary>
        public const int LGTalentAttrPrompt85060 = 454142475;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700605-Prompt-851-6-0
        /// 战斗中每 5 秒额外恢复最大法力值的 2.0%。
        /// </summary>
        public const int LGTalentAttrPrompt85160 = 802636573;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700701-Prompt-852-6-0
        /// 每级缩短快速治疗的施法时间 6%，最高缩短 30%。
        /// </summary>
        public const int LGTalentAttrPrompt85260 = 518777901;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700801-Prompt-857-6-0
        /// 每级提高真言术盾的吸收量 8%，最高提高 40%。
        /// </summary>
        public const int LGTalentAttrPrompt85760 = 480682925;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2700901-Prompt-862-6-0
        /// 牧师自身生命低于 25% 时，立即恢复 30% 最大生命。冷却 60 秒。
        /// </summary>
        public const int LGTalentAttrPrompt86260 = 1107939976;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701001-Prompt-863-6-0
        /// 每级使治疗链每次跳转的衰减减少 3 个百分点，满级每跳只衰减 10%。
        /// </summary>
        public const int LGTalentAttrPrompt86360 = 1379220217;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701101-Prompt-868-6-0
        /// 将自身精神的 5% 额外计入治疗法强。
        /// </summary>
        public const int LGTalentAttrPrompt86860 = 1291174761;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701102-Prompt-869-6-0
        /// 将自身精神的 10% 额外计入治疗法强。
        /// </summary>
        public const int LGTalentAttrPrompt86960 = 1827840661;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701103-Prompt-870-6-0
        /// 将自身精神的 15% 额外计入治疗法强。
        /// </summary>
        public const int LGTalentAttrPrompt87060 = 1307028838;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701104-Prompt-871-6-0
        /// 将自身精神的 20% 额外计入治疗法强。
        /// </summary>
        public const int LGTalentAttrPrompt87160 = 1479648654;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701105-Prompt-872-6-0
        /// 将自身精神的 25% 额外计入治疗法强。
        /// </summary>
        public const int LGTalentAttrPrompt87260 = 489170934;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701201-Prompt-873-6-0
        /// 移除一名队友身上的一个可驱散效果。优先解除沉默和定身，其次解除持续伤害。冷却 8 秒。
        /// </summary>
        public const int LGTalentAttrPrompt87360 = 1994665746;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701301-Prompt-874-6-0
        /// 直接治疗暴击后，使受治疗者受到的物理伤害降低 2%，持续 6 秒。
        /// </summary>
        public const int LGTalentAttrPrompt87460 = 2103006154;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701302-Prompt-875-6-0
        /// 直接治疗暴击后，使受治疗者受到的物理伤害降低 4%，持续 6 秒。
        /// </summary>
        public const int LGTalentAttrPrompt87560 = 724121726;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701303-Prompt-876-6-0
        /// 直接治疗暴击后，使受治疗者受到的物理伤害降低 6%，持续 6 秒。
        /// </summary>
        public const int LGTalentAttrPrompt87660 = 488148758;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701304-Prompt-877-6-0
        /// 直接治疗暴击后，使受治疗者受到的物理伤害降低 8%，持续 6 秒。
        /// </summary>
        public const int LGTalentAttrPrompt87760 = 158311914;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701305-Prompt-878-6-0
        /// 直接治疗暴击后，使受治疗者受到的物理伤害降低 10%，持续 6 秒。
        /// </summary>
        public const int LGTalentAttrPrompt87860 = 967272842;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701401-Prompt-879-6-0
        /// 至少 3 人生命低于 65% 时，治疗附近至多 6 名受伤队友，每人恢复 90% 法强的生命。冷却 15 秒。
        /// </summary>
        public const int LGTalentAttrPrompt87960 = 2061670158;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701501-Prompt-880-6-0
        /// 法力低于 35% 时，下次直接治疗不耗法力且暴击率提高 25%。冷却 45 秒。
        /// </summary>
        public const int LGTalentAttrPrompt88060 = 1998396779;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701601-Prompt-881-6-0
        /// 真言术盾被击破时，下次快速治疗的施法时间额外缩短 10%，持续 5 秒。
        /// </summary>
        public const int LGTalentAttrPrompt88160 = 1565520595;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701602-Prompt-882-6-0
        /// 真言术盾被击破时，下次快速治疗的施法时间额外缩短 20%，持续 5 秒。
        /// </summary>
        public const int LGTalentAttrPrompt88260 = 1951299689;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701603-Prompt-883-6-0
        /// 真言术盾被击破时，下次快速治疗的施法时间额外缩短 30%，持续 5 秒。
        /// </summary>
        public const int LGTalentAttrPrompt88360 = 501636447;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701604-Prompt-884-6-0
        /// 真言术盾被击破时，下次快速治疗的施法时间额外缩短 40%，持续 5 秒。
        /// </summary>
        public const int LGTalentAttrPrompt88460 = 1025916537;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701605-Prompt-885-6-0
        /// 真言术盾被击破时，下次快速治疗的施法时间额外缩短 50%，持续 5 秒。
        /// </summary>
        public const int LGTalentAttrPrompt88560 = 1150977419;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701701-Prompt-886-6-0
        /// 目标生命低于 35% 时，每级提高 8% 直接治疗量。
        /// </summary>
        public const int LGTalentAttrPrompt88660 = 967051191;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701801-Prompt-891-6-0
        /// 每级使治疗链与治疗祷言的法力消耗降低 4%。
        /// </summary>
        public const int LGTalentAttrPrompt89160 = 229418272;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2701901-Prompt-896-6-0
        /// 队友生命低于 30% 时，1.5 秒内连续治疗 3 次，每次恢复 65% 法强的生命。冷却 18 秒。
        /// </summary>
        public const int LGTalentAttrPrompt89660 = 626368808;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2702001-Prompt-897-6-0
        /// 至少 3 人生命低于 45% 时立即治疗全队，恢复 120% 法强的生命，并在 6 秒内分三次共恢复 15% 最大生命。冷却 90 秒。
        /// </summary>
        public const int LGTalentAttrPrompt89760 = 2091065371;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001601-Prompt-898-6-0
        /// 最大生命提高2%。
        /// </summary>
        public const int LGTalentAttrPrompt89860 = 154374264;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001602-Prompt-899-6-0
        /// 最大生命提高4%。
        /// </summary>
        public const int LGTalentAttrPrompt89960 = 1806537440;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001603-Prompt-900-6-0
        /// 最大生命提高6%。
        /// </summary>
        public const int LGTalentAttrPrompt90060 = 1239882540;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001604-Prompt-901-6-0
        /// 最大生命提高8%。
        /// </summary>
        public const int LGTalentAttrPrompt90160 = 2107123408;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001605-Prompt-902-6-0
        /// 最大生命提高10%。
        /// </summary>
        public const int LGTalentAttrPrompt90260 = 1908340024;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001701-Prompt-903-6-0
        /// 防御提高2%。
        /// </summary>
        public const int LGTalentAttrPrompt90360 = 367237898;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001702-Prompt-904-6-0
        /// 防御提高4%。
        /// </summary>
        public const int LGTalentAttrPrompt90460 = 2068417888;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001703-Prompt-905-6-0
        /// 防御提高6%。
        /// </summary>
        public const int LGTalentAttrPrompt90560 = 717929898;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001704-Prompt-906-6-0
        /// 防御提高8%。
        /// </summary>
        public const int LGTalentAttrPrompt90660 = 2000168820;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001705-Prompt-907-6-0
        /// 防御提高10%。
        /// </summary>
        public const int LGTalentAttrPrompt90760 = 53225666;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001801-Prompt-908-6-0
        /// 力量提高1%。
        /// </summary>
        public const int LGTalentAttrPrompt90860 = 1138646800;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001802-Prompt-909-6-0
        /// 力量提高2%。
        /// </summary>
        public const int LGTalentAttrPrompt90960 = 1710642576;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001803-Prompt-910-6-0
        /// 力量提高3%。
        /// </summary>
        public const int LGTalentAttrPrompt91060 = 1221911187;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001804-Prompt-911-6-0
        /// 力量提高4%。
        /// </summary>
        public const int LGTalentAttrPrompt91160 = 946872687;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001805-Prompt-912-6-0
        /// 力量提高5%。
        /// </summary>
        public const int LGTalentAttrPrompt91260 = 490204731;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001901-Prompt-913-6-0
        /// 命中提高1%。
        /// </summary>
        public const int LGTalentAttrPrompt91360 = 1703352385;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001902-Prompt-914-6-0
        /// 命中提高2%。
        /// </summary>
        public const int LGTalentAttrPrompt91460 = 363943039;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001903-Prompt-915-6-0
        /// 命中提高3%。
        /// </summary>
        public const int LGTalentAttrPrompt91560 = 1550424333;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001904-Prompt-916-6-0
        /// 命中提高4%。
        /// </summary>
        public const int LGTalentAttrPrompt91660 = 669510151;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2001905-Prompt-917-6-0
        /// 命中提高5%。
        /// </summary>
        public const int LGTalentAttrPrompt91760 = 221611449;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2002001-Prompt-918-6-0
        /// 攻击提高1%。
        /// </summary>
        public const int LGTalentAttrPrompt91860 = 1001542528;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2002002-Prompt-919-6-0
        /// 攻击提高2%。
        /// </summary>
        public const int LGTalentAttrPrompt91960 = 255333520;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2002003-Prompt-920-6-0
        /// 攻击提高3%。
        /// </summary>
        public const int LGTalentAttrPrompt92060 = 826649857;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2002004-Prompt-921-6-0
        /// 攻击提高4%。
        /// </summary>
        public const int LGTalentAttrPrompt92160 = 734028161;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2002005-Prompt-922-6-0
        /// 攻击提高5%。
        /// </summary>
        public const int LGTalentAttrPrompt92260 = 399377753;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301801-Prompt-958-6-0
        /// 敏捷提高1%。
        /// </summary>
        public const int LGTalentAttrPrompt95860 = 1890663060;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301802-Prompt-959-6-0
        /// 敏捷提高2%。
        /// </summary>
        public const int LGTalentAttrPrompt95960 = 454547260;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301803-Prompt-960-6-0
        /// 敏捷提高3%。
        /// </summary>
        public const int LGTalentAttrPrompt96060 = 1444478173;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301804-Prompt-961-6-0
        /// 敏捷提高4%。
        /// </summary>
        public const int LGTalentAttrPrompt96160 = 1547139037;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2301805-Prompt-962-6-0
        /// 敏捷提高5%。
        /// </summary>
        public const int LGTalentAttrPrompt96260 = 903999797;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201801-Prompt-1008-6-0
        /// 精神提高1%。
        /// </summary>
        public const int LGTalentAttrPrompt100860 = 635764802;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201802-Prompt-1009-6-0
        /// 精神提高2%。
        /// </summary>
        public const int LGTalentAttrPrompt100960 = 2061718088;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201803-Prompt-1010-6-0
        /// 精神提高3%。
        /// </summary>
        public const int LGTalentAttrPrompt101060 = 1558914141;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201804-Prompt-1011-6-0
        /// 精神提高4%。
        /// </summary>
        public const int LGTalentAttrPrompt101160 = 1102738687;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2201805-Prompt-1012-6-0
        /// 精神提高5%。
        /// </summary>
        public const int LGTalentAttrPrompt101260 = 987698905;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121801-Prompt-1058-6-0
        /// 智力提高1%。
        /// </summary>
        public const int LGTalentAttrPrompt105860 = 2084702650;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121802-Prompt-1059-6-0
        /// 智力提高2%。
        /// </summary>
        public const int LGTalentAttrPrompt105960 = 707714288;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121803-Prompt-1060-6-0
        /// 智力提高3%。
        /// </summary>
        public const int LGTalentAttrPrompt106060 = 1944865411;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121804-Prompt-1061-6-0
        /// 智力提高4%。
        /// </summary>
        public const int LGTalentAttrPrompt106160 = 1485828285;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2121805-Prompt-1062-6-0
        /// 智力提高5%。
        /// </summary>
        public const int LGTalentAttrPrompt106260 = 501173675;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2800101-Prompt-1198-6-0
        /// 每次命中向附近两名敌人传导8%攻击伤害，冷却3秒。
        /// </summary>
        public const int LGTalentAttrPrompt119860 = 1424873548;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2800102-Prompt-1199-6-0
        /// 每次命中向附近两名敌人传导16%攻击伤害，冷却3秒。
        /// </summary>
        public const int LGTalentAttrPrompt119960 = 1727506758;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2800103-Prompt-1200-6-0
        /// 每次命中向附近两名敌人传导24%攻击伤害，冷却3秒。
        /// </summary>
        public const int LGTalentAttrPrompt120060 = 1632641162;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2800104-Prompt-1201-6-0
        /// 每次命中向附近两名敌人传导32%攻击伤害，冷却3秒。
        /// </summary>
        public const int LGTalentAttrPrompt120160 = 1746476268;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2800105-Prompt-1202-6-0
        /// 每次命中向附近两名敌人传导40%攻击伤害，冷却3秒。
        /// </summary>
        public const int LGTalentAttrPrompt120260 = 2071888914;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2800301-Prompt-1206-6-0
        /// 暴击提高1%。
        /// </summary>
        public const int LGTalentAttrPrompt120660 = 1798825568;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2800302-Prompt-1207-6-0
        /// 暴击提高2%。
        /// </summary>
        public const int LGTalentAttrPrompt120760 = 1658275986;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2800701-Prompt-1218-6-0
        /// 习得雷霆轰击，战斗中自动施放。
        /// </summary>
        public const int LGTalentAttrPrompt121860 = 43217875;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2801101-Prompt-1230-6-0
        /// 习得熔火弹，战斗中自动施放。
        /// </summary>
        public const int LGTalentAttrPrompt123060 = 1408774858;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2801203-Prompt-1233-6-0
        /// 暴击提高3%。
        /// </summary>
        public const int LGTalentAttrPrompt123360 = 1110896812;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2801401-Prompt-1239-6-0
        /// 耐力提高1%。
        /// </summary>
        public const int LGTalentAttrPrompt123960 = 1053114734;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2801402-Prompt-1240-6-0
        /// 耐力提高2%。
        /// </summary>
        public const int LGTalentAttrPrompt124060 = 558231603;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2801501-Prompt-1241-6-0
        /// 习得熔岩之雨，战斗中自动施放。
        /// </summary>
        public const int LGTalentAttrPrompt124160 = 1706361474;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2810101-Prompt-1267-6-0
        /// 每3次命中追加两次10%攻击伤害。
        /// </summary>
        public const int LGTalentAttrPrompt126760 = 687766648;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2810102-Prompt-1268-6-0
        /// 每3次命中追加两次20%攻击伤害。
        /// </summary>
        public const int LGTalentAttrPrompt126860 = 1314184692;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2810103-Prompt-1269-6-0
        /// 每3次命中追加两次30%攻击伤害。
        /// </summary>
        public const int LGTalentAttrPrompt126960 = 812420568;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2810104-Prompt-1270-6-0
        /// 每3次命中追加两次40%攻击伤害。
        /// </summary>
        public const int LGTalentAttrPrompt127060 = 923196183;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2810105-Prompt-1271-6-0
        /// 每3次命中追加两次50%攻击伤害。
        /// </summary>
        public const int LGTalentAttrPrompt127160 = 1094554999;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2810701-Prompt-1287-6-0
        /// 习得神力横扫，战斗中自动施放。
        /// </summary>
        public const int LGTalentAttrPrompt128760 = 330700100;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2811101-Prompt-1299-6-0
        /// 习得冲锋，战斗中自动施放。
        /// </summary>
        public const int LGTalentAttrPrompt129960 = 1623961464;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2811501-Prompt-1310-6-0
        /// 习得终结重击，战斗中自动施放。
        /// </summary>
        public const int LGTalentAttrPrompt131060 = 1939935032;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2820101-Prompt-1336-6-0
        /// 直接治疗时为另一名受伤队友恢复本次治疗量的10%，冷却4秒。
        /// </summary>
        public const int LGTalentAttrPrompt133660 = 366301568;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2820102-Prompt-1337-6-0
        /// 直接治疗时为另一名受伤队友恢复本次治疗量的20%，冷却4秒。
        /// </summary>
        public const int LGTalentAttrPrompt133760 = 466240366;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2820103-Prompt-1338-6-0
        /// 直接治疗时为另一名受伤队友恢复本次治疗量的30%，冷却4秒。
        /// </summary>
        public const int LGTalentAttrPrompt133860 = 1509898156;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2820104-Prompt-1339-6-0
        /// 直接治疗时为另一名受伤队友恢复本次治疗量的40%，冷却4秒。
        /// </summary>
        public const int LGTalentAttrPrompt133960 = 936715846;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2820105-Prompt-1340-6-0
        /// 直接治疗时为另一名受伤队友恢复本次治疗量的50%，冷却4秒。
        /// </summary>
        public const int LGTalentAttrPrompt134060 = 1812706645;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2820701-Prompt-1356-6-0
        /// 习得恢复，战斗中自动施放。
        /// </summary>
        public const int LGTalentAttrPrompt135660 = 595197852;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2821101-Prompt-1368-6-0
        /// 习得驱散魔法，战斗中自动施放。
        /// </summary>
        public const int LGTalentAttrPrompt136860 = 7960162;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2821501-Prompt-1379-6-0
        /// 习得治疗祷言，战斗中自动施放。
        /// </summary>
        public const int LGTalentAttrPrompt137960 = 731075584;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2900101-Prompt-1405-6-0
        /// 直接治疗生命不足35%的队友时，治疗量提高8%。
        /// </summary>
        public const int LGTalentAttrPrompt140560 = 1947497924;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2900102-Prompt-1406-6-0
        /// 直接治疗生命不足35%的队友时，治疗量提高16%。
        /// </summary>
        public const int LGTalentAttrPrompt140660 = 91646616;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2900103-Prompt-1407-6-0
        /// 直接治疗生命不足35%的队友时，治疗量提高24%。
        /// </summary>
        public const int LGTalentAttrPrompt140760 = 684240552;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2900104-Prompt-1408-6-0
        /// 直接治疗生命不足35%的队友时，治疗量提高32%。
        /// </summary>
        public const int LGTalentAttrPrompt140860 = 1076280980;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2900105-Prompt-1409-6-0
        /// 直接治疗生命不足35%的队友时，治疗量提高40%。
        /// </summary>
        public const int LGTalentAttrPrompt140960 = 1831037076;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2900701-Prompt-1425-6-0
        /// 习得真言术盾，战斗中自动施放。
        /// </summary>
        public const int LGTalentAttrPrompt142560 = 828925316;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2901501-Prompt-1448-6-0
        /// 习得苦修，战斗中自动施放。
        /// </summary>
        public const int LGTalentAttrPrompt144860 = 1386956202;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2910101-Prompt-1474-6-0
        /// 受伤时获得最大生命2%的护盾，持续5秒，冷却8秒。
        /// </summary>
        public const int LGTalentAttrPrompt147460 = 43888071;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2910102-Prompt-1475-6-0
        /// 受伤时获得最大生命4%的护盾，持续5秒，冷却8秒。
        /// </summary>
        public const int LGTalentAttrPrompt147560 = 1249318613;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2910103-Prompt-1476-6-0
        /// 受伤时获得最大生命6%的护盾，持续5秒，冷却8秒。
        /// </summary>
        public const int LGTalentAttrPrompt147660 = 493530911;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2910104-Prompt-1477-6-0
        /// 受伤时获得最大生命8%的护盾，持续5秒，冷却8秒。
        /// </summary>
        public const int LGTalentAttrPrompt147760 = 527375001;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2910105-Prompt-1478-6-0
        /// 受伤时获得最大生命10%的护盾，持续5秒，冷却8秒。
        /// </summary>
        public const int LGTalentAttrPrompt147860 = 654042271;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2910701-Prompt-1494-6-0
        /// 习得盾缘反击，战斗中自动施放。
        /// </summary>
        public const int LGTalentAttrPrompt149460 = 221729431;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2920101-Prompt-1543-6-0
        /// 攻击生命不足35%的目标时，追加16%攻击伤害，冷却3秒。
        /// </summary>
        public const int LGTalentAttrPrompt154360 = 935265179;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2920102-Prompt-1544-6-0
        /// 攻击生命不足35%的目标时，追加32%攻击伤害，冷却3秒。
        /// </summary>
        public const int LGTalentAttrPrompt154460 = 706517123;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2920103-Prompt-1545-6-0
        /// 攻击生命不足35%的目标时，追加48%攻击伤害，冷却3秒。
        /// </summary>
        public const int LGTalentAttrPrompt154560 = 416711931;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2920104-Prompt-1546-6-0
        /// 攻击生命不足35%的目标时，追加64%攻击伤害，冷却3秒。
        /// </summary>
        public const int LGTalentAttrPrompt154660 = 511222091;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2920105-Prompt-1547-6-0
        /// 攻击生命不足35%的目标时，追加80%攻击伤害，冷却3秒。
        /// </summary>
        public const int LGTalentAttrPrompt154760 = 773047563;
        /// <summary>
        /// LG-TalentAttrConfig-TalentAttr-2920701-Prompt-1563-6-0
        /// 习得惩戒突刺，战斗中自动施放。
        /// </summary>
        public const int LGTalentAttrPrompt156360 = 1568517215;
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
        /// 雇佣石盾加伦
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
        /// 雇佣影刃凯
        /// </summary>
        public const int LGTaskDescription1430 = 352205968;
        /// <summary>
        /// LG-TaskConfig-Task-60114-Description-15-3-0
        /// 雇佣快枪托比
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
        /// 修复旅店，重新开张
        /// </summary>
        public const int LGTaskDescription2130 = 2026846462;
        /// <summary>
        /// LG-TaskConfig-Task-62002-Description-22-3-0
        /// 修复医院，救治加伦
        /// </summary>
        public const int LGTaskDescription2230 = 665873440;
        /// <summary>
        /// LG-TaskConfig-Task-62003-Description-23-3-0
        /// 修复商店，恢复营业
        /// </summary>
        public const int LGTaskDescription2330 = 44454194;
        /// <summary>
        /// LG-TaskConfig-Task-62004-Description-24-3-0
        /// 解锁狮鹫驿站，寻找牧师
        /// </summary>
        public const int LGTaskDescription2430 = 626268568;
        /// <summary>
        /// LG-TaskConfig-Task-62005-Description-25-3-0
        /// 修复铁匠铺，恢复营业
        /// </summary>
        public const int LGTaskDescription2530 = 1419580622;
        /// <summary>
        /// LG-TaskConfig-Task-62006-Description-26-3-0
        /// 带上切割轮和未加工宝石，修复珠宝店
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
        /// 去水井打水，扑灭商店大火
        /// </summary>
        public const int LGTaskDescription2930 = 1735435819;
        /// <summary>
        /// LG-TaskConfig-Task-59003-Description-30-3-0
        /// 提水扑灭旅店大火
        /// </summary>
        public const int LGTaskDescription3030 = 2090139936;
        /// <summary>
        /// LG-TaskConfig-Task-59004-Description-31-3-0
        /// 提水扑灭医院大火
        /// </summary>
        public const int LGTaskDescription3130 = 1635522824;
        /// <summary>
        /// LG-TaskConfig-Task-59005-Description-32-3-0
        /// 前往伐木场大门，用绷带救治加伦
        /// </summary>
        public const int LGTaskDescription3230 = 1509253564;
        /// <summary>
        /// LG-TaskConfig-Task-59006-Description-33-3-0
        /// 邀请加伦加入队伍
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
        /// 等待加伦完成治疗
        /// </summary>
        public const int LGTaskDescription3630 = 437546580;
        /// <summary>
        /// LG-TaskConfig-Task-59010-Description-37-3-0
        /// 去商店购买美味小鱼
        /// </summary>
        public const int LGTaskDescription3730 = 991187061;
        /// <summary>
        /// LG-TaskConfig-Task-59011-Description-38-3-0
        /// 将小鱼交给旅店老板
        /// </summary>
        public const int LGTaskDescription3830 = 686205585;
        /// <summary>
        /// LG-TaskConfig-Task-59012-Description-39-3-0
        /// 在旅店为英雄们补给炸鱼
        /// </summary>
        public const int LGTaskDescription3930 = 1814318337;
        /// <summary>
        /// LG-TaskConfig-Task-59013-Description-40-3-0
        /// 吹响狮鹫哨，邀请牧师
        /// </summary>
        public const int LGTaskDescription4030 = 186146708;
        /// <summary>
        /// LG-TaskConfig-Task-59014-Description-41-3-0
        /// 在狮鹫驿站雇佣盗贼影刃凯
        /// </summary>
        public const int LGTaskDescription4130 = 706263940;
        /// <summary>
        /// LG-TaskConfig-Task-59015-Description-42-3-0
        /// 在狮鹫驿站雇佣猎人托比
        /// </summary>
        public const int LGTaskDescription4230 = 855169856;
        /// <summary>
        /// LG-TaskConfig-Task-59016-Description-43-3-0
        /// 暮色森林 1：夺回商店的香料
        /// </summary>
        public const int LGTaskDescription4330 = 1268881632;
        /// <summary>
        /// LG-TaskConfig-Task-62008-Description-44-3-0
        /// 前往金矿，开通矿洞
        /// </summary>
        public const int LGTaskDescription4430 = 2084779766;
        /// <summary>
        /// LG-TaskConfig-Task-59017-Description-45-3-0
        /// 雇佣矿工，开始采金
        /// </summary>
        public const int LGTaskDescription4530 = 184410423;
        /// <summary>
        /// LG-TaskConfig-Task-59018-Description-46-3-0
        /// 花 5 金币雇佣伐木工
        /// </summary>
        public const int LGTaskDescription4630 = 292743357;
        /// <summary>
        /// LG-TaskConfig-Task-59019-Description-47-3-0
        /// 到狮鹫驿站交付宁神花，雇佣牧师伊芙
        /// </summary>
        public const int LGTaskDescription4730 = 8066971;
        /// <summary>
        /// LG-TaskConfig-Task-59020-Description-48-3-0
        /// 在狮鹫驿站雇佣法师莉娜
        /// </summary>
        public const int LGTaskDescription4830 = 1234061874;
        /// <summary>
        /// LG-TaskConfig-Task-59021-Description-49-3-0
        /// 拾取木材，为点火备柴
        /// </summary>
        public const int LGTaskDescription4930 = 2132158800;
        /// <summary>
        /// LG-TaskConfig-Task-59022-Description-50-3-0
        /// 点燃村中央的火堆
        /// </summary>
        public const int LGTaskDescription5030 = 757585493;
        /// <summary>
        /// LG-TaskConfig-Task-59023-Description-51-3-0
        /// 给火堆添加木材
        /// </summary>
        public const int LGTaskDescription5130 = 808883111;
        /// <summary>
        /// LG-TaskConfig-Task-59024-Description-52-3-0
        /// 去办公室门口收信
        /// </summary>
        public const int LGTaskDescription5230 = 1251215189;
        /// <summary>
        /// LG-TaskConfig-Task-59025-Description-53-3-0
        /// 巡视村庄，16点开始备柴
        /// </summary>
        public const int LGTaskDescription5330 = 2092445291;
        /// <summary>
        /// LG-TaskConfig-Task-59026-Description-54-3-0
        /// 守住火堆，等待清晨 06:00
        /// </summary>
        public const int LGTaskDescription5430 = 2113751109;
        /// <summary>
        /// LG-TaskConfig-Task-59027-Description-55-3-0
        /// 等加伦走进医院
        /// </summary>
        public const int LGTaskDescription5530 = 477218791;
        /// <summary>
        /// LG-TaskConfig-Task-59028-Description-56-3-0
        /// 接收医师的求助信
        /// </summary>
        public const int LGTaskDescription5630 = 1090746533;
        /// <summary>
        /// LG-TaskConfig-Task-59029-Description-57-3-0
        /// 在商店购买宁神花
        /// </summary>
        public const int LGTaskDescription5730 = 1052724835;
        /// <summary>
        /// LG-TaskConfig-Task-59030-Description-58-3-0
        /// 把宁神花交给医师制药
        /// </summary>
        public const int LGTaskDescription5830 = 1834361992;
        /// <summary>
        /// LG-TaskConfig-Task-59031-Description-59-3-0
        /// 拾取大门旁的木材
        /// </summary>
        public const int LGTaskDescription5930 = 1113372598;
        /// <summary>
        /// LG-TaskConfig-Task-62009-Description-60-3-0
        /// 修复银行，恢复营业
        /// </summary>
        public const int LGTaskDescription6030 = 2136113997;
        /// <summary>
        /// LG-TaskConfig-Task-59032-Description-61-3-0
        /// 听加伦说说夜里的危险
        /// </summary>
        public const int LGTaskDescription6130 = 936463838;
        /// <summary>
        /// LG-TaskConfig-Task-62010-Description-62-3-0
        /// 装回锯轮，修复伐木场
        /// </summary>
        public const int LGTaskDescription6230 = 823110661;
        /// <summary>
        /// LG-TaskConfig-Task-59033-Description-63-3-0
        /// 亲自砍伐，收集 3 份木材
        /// </summary>
        public const int LGTaskDescription6330 = 1313995425;
        /// <summary>
        /// LG-TaskConfig-Task-62011-Description-64-3-0
        /// 前往墓地，唤醒灵魂医者
        /// </summary>
        public const int LGTaskDescription6430 = 1931316930;
        /// <summary>
        /// LG-TaskConfig-Task-62012-Description-65-3-0
        /// 收取旅行商人的木材订单
        /// </summary>
        public const int LGTaskDescription6530 = 860307690;
        /// <summary>
        /// LG-TaskConfig-Task-62013-Description-66-3-0
        /// 等商人取货，收取 9 金币
        /// </summary>
        public const int LGTaskDescription6630 = 1341023546;
        /// <summary>
        /// LG-TaskConfig-Task-62014-Description-67-3-0
        /// 前往村口，建造收银台
        /// </summary>
        public const int LGTaskDescription6730 = 247334954;
        /// <summary>
        /// LG-TaskConfig-Task-62015-Description-68-3-0
        /// 在村口雇佣收银员
        /// </summary>
        public const int LGTaskDescription6830 = 1082982730;
        /// <summary>
        /// LG-TaskConfig-Task-62016-Description-69-3-0
        /// 将 3 份木材存入堆场
        /// </summary>
        public const int LGTaskDescription6930 = 712347250;
        /// <summary>
        /// LG-TaskConfig-Task-62017-Description-70-3-0
        /// 停摆的锯轮，追查失窃的部件
        /// </summary>
        public const int LGTaskDescription7030 = 1419424349;
        /// <summary>
        /// LG-TaskConfig-Task-62018-Description-71-3-0
        /// 听加伦说明伤情
        /// </summary>
        public const int LGTaskDescription7130 = 2000446921;
        /// <summary>
        /// LG-TaskConfig-Task-62019-Description-72-3-0
        /// 保护旅店，击退劫匪
        /// </summary>
        public const int LGTaskDescription7230 = 617923541;
        /// <summary>
        /// LG-TaskConfig-Task-62020-Description-73-3-0
        /// 告诉加伦，医院已经修好了
        /// </summary>
        public const int LGTaskDescription7330 = 200837446;
        /// <summary>
        /// LG-TaskConfig-Task-62021-Description-74-3-0
        /// 审批加伦的牧师雇佣申请
        /// </summary>
        public const int LGTaskDescription7430 = 1018017950;
        /// <summary>
        /// LG-TaskConfig-Task-62022-Description-75-3-0
        /// 等候牧师骑狮鹫抵达身边
        /// </summary>
        public const int LGTaskDescription7530 = 1519390510;
        /// <summary>
        /// LG-TaskConfig-Task-62023-Description-76-3-0
        /// 去旅店后方的荒田边为伊芙采集宁神花
        /// </summary>
        public const int LGTaskDescription7630 = 2042093054;
        /// <summary>
        /// LG-TaskConfig-Task-63001-Description-77-3-0
        /// 夜间守护，重新点燃火堆
        /// </summary>
        public const int LGTaskDescription7730 = 836678870;
        /// <summary>
        /// LG-TaskConfig-Task-64002-Description-78-3-0
        /// 护送第一批旅客，击退旅店外的劫匪
        /// </summary>
        public const int LGTaskDescription7830 = 881680017;
        /// <summary>
        /// LG-TaskConfig-Task-64003-Description-79-3-0
        /// 接收旅店老板的来信：旅人的行囊
        /// </summary>
        public const int LGTaskDescription7930 = 1516455547;
        /// <summary>
        /// LG-TaskConfig-Task-64004-Description-80-3-0
        /// 护卫商队，击退村口的伏兵
        /// </summary>
        public const int LGTaskDescription8030 = 1604536880;
        /// <summary>
        /// LG-TaskConfig-Task-64005-Description-81-3-0
        /// 接收商人的来信：失踪的香料车
        /// </summary>
        public const int LGTaskDescription8130 = 1210907550;
        /// <summary>
        /// LG-TaskConfig-Task-64006-Description-82-3-0
        /// 接收铁匠的来信：熄火的锻炉
        /// </summary>
        public const int LGTaskDescription8230 = 267311592;
        /// <summary>
        /// LG-TaskConfig-Task-64007-Description-83-3-0
        /// 晚钟镇 · 夺回传动锯轴
        /// </summary>
        public const int LGTaskDescription8330 = 237462066;
        /// <summary>
        /// LG-TaskConfig-Task-64008-Description-84-3-0
        /// 接收铁匠的来信：矿道遇袭
        /// </summary>
        public const int LGTaskDescription8430 = 1336014696;
        /// <summary>
        /// LG-TaskConfig-Task-64009-Description-85-3-0
        /// 老松锯木场 · 夺回精钢锯片
        /// </summary>
        public const int LGTaskDescription8530 = 1576938342;
        /// <summary>
        /// LG-TaskConfig-Task-64010-Description-86-3-0
        /// 收取加伦的来信：哨塔上的风箱
        /// </summary>
        public const int LGTaskDescription8630 = 610781037;
        /// <summary>
        /// LG-TaskConfig-Task-64011-Description-87-3-0
        /// 鸦栖哨塔 · 夺回军用风箱
        /// </summary>
        public const int LGTaskDescription8730 = 2117175179;
        /// <summary>
        /// LG-TaskConfig-Task-64012-Description-88-3-0
        /// 收取伊芙的来信，帮队友添置护具
        /// </summary>
        public const int LGTaskDescription8830 = 68533205;
        /// <summary>
        /// LG-TaskConfig-Task-64013-Description-89-3-0
        /// 灰水桥 · 夺回精密飞梭
        /// </summary>
        public const int LGTaskDescription8930 = 503127015;
        /// <summary>
        /// LG-TaskConfig-Task-64014-Description-90-3-0
        /// 接收商人的来信：冬季商路
        /// </summary>
        public const int LGTaskDescription9030 = 226218878;
        /// <summary>
        /// LG-TaskConfig-Task-64015-Description-91-3-0
        /// 东渡货栈 · 夺回织机机芯
        /// </summary>
        public const int LGTaskDescription9130 = 2020422876;
        /// <summary>
        /// LG-TaskConfig-Task-64016-Description-92-3-0
        /// 收取铁匠的来信：矿井停转
        /// </summary>
        public const int LGTaskDescription9230 = 1677377278;
        /// <summary>
        /// LG-TaskConfig-Task-64017-Description-93-3-0
        /// 霍恩金矿 · 夺回升降绞盘
        /// </summary>
        public const int LGTaskDescription9330 = 2122520496;
        /// <summary>
        /// LG-TaskConfig-Task-64018-Description-94-3-0
        /// 收取铁匠的来信，追回切割轮
        /// </summary>
        public const int LGTaskDescription9430 = 673983654;
        /// <summary>
        /// LG-TaskConfig-Task-64019-Description-95-3-0
        /// 赤炉工坊 · 夺回宝石切割轮
        /// </summary>
        public const int LGTaskDescription9530 = 1312864412;
        /// <summary>
        /// LG-TaskConfig-Task-64020-Description-96-3-0
        /// 收取商人的来信：失窃的金库锁芯
        /// </summary>
        public const int LGTaskDescription9630 = 482330805;
        /// <summary>
        /// LG-TaskConfig-Task-64021-Description-97-3-0
        /// 断旗营地 · 夺回金库锁芯
        /// </summary>
        public const int LGTaskDescription9730 = 178919923;
        /// <summary>
        /// LG-TaskConfig-Task-64022-Description-98-3-0
        /// 收取商人的来信：黑棘堡的首领
        /// </summary>
        public const int LGTaskDescription9830 = 551031669;
        /// <summary>
        /// LG-TaskConfig-Task-64023-Description-99-3-0
        /// 黑棘堡 · 击败首领，拾取未加工宝石
        /// </summary>
        public const int LGTaskDescription9930 = 1186688023;
        /// <summary>
        /// LG-TaskConfig-Task-64024-Description-100-3-0
        /// 守住铁匠铺，拦截首领的侦察队
        /// </summary>
        public const int LGTaskDescription10030 = 1930653315;
        /// <summary>
        /// LG-TaskConfig-Task-64025-Description-101-3-0
        /// 保护商店前的金库押运队
        /// </summary>
        public const int LGTaskDescription10130 = 788991643;
        /// <summary>
        /// LG-TaskConfig-Task-64026-Description-102-3-0
        /// 保卫旅店里的旅客
        /// </summary>
        public const int LGTaskDescription10230 = 463199795;
        /// <summary>
        /// LG-TaskConfig-Task-64027-Description-103-3-0
        /// 守住铁匠铺，保护矿道运来的金矿石
        /// </summary>
        public const int LGTaskDescription10330 = 1259256387;
        /// <summary>
        /// LG-TaskConfig-Task-64028-Description-104-3-0
        /// 保卫珠宝店的星砂商队
        /// </summary>
        public const int LGTaskDescription10430 = 1853273411;
        /// <summary>
        /// LG-TaskConfig-Task-64029-Description-105-3-0
        /// 保卫旅店，守住冬季补给线
        /// </summary>
        public const int LGTaskDescription10530 = 1105001307;
        /// <summary>
        /// LG-TaskConfig-Task-65003-Description-106-3-0
        /// 秋末·赤焰巨龙来袭！守住生命之泉
        /// </summary>
        public const int LGTaskDescription10630 = 1076182555;
        /// <summary>
        /// LG-TaskConfig-Task-65004-Description-107-3-0
        /// 冬末·寒霜领主来袭！守住生命之泉
        /// </summary>
        public const int LGTaskDescription10730 = 890570621;
        /// <summary>
        /// LG-TaskConfig-Task-65001-Description-108-3-0
        /// 春末·荒林暴君来袭！守住生命之泉
        /// </summary>
        public const int LGTaskDescription10830 = 663285775;
        /// <summary>
        /// LG-TaskConfig-Task-65002-Description-109-3-0
        /// 夏末·烈日统领来袭！守住生命之泉
        /// </summary>
        public const int LGTaskDescription10930 = 1259777557;
        /// <summary>
        /// LG-TaskConfig-Task-65010-Description-110-3-0
        /// 巡防村口，清除游荡的劫匪
        /// </summary>
        public const int LGTaskDescription11030 = 1798694260;
        /// <summary>
        /// LG-TaskConfig-Task-65011-Description-111-3-0
        /// 巡防伐木区，击退袭扰者
        /// </summary>
        public const int LGTaskDescription11130 = 1740720360;
        /// <summary>
        /// LG-TaskConfig-Task-65100-Description-112-3-0
        /// 接收商人的来信：香料告急
        /// </summary>
        public const int LGTaskDescription11230 = 1927362824;
        /// <summary>
        /// LG-TaskConfig-Task-65101-Description-113-3-0
        /// 补货：前往第 1 关取回香料
        /// </summary>
        public const int LGTaskDescription11330 = 1545598804;
        /// <summary>
        /// LG-TaskConfig-Task-65102-Description-114-3-0
        /// 接收铁匠的来信：精铁告急
        /// </summary>
        public const int LGTaskDescription11430 = 122960432;
        /// <summary>
        /// LG-TaskConfig-Task-65103-Description-115-3-0
        /// 补货：前往第 2 关取回精铁
        /// </summary>
        public const int LGTaskDescription11530 = 574165532;
        /// <summary>
        /// LG-TaskConfig-Task-65104-Description-116-3-0
        /// 接收裁缝的来信：霜丝告急
        /// </summary>
        public const int LGTaskDescription11630 = 1158244168;
        /// <summary>
        /// LG-TaskConfig-Task-65105-Description-117-3-0
        /// 补货：前往第 4 关取回霜丝
        /// </summary>
        public const int LGTaskDescription11730 = 359539404;
        /// <summary>
        /// LG-TaskConfig-Task-65106-Description-118-3-0
        /// 接收珠宝商的来信：星砂告急
        /// </summary>
        public const int LGTaskDescription11830 = 507271584;
        /// <summary>
        /// LG-TaskConfig-Task-65107-Description-119-3-0
        /// 补货：前往第 5 关取回星砂
        /// </summary>
        public const int LGTaskDescription11930 = 1398307316;
        /// <summary>
        /// LG-TaskConfig-Task-65200-Description-120-3-0
        /// 小镇营业：接待两批顾客
        /// </summary>
        public const int LGTaskDescription12030 = 158264684;
        /// <summary>
        /// LG-TaskConfig-Task-62024-Description-121-3-0
        /// 重建生命之泉
        /// </summary>
        public const int LGTaskDescription12130 = 1651872208;
        /// <summary>
        /// LG-TaskConfig-Task-62025-Description-122-3-0
        /// 收取加伦的备粮信
        /// </summary>
        public const int LGTaskDescription12230 = 552154194;
        /// <summary>
        /// LG-TaskConfig-Task-62026-Description-123-3-0
        /// 修复一块田，播种小麦
        /// </summary>
        public const int LGTaskDescription12330 = 1667982872;
        /// <summary>
        /// LG-TaskConfig-Task-62027-Description-124-3-0
        /// 听听复活后的加伦怎么说
        /// </summary>
        public const int LGTaskDescription12430 = 585828526;
        /// <summary>
        /// LG-TaskConfig-Task-59034-Description-125-3-0
        /// 与加伦击退医院旁的劫匪
        /// </summary>
        public const int LGTaskDescription12530 = 1568999;
        /// <summary>
        /// LG-TaskConfig-Task-59035-Description-126-3-0
        /// 听医师说明药方
        /// </summary>
        public const int LGTaskDescription12630 = 836703785;
        /// <summary>
        /// LG-TaskConfig-Task-59036-Description-127-3-0
        /// 迎战劫匪，保护火堆
        /// </summary>
        public const int LGTaskDescription12730 = 717072175;
        /// <summary>
        /// LG-TaskConfig-Task-59037-Description-128-3-0
        /// 加伦倒下了，消灭余敌
        /// </summary>
        public const int LGTaskDescription12830 = 763859061;
        /// <summary>
        /// LG-TaskConfig-Task-59038-Description-129-3-0
        /// 前往灵魂医者处复活加伦
        /// </summary>
        public const int LGTaskDescription12930 = 296647503;
        /// <summary>
        /// LG-TaskConfig-Task-59039-Description-130-3-0
        /// 收取医师的药材采购信
        /// </summary>
        public const int LGTaskDescription13030 = 1550846554;
        /// <summary>
        /// LG-TaskConfig-Task-59040-Description-131-3-0
        /// 去商店采购宁神花
        /// </summary>
        public const int LGTaskDescription13130 = 223510781;
        /// <summary>
        /// LG-TaskConfig-Task-59041-Description-132-3-0
        /// 把宁神花送给医师配药
        /// </summary>
        public const int LGTaskDescription13230 = 1263917927;
        /// <summary>
        /// LG-TaskConfig-Task-59042-Description-133-3-0
        /// 跟随伤员去医院购买药水
        /// </summary>
        public const int LGTaskDescription13330 = 1199690969;
        /// <summary>
        /// LG-TaskConfig-Task-59043-Description-134-3-0
        /// 举盾迎战，守卫水井 1/4
        /// </summary>
        public const int LGTaskDescription13430 = 1501364207;
        /// <summary>
        /// LG-TaskConfig-Task-59044-Description-135-3-0
        /// 守住火堆 2/4 · 掩护牧师
        /// </summary>
        public const int LGTaskDescription13530 = 321831621;
        /// <summary>
        /// LG-TaskConfig-Task-59045-Description-136-3-0
        /// 守卫水井 3/4 · 击退骑兵
        /// </summary>
        public const int LGTaskDescription13630 = 2059492415;
        /// <summary>
        /// LG-TaskConfig-Task-59046-Description-137-3-0
        /// 守住火堆 4/4 · 击败飞龙
        /// </summary>
        public const int LGTaskDescription13730 = 1518073497;
        /// <summary>
        /// LG-TaskConfig-Task-65110-Description-138-3-0
        /// 收取旅店老板的食物采购信
        /// </summary>
        public const int LGTaskDescription13830 = 894126065;
        /// <summary>
        /// LG-TaskConfig-Task-65111-Description-139-3-0
        /// 去商店采购小鱼
        /// </summary>
        public const int LGTaskDescription13930 = 1185068049;
        /// <summary>
        /// LG-TaskConfig-Task-65112-Description-140-3-0
        /// 把采购的小鱼交给旅店老板
        /// </summary>
        public const int LGTaskDescription14030 = 2144041636;
        /// <summary>
        /// LG-TaskConfig-Task-59047-Description-141-3-0
        /// 听听旅店老板的请求
        /// </summary>
        public const int LGTaskDescription14130 = 1235465943;
        /// <summary>
        /// LG-TaskConfig-Task-59048-Description-142-3-0
        /// 加伦到旅店购买炸鱼
        /// </summary>
        public const int LGTaskDescription14230 = 237831923;
        /// <summary>
        /// LG-TaskConfig-Task-59049-Description-143-3-0
        /// 和加伦击退水井边的劫匪
        /// </summary>
        public const int LGTaskDescription14330 = 588898675;
        /// <summary>
        /// LG-TaskConfig-Task-59050-Description-144-3-0
        /// 巡视村庄，击退水井旁的援军
        /// </summary>
        public const int LGTaskDescription14430 = 1335134636;
        /// <summary>
        /// LG-TaskConfig-Task-63002-Description-145-3-0
        /// 砍树，补足过夜的木材
        /// </summary>
        public const int LGTaskDescription14530 = 557786943;
        /// <summary>
        /// LG-TaskConfig-Task-65301-Description-146-3-0
        /// 采一株宁神花，补充药材
        /// </summary>
        public const int LGTaskDescription14630 = 511712996;
        /// <summary>
        /// LG-TaskConfig-Task-65302-Description-147-3-0
        /// 到林地砍取两份木材
        /// </summary>
        public const int LGTaskDescription14730 = 1386959986;
        /// <summary>
        /// LG-TaskConfig-Task-65303-Description-148-3-0
        /// 击退袭击水井的劫匪
        /// </summary>
        public const int LGTaskDescription14830 = 1580494600;
        /// <summary>
        /// LG-TaskConfig-Task-65304-Description-149-3-0
        /// 击退袭击旅店的劫匪
        /// </summary>
        public const int LGTaskDescription14930 = 916422426;
        /// <summary>
        /// LG-TaskConfig-Task-65310-Description-150-3-0
        /// 收取医师的备货信
        /// </summary>
        public const int LGTaskDescription15030 = 1767068425;
        /// <summary>
        /// LG-TaskConfig-Task-65311-Description-151-3-0
        /// 为医师采一株宁神花
        /// </summary>
        public const int LGTaskDescription15130 = 1566958341;
        /// <summary>
        /// LG-TaskConfig-Task-65312-Description-152-3-0
        /// 把宁神花送到医院配药
        /// </summary>
        public const int LGTaskDescription15230 = 1234843205;
        /// <summary>
        /// LG-TaskConfig-Task-65320-Description-153-3-0
        /// 收取旅店老板的备货信
        /// </summary>
        public const int LGTaskDescription15330 = 1131279527;
        /// <summary>
        /// LG-TaskConfig-Task-65321-Description-154-3-0
        /// 去商店买一条小鱼
        /// </summary>
        public const int LGTaskDescription15430 = 623147645;
        /// <summary>
        /// LG-TaskConfig-Task-65322-Description-155-3-0
        /// 把小鱼交给旅店老板
        /// </summary>
        public const int LGTaskDescription15530 = 456036895;
        /// <summary>
        /// LG-TaskConfig-Task-62028-Description-156-3-0
        /// 等伐木工送回第一份木材
        /// </summary>
        public const int LGTaskDescription15630 = 1626987942;
        /// <summary>
        /// LG-TaskConfig-Task-62029-Description-157-3-0
        /// 保卫伐木场，击退劫匪
        /// </summary>
        public const int LGTaskDescription15730 = 1493900034;
        /// <summary>
        /// LG-TaskConfig-Task-59051-Description-158-3-0
        /// 听听加伦的伤情
        /// </summary>
        public const int LGTaskDescription15830 = 639961674;
        /// <summary>
        /// LG-TaskConfig-Task-68001-Description-159-3-0
        /// 在狮鹫驿站雇佣洛恩
        /// </summary>
        public const int LGTaskDescription15930 = 1549799992;
        /// <summary>
        /// LG-TaskConfig-Task-68002-Description-160-3-0
        /// 在狮鹫驿站雇佣布鲁诺
        /// </summary>
        public const int LGTaskDescription16030 = 1189543905;
        /// <summary>
        /// LG-TaskConfig-Task-68003-Description-161-3-0
        /// 在狮鹫驿站雇佣格雷
        /// </summary>
        public const int LGTaskDescription16130 = 430245637;
        /// <summary>
        /// LG-TaskConfig-Task-68006-Description-162-3-0
        /// 在狮鹫驿站雇佣夜莺
        /// </summary>
        public const int LGTaskDescription16230 = 1863273399;
        /// <summary>
        /// LG-TaskConfig-Task-68008-Description-163-3-0
        /// 在狮鹫驿站雇佣诺拉
        /// </summary>
        public const int LGTaskDescription16330 = 1062523046;
        /// <summary>
        /// LG-TaskConfig-Task-68009-Description-164-3-0
        /// 在狮鹫驿站雇佣暮鸦
        /// </summary>
        public const int LGTaskDescription16430 = 369352576;
        /// <summary>
        /// LG-TaskConfig-Task-68010-Description-165-3-0
        /// 在狮鹫驿站雇佣雪莉
        /// </summary>
        public const int LGTaskDescription16530 = 2130152265;
        /// <summary>
        /// LG-TaskConfig-Task-68012-Description-166-3-0
        /// 在狮鹫驿站雇佣维恩
        /// </summary>
        public const int LGTaskDescription16630 = 660376046;
        /// <summary>
        /// LG-TaskConfig-Task-68013-Description-167-3-0
        /// 在狮鹫驿站雇佣芬恩
        /// </summary>
        public const int LGTaskDescription16730 = 593927450;
        /// <summary>
        /// LG-TaskConfig-Task-68015-Description-168-3-0
        /// 在狮鹫驿站雇佣罗莎
        /// </summary>
        public const int LGTaskDescription16830 = 622936917;
        /// <summary>
        /// LG-TaskConfig-Task-68016-Description-169-3-0
        /// 在狮鹫驿站雇佣雷鸣
        /// </summary>
        public const int LGTaskDescription16930 = 1147567691;
        /// <summary>
        /// LG-TaskConfig-Task-68017-Description-170-3-0
        /// 在狮鹫驿站雇佣石牙
        /// </summary>
        public const int LGTaskDescription17030 = 173957862;
        /// <summary>
        /// LG-TaskConfig-Task-68018-Description-171-3-0
        /// 在狮鹫驿站雇佣清泉
        /// </summary>
        public const int LGTaskDescription17130 = 1469701960;
        /// <summary>
        /// LG-TaskConfig-Task-68019-Description-172-3-0
        /// 在狮鹫驿站雇佣晨曦
        /// </summary>
        public const int LGTaskDescription17230 = 1830547830;
        /// <summary>
        /// LG-TaskConfig-Task-68020-Description-173-3-0
        /// 在狮鹫驿站雇佣铁誓
        /// </summary>
        public const int LGTaskDescription17330 = 1270423817;
        /// <summary>
        /// LG-TaskConfig-Task-68021-Description-174-3-0
        /// 在狮鹫驿站雇佣莱昂
        /// </summary>
        public const int LGTaskDescription17430 = 265598983;
        /// <summary>
        /// LG-TaskConfig-Task-59052-Description-175-3-0
        /// 击退水井旁的劫匪，找回修建物资
        /// </summary>
        public const int LGTaskDescription17530 = 1461407442;
        /// <summary>
        /// LG-TaskConfig-Task-64030-Description-176-3-0
        /// 收取加伦的来信，查看宝石用途
        /// </summary>
        public const int LGTaskDescription17630 = 33600483;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-501-Category-3-4-0
        /// 单手剑
        /// </summary>
        public const int LGWorkshopItemCategory340 = 323873648;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-502-Title-4-3-0
        /// 木圆盾
        /// </summary>
        public const int LGWorkshopItemTitle430 = 1065413439;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-502-Category-4-4-0
        /// 盾牌
        /// </summary>
        public const int LGWorkshopItemCategory440 = 885430146;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-503-Title-5-3-0
        /// 双刃斧
        /// </summary>
        public const int LGWorkshopItemTitle530 = 724214411;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-503-Category-5-4-0
        /// 战斧
        /// </summary>
        public const int LGWorkshopItemCategory540 = 669077752;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-504-Title-6-3-0
        /// 猎弓
        /// </summary>
        public const int LGWorkshopItemTitle630 = 726279415;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-504-Category-6-4-0
        /// 弓
        /// </summary>
        public const int LGWorkshopItemCategory640 = 1128717454;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-505-Title-7-3-0
        /// 绿晶杖
        /// </summary>
        public const int LGWorkshopItemTitle730 = 1528607851;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-505-Category-7-4-0
        /// 法杖
        /// </summary>
        public const int LGWorkshopItemCategory740 = 1759909464;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-506-Title-8-3-0
        /// 金柄剑
        /// </summary>
        public const int LGWorkshopItemTitle830 = 1204526303;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-507-Title-9-3-0
        /// 赤鹰盾
        /// </summary>
        public const int LGWorkshopItemTitle930 = 1468925587;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-508-Title-10-3-0
        /// 辉光重剑
        /// </summary>
        public const int LGWorkshopItemTitle1030 = 1260785172;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-508-Category-10-4-0
        /// 重剑
        /// </summary>
        public const int LGWorkshopItemCategory1040 = 1573282209;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-801-Title-11-3-0
        /// 旅人短衣
        /// </summary>
        public const int LGWorkshopItemTitle1130 = 1537525531;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-801-Category-11-4-0
        /// 布甲
        /// </summary>
        public const int LGWorkshopItemCategory1140 = 80560186;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-802-Title-12-3-0
        /// 皮腰带
        /// </summary>
        public const int LGWorkshopItemTitle1230 = 786352445;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-804-Title-14-3-0
        /// 短皮靴
        /// </summary>
        public const int LGWorkshopItemTitle1430 = 280121525;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-804-Category-14-4-0
        /// 鞋靴
        /// </summary>
        public const int LGWorkshopItemCategory1440 = 937908062;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-805-Title-15-3-0
        /// 亚麻长衫
        /// </summary>
        public const int LGWorkshopItemTitle1530 = 780605571;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-806-Title-16-3-0
        /// 星纹帽
        /// </summary>
        public const int LGWorkshopItemTitle1630 = 1009559469;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-807-Title-17-3-0
        /// 猎风皮盔
        /// </summary>
        public const int LGWorkshopItemTitle1730 = 1520349559;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-808-Title-18-3-0
        /// 银线战衣
        /// </summary>
        public const int LGWorkshopItemTitle1830 = 1059752693;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-808-Category-18-4-0
        /// 护甲
        /// </summary>
        public const int LGWorkshopItemCategory1840 = 2124839478;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-701-Title-19-3-0
        /// 木纹印戒
        /// </summary>
        public const int LGWorkshopItemTitle1930 = 950409312;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-701-Category-19-4-0
        /// 印戒
        /// </summary>
        public const int LGWorkshopItemCategory1940 = 100849351;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-702-Title-20-3-0
        /// 蓝金印戒
        /// </summary>
        public const int LGWorkshopItemTitle2030 = 582480987;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-703-Title-21-3-0
        /// 红银印戒
        /// </summary>
        public const int LGWorkshopItemTitle2130 = 439901441;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-704-Title-22-3-0
        /// 碧银印戒
        /// </summary>
        public const int LGWorkshopItemTitle2230 = 279279775;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-705-Title-23-3-0
        /// 红石银戒
        /// </summary>
        public const int LGWorkshopItemTitle2330 = 138644369;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-705-Category-23-4-0
        /// 宝戒
        /// </summary>
        public const int LGWorkshopItemCategory2340 = 1890700902;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-706-Title-24-3-0
        /// 蓝石金戒
        /// </summary>
        public const int LGWorkshopItemTitle2430 = 795564379;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-707-Category-25-4-0
        /// 宝石
        /// </summary>
        public const int LGWorkshopItemCategory2540 = 306230342;
        /// <summary>
        /// LG-WorkshopItemConfig-WorkshopItem-708-Title-26-3-0
        /// 星海宝戒
        /// </summary>
        public const int LGWorkshopItemTitle2630 = 1558547511;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-51-Title-3-3-0
        /// 锻造入门
        /// </summary>
        public const int LGWorkshopTierTitle330 = 1456438441;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-51-Benefit-3-4-0
        /// 锻打剑斧，制作猎弓和圆盾。
        /// </summary>
        public const int LGWorkshopTierBenefit340 = 1565361593;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-52-Title-4-3-0
        /// 精工锻造
        /// </summary>
        public const int LGWorkshopTierTitle430 = 1351150485;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-52-Benefit-4-4-0
        /// 可选择武器属性方向，修复高阶武器。
        /// </summary>
        public const int LGWorkshopTierBenefit440 = 1967675565;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-53-Title-5-3-0
        /// 大师锻炉
        /// </summary>
        public const int LGWorkshopTierTitle530 = 612435561;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-53-Benefit-5-4-0
        /// 按首领图纸定制稀有武器和盾牌。
        /// </summary>
        public const int LGWorkshopTierBenefit540 = 1100682337;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-81-Title-6-3-0
        /// 基础裁衣
        /// </summary>
        public const int LGWorkshopTierTitle630 = 2080661379;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-81-Benefit-6-4-0
        /// 缝制布衣和轻便的皮具。
        /// </summary>
        public const int LGWorkshopTierBenefit640 = 1843767363;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-82-Title-7-3-0
        /// 精细缝纫
        /// </summary>
        public const int LGWorkshopTierTitle730 = 56554873;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-82-Benefit-7-4-0
        /// 按英雄专精制作护具，承接多件订单。
        /// </summary>
        public const int LGWorkshopTierBenefit740 = 888907609;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-83-Title-8-3-0
        /// 远征制衣
        /// </summary>
        public const int LGWorkshopTierTitle830 = 991219651;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-83-Benefit-8-4-0
        /// 缝制远征套装和高阶护具。
        /// </summary>
        public const int LGWorkshopTierBenefit840 = 101030995;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-71-Title-9-3-0
        /// 戒托成型
        /// </summary>
        public const int LGWorkshopTierTitle930 = 758598713;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-71-Benefit-9-4-0
        /// 打磨戒托，制作各式印戒。
        /// </summary>
        public const int LGWorkshopTierBenefit940 = 1156359953;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-72-Title-10-3-0
        /// 宝石切割
        /// </summary>
        public const int LGWorkshopTierTitle1030 = 1228764262;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-72-Benefit-10-4-0
        /// 选定首饰的主属性，承接定制订单。
        /// </summary>
        public const int LGWorkshopTierBenefit1040 = 573739992;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-73-Title-11-3-0
        /// 大师镶嵌
        /// </summary>
        public const int LGWorkshopTierTitle1130 = 831839504;
        /// <summary>
        /// LG-WorkshopTierConfig-WorkshopTier-73-Benefit-11-4-0
        /// 加工稀有晶石，解锁高阶珠宝镶嵌。
        /// </summary>
        public const int LGWorkshopTierBenefit1140 = 1783328426;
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