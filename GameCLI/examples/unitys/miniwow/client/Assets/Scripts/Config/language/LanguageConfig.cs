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
        /// LG-ArenaRobotConfig-ArenaRobot-1-Name-3-1-0
        /// 竞技场守卫
        /// </summary>
        public const int LGArenaRobotName310 = 1477020811;
        /// <summary>
        /// LG-ArenaItemConfig-ArenaItem-70001-Name-3-1-0
        /// 金币
        /// </summary>
        public const int LGArenaItemName310 = 1724988236;
        /// <summary>
        /// LG-ArenaItemConfig-ArenaItem-70008-Name-4-1-0
        /// 永恒晶钻
        /// </summary>
        public const int LGArenaItemName410 = 1259093480;
        /// <summary>
        /// LG-ArenaItemConfig-ArenaItem-70041-Name-5-1-0
        /// 决斗凭证
        /// </summary>
        public const int LGArenaItemName510 = 45863938;
        /// <summary>
        /// LG-ArenaItemConfig-ArenaItem-70042-Name-6-1-0
        /// 竞技代币
        /// </summary>
        public const int LGArenaItemName610 = 595931536;
        /// <summary>
        /// LG-ArenaItemConfig-ArenaItem-81001-Name-7-1-0
        /// 狮鹫哨
        /// </summary>
        public const int LGArenaItemName710 = 1197805632;
        /// <summary>
        /// LG-ArenaItemConfig-ArenaItem-83008-Name-8-1-0
        /// 副本号角
        /// </summary>
        public const int LGArenaItemName810 = 798418170;
        /// <summary>
        /// LG-ArenaItemConfig-ArenaItem-190002-Name-9-1-0
        /// 史诗共鸣石
        /// </summary>
        public const int LGArenaItemName910 = 375226206;
        /// <summary>
        /// LG-ArenaItemConfig-ArenaItem-190003-Name-10-1-0
        /// 稀有共鸣石
        /// </summary>
        public const int LGArenaItemName1010 = 1707512595;
        /// <summary>
        /// LG-ArenaItemConfig-ArenaItem-190004-Name-11-1-0
        /// 藏品卷轴
        /// </summary>
        public const int LGArenaItemName1110 = 1113289733;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-10001-Context-3-2-0
        /// 该入口尚未解锁
        /// </summary>
        public const int LGCommonTextContext320 = 102251217;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-10002-Context-4-2-0
        /// 入口配置无效
        /// </summary>
        public const int LGCommonTextContext420 = 896232473;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-10003-Context-5-2-0
        /// 该系统尚未接入
        /// </summary>
        public const int LGCommonTextContext520 = 1796461769;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-20001-Context-6-2-0
        /// 通过其他玩家分享的链接，可助威他人采集
        /// </summary>
        public const int LGCommonTextContext620 = 1431276171;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30001-Context-7-2-0
        /// 跳过剧情
        /// </summary>
        public const int LGCommonTextContext720 = 491674763;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30002-Context-8-2-0
        /// 是否确认跳过剧情？
        /// </summary>
        public const int LGCommonTextContext820 = 242289651;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30003-Context-9-2-0
        /// 继续
        /// </summary>
        public const int LGCommonTextContext920 = 986178619;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30004-Context-10-2-0
        /// 继续观看
        /// </summary>
        public const int LGCommonTextContext1020 = 649505390;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30005-Context-11-2-0
        /// 前往水井取水，救出被困村民
        /// </summary>
        public const int LGCommonTextContext1120 = 716605408;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30006-Context-12-2-0
        /// 前往交易行，使用 {0} 份水救火
        /// </summary>
        public const int LGCommonTextContext1220 = 1219785518;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30007-Context-13-2-0
        /// 正在救火…
        /// </summary>
        public const int LGCommonTextContext1320 = 2062299876;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30008-Context-14-2-0
        /// 任务完成 · 点击领取
        /// </summary>
        public const int LGCommonTextContext1420 = 1564523158;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30009-Context-15-2-0
        /// 任务 {0} · {1}
        /// </summary>
        public const int LGCommonTextContext1520 = 1472544008;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30010-Context-16-2-0
        /// 救火的水 {0}/{1}
        /// </summary>
        public const int LGCommonTextContext1620 = 86867223;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30011-Context-17-2-0
        /// 救火
        /// </summary>
        public const int LGCommonTextContext1720 = 2052942569;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30012-Context-18-2-0
        /// 剧情视频加载失败，请重试或跳过
        /// </summary>
        public const int LGCommonTextContext1820 = 1219562855;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30013-Context-19-2-0
        /// 重试
        /// </summary>
        public const int LGCommonTextContext1920 = 1199433285;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30014-Context-20-2-0
        /// 牧师
        /// </summary>
        public const int LGCommonTextContext2020 = 431670586;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30015-Context-21-2-0
        /// 商人
        /// </summary>
        public const int LGCommonTextContext2120 = 108111572;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30016-Context-22-2-0
        /// 火还没灭！村子到处都有人被困。先去水井打水救他们出来！
        /// </summary>
        public const int LGCommonTextContext2220 = 1201651642;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30017-Context-23-2-0
        /// 货架还在，账册也没烧完。等我好好整理一下，英雄们带回来的东西就有地方卖了。
        /// </summary>
        public const int LGCommonTextContext2320 = 1555936888;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30019-Context-25-2-0
        /// 旅店老板
        /// </summary>
        public const int LGCommonTextContext2520 = 2060188468;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30020-Context-26-2-0
        /// 十分感谢你，这边剩下的就交给我吧，修整一下旅店就能恢复给大家做饭了。
        /// 你先去隔壁看看，那边也需要帮忙。
        /// </summary>
        public const int LGCommonTextContext2620 = 842283609;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30021-Context-27-2-0
        /// 前往旅店，使用 {0} 份水救火
        /// </summary>
        public const int LGCommonTextContext2720 = 1151424531;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30022-Context-28-2-0
        /// 前往医院，使用 {0} 份水救火
        /// </summary>
        public const int LGCommonTextContext2820 = 1358272729;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30023-Context-29-2-0
        /// 取水
        /// </summary>
        public const int LGCommonTextContext2920 = 177970127;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30024-Context-30-2-0
        /// 清理
        /// </summary>
        public const int LGCommonTextContext3020 = 802931334;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30025-Context-31-2-0
        /// 救人
        /// </summary>
        public const int LGCommonTextContext3120 = 1188089424;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30026-Context-32-2-0
        /// 点击清理倒塌的横梁
        /// </summary>
        public const int LGCommonTextContext3220 = 12258670;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30027-Context-33-2-0
        /// 点击救出困住的人
        /// </summary>
        public const int LGCommonTextContext3320 = 909053292;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30028-Context-34-2-0
        /// 剩余 {0:0.0} 秒
        /// </summary>
        public const int LGCommonTextContext3420 = 1786167478;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30029-Context-35-2-0
        /// 救援完成，正在领取任务
        /// </summary>
        public const int LGCommonTextContext3520 = 2033717024;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30101-Context-36-2-0
        /// 石盾加伦（战士）
        /// </summary>
        public const int LGCommonTextContext3620 = 999511386;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30102-Context-37-2-0
        /// 咳……我还活着。这条命是你从火里抢回来的。给我一把剑，我会为斯坦恩村而战。
        /// </summary>
        public const int LGCommonTextContext3720 = 1784081962;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30103-Context-38-2-0
        /// 招募加伦
        /// </summary>
        public const int LGCommonTextContext3820 = 1691363286;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30104-Context-39-2-0
        /// 修复医院
        /// </summary>
        public const int LGCommonTextContext3920 = 1526948022;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30105-Context-40-2-0
        /// 火是灭了……可病床、药柜和治疗台都毁了。如果不马上修好医院，这些伤员撑不过今晚....
        /// 修复费用：{0} 金币
        /// </summary>
        public const int LGCommonTextContext4020 = 556728399;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30107-Context-42-2-0
        /// 交易行 · 宁神花
        /// </summary>
        public const int LGCommonTextContext4220 = 1355902083;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30108-Context-43-2-0
        /// 购买 1 份宁神花：{0} 金币
        /// 用于在医院生产微效药剂。
        /// </summary>
        public const int LGCommonTextContext4320 = 372696163;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30109-Context-44-2-0
        /// 购买宁神花
        /// </summary>
        public const int LGCommonTextContext4420 = 578341175;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30110-Context-45-2-0
        /// 医院 · 药剂生产
        /// </summary>
        public const int LGCommonTextContext4520 = 1830544114;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30111-Context-46-2-0
        /// 消耗 {0} 份宁神花，生产 {1} 份微效药剂。
        /// </summary>
        public const int LGCommonTextContext4620 = 187166646;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30112-Context-47-2-0
        /// 生产微效药剂
        /// </summary>
        public const int LGCommonTextContext4720 = 1864794166;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30113-Context-48-2-0
        /// 加伦疗伤
        /// </summary>
        public const int LGCommonTextContext4820 = 1358161906;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30114-Context-49-2-0
        /// 加伦正在前往医院。抵达后使用 1 份微效药剂疗伤。
        /// </summary>
        public const int LGCommonTextContext4920 = 2104276066;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30115-Context-50-2-0
        /// 前往医院
        /// </summary>
        public const int LGCommonTextContext5020 = 1722245789;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30116-Context-51-2-0
        /// 金币 {0}　宁神花 {1}　微效药剂 {2}
        /// </summary>
        public const int LGCommonTextContext5120 = 1124903249;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30117-Context-52-2-0
        /// 已招募石盾加伦
        /// 加伦已加入村庄，接下来修复医院为他疗伤。
        /// </summary>
        public const int LGCommonTextContext5220 = 1737902673;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30118-Context-53-2-0
        /// 加伦生命 {0}%　治疗剩余 {1:0.0} 秒
        /// </summary>
        public const int LGCommonTextContext5320 = 352359909;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30119-Context-54-2-0
        /// 条件不足，请检查金币、材料和前置任务。
        /// </summary>
        public const int LGCommonTextContext5420 = 499880637;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30120-Context-55-2-0
        /// 加伦已完成治疗，任务完成后点击领取。
        /// </summary>
        public const int LGCommonTextContext5520 = 1635707390;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30121-Context-56-2-0
        /// 操作完成 · 点击领取任务奖励
        /// </summary>
        public const int LGCommonTextContext5620 = 2068645570;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30122-Context-57-2-0
        /// 确认获得
        /// </summary>
        public const int LGCommonTextContext5720 = 2045506490;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30123-Context-58-2-0
        /// 后续任务：{0}
        /// </summary>
        public const int LGCommonTextContext5820 = 307852366;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30124-Context-59-2-0
        /// 领取奖励
        /// </summary>
        public const int LGCommonTextContext5920 = 1079753566;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30125-Context-60-2-0
        /// 正在疗伤
        /// </summary>
        public const int LGCommonTextContext6020 = 1310097651;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30126-Context-61-2-0
        /// 前往医院中
        /// </summary>
        public const int LGCommonTextContext6120 = 1338134531;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30201-Context-62-2-0
        /// 医院
        /// </summary>
        public const int LGCommonTextContext6220 = 898224172;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-240003-Context-65-2-0
        /// 英雄们常用的货币
        /// </summary>
        public const int LGCommonTextContext6520 = 1333702558;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254002-Context-66-2-0
        /// 宁神花
        /// </summary>
        public const int LGCommonTextContext6620 = 1918913023;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254003-Context-67-2-0
        /// 常见的草药，可以在简单难度的探索中获得
        /// </summary>
        public const int LGCommonTextContext6720 = 1484770569;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254004-Context-68-2-0
        /// 银叶草
        /// </summary>
        public const int LGCommonTextContext6820 = 800943675;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254005-Context-69-2-0
        /// 优质的草药，可以在中等难度的探索中获得
        /// </summary>
        public const int LGCommonTextContext6920 = 869966689;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254006-Context-70-2-0
        /// 皇血草
        /// </summary>
        public const int LGCommonTextContext7020 = 704738280;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254007-Context-71-2-0
        /// 稀有的草药，可以在困难难度的探索中获得
        /// </summary>
        public const int LGCommonTextContext7120 = 945431138;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254008-Context-72-2-0
        /// 哀伤苔
        /// </summary>
        public const int LGCommonTextContext7220 = 36499836;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254009-Context-73-2-0
        /// 珍贵的草药，可以在噩梦难度的探索中获得
        /// </summary>
        public const int LGCommonTextContext7320 = 1664542146;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254010-Context-74-2-0
        /// 冰盖草
        /// </summary>
        public const int LGCommonTextContext7420 = 1348180185;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254011-Context-75-2-0
        /// 传说的草药，可以在地狱难度的探索中获得
        /// </summary>
        public const int LGCommonTextContext7520 = 1371904535;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254012-Context-76-2-0
        /// 曦光草
        /// </summary>
        public const int LGCommonTextContext7620 = 546803677;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254202-Context-78-2-0
        /// 微效药剂
        /// </summary>
        public const int LGCommonTextContext7820 = 735181770;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254203-Context-79-2-0
        /// 恢复英雄生命
        /// </summary>
        public const int LGCommonTextContext7920 = 665483044;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254204-Context-80-2-0
        /// 次级药剂
        /// </summary>
        public const int LGCommonTextContext8020 = 1421093603;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254206-Context-82-2-0
        /// 普通药剂
        /// </summary>
        public const int LGCommonTextContext8220 = 1613597983;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254208-Context-84-2-0
        /// 强效药剂
        /// </summary>
        public const int LGCommonTextContext8420 = 1084681227;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254210-Context-86-2-0
        /// 超强药剂
        /// </summary>
        public const int LGCommonTextContext8620 = 1800264990;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254212-Context-88-2-0
        /// 特效药剂
        /// </summary>
        public const int LGCommonTextContext8820 = 859608450;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30203-Context-90-2-0
        /// 修复
        /// </summary>
        public const int LGCommonTextContext9020 = 757645431;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30204-Context-91-2-0
        /// 进入
        /// </summary>
        public const int LGCommonTextContext9120 = 928544323;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30205-Context-92-2-0
        /// Lv.{0} 医院
        /// </summary>
        public const int LGCommonTextContext9220 = 1930984407;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30206-Context-93-2-0
        /// 收益 +{0}%    耗时 −{1}秒    容量 {2}人
        /// </summary>
        public const int LGCommonTextContext9320 = 1116575571;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30207-Context-94-2-0
        /// 恢复生命 {0}%    使用时间 {1}秒
        /// 英雄消费价格 {2} 金币
        /// </summary>
        public const int LGCommonTextContext9420 = 1686576007;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30208-Context-95-2-0
        /// 库存 {0}
        /// </summary>
        public const int LGCommonTextContext9520 = 634669387;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30209-Context-96-2-0
        /// 原料 {0} · 点击生产
        /// </summary>
        public const int LGCommonTextContext9620 = 1264826663;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30210-Context-97-2-0
        /// 返回村庄
        /// </summary>
        public const int LGCommonTextContext9720 = 1892663962;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30211-Context-98-2-0
        /// 暂无英雄疗伤
        /// </summary>
        public const int LGCommonTextContext9820 = 93904366;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30212-Context-99-2-0
        /// 加伦  生命 {0}%  治疗剩余 {1:0.0}秒
        /// </summary>
        public const int LGCommonTextContext9920 = 307268466;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30213-Context-100-2-0
        /// 加伦正在前往医院
        /// </summary>
        public const int LGCommonTextContext10020 = 1289128564;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30214-Context-101-2-0
        /// 加伦已恢复生命
        /// </summary>
        public const int LGCommonTextContext10120 = 1748747770;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30215-Context-102-2-0
        /// 宁神花不足，请前往交易行购买
        /// </summary>
        public const int LGCommonTextContext10220 = 565098052;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30216-Context-103-2-0
        /// 金币不足，无法修复医院
        /// </summary>
        public const int LGCommonTextContext10320 = 514966334;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30217-Context-104-2-0
        /// 生产中 {0:0.0}秒
        /// </summary>
        public const int LGCommonTextContext10420 = 446695092;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30218-Context-105-2-0
        /// 下一等级需公会等级 {0}
        /// </summary>
        public const int LGCommonTextContext10520 = 642993866;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30219-Context-106-2-0
        /// 任务：{0}
        /// </summary>
        public const int LGCommonTextContext10620 = 239300916;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30220-Context-107-2-0
        /// 医院收入 {0}
        /// </summary>
        public const int LGCommonTextContext10720 = 1058470479;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30221-Context-108-2-0
        /// 材料
        /// </summary>
        public const int LGCommonTextContext10820 = 110218249;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30222-Context-109-2-0
        /// 药剂
        /// </summary>
        public const int LGCommonTextContext10920 = 1565581519;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30223-Context-110-2-0
        /// 金币 {0}
        /// </summary>
        public const int LGCommonTextContext11020 = 1598924330;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30224-Context-111-2-0
        /// 铁匠
        /// </summary>
        public const int LGCommonTextContext11120 = 1267141660;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-322012-Context-116-2-0
        /// 美味小鱼
        /// </summary>
        public const int LGCommonTextContext11620 = 862793766;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-322013-Context-117-2-0
        /// 常见的食材，可以在简单难度的探索中获得
        /// </summary>
        public const int LGCommonTextContext11720 = 950238674;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-322022-Context-118-2-0
        /// 铜锭
        /// </summary>
        public const int LGCommonTextContext11820 = 514722471;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-322023-Context-119-2-0
        /// 打造10级装备的基础材料，由最基础的金属矿石熔炼而成，广泛分布于新手区域矿山，质地柔软易加工，是初学者制作各类基础物品的必备之物。
        /// </summary>
        public const int LGCommonTextContext11920 = 191521539;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30301-Context-120-2-0
        /// 交易行
        /// </summary>
        public const int LGCommonTextContext12020 = 3901722;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30303-Context-122-2-0
        /// 装备交易尚未开放
        /// </summary>
        public const int LGCommonTextContext12220 = 1371441110;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30305-Context-124-2-0
        /// 剩余 {0}
        /// </summary>
        public const int LGCommonTextContext12420 = 2043833474;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30306-Context-125-2-0
        /// 已拥有 {0}
        /// </summary>
        public const int LGCommonTextContext12520 = 855294276;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30307-Context-126-2-0
        /// 购买
        /// </summary>
        public const int LGCommonTextContext12620 = 207247974;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30308-Context-127-2-0
        /// 取消
        /// </summary>
        public const int LGCommonTextContext12720 = 725532604;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30310-Context-129-2-0
        /// 购买数量
        /// </summary>
        public const int LGCommonTextContext12920 = 1050112299;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30311-Context-130-2-0
        /// 总价 {0} 金币
        /// </summary>
        public const int LGCommonTextContext13020 = 1563026106;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30312-Context-131-2-0
        /// 金币不足
        /// </summary>
        public const int LGCommonTextContext13120 = 1362014188;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30313-Context-132-2-0
        /// 商品余量不足
        /// </summary>
        public const int LGCommonTextContext13220 = 1938679106;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30314-Context-133-2-0
        /// 请先完成医院修复任务
        /// </summary>
        public const int LGCommonTextContext13320 = 636418328;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30315-Context-134-2-0
        /// 购买成功
        /// </summary>
        public const int LGCommonTextContext13420 = 235622962;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30316-Context-135-2-0
        /// 请选择商品
        /// </summary>
        public const int LGCommonTextContext13520 = 1576572276;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30317-Context-136-2-0
        /// 数量超出可购买范围
        /// </summary>
        public const int LGCommonTextContext13620 = 622195466;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30322-Context-141-2-0
        /// 确定购买
        /// </summary>
        public const int LGCommonTextContext14120 = 537071148;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30323-Context-142-2-0
        /// 10级材料
        /// </summary>
        public const int LGCommonTextContext14220 = 1044217234;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30401-Context-143-2-0
        /// 提升等级可增加经营收益
        /// </summary>
        public const int LGCommonTextContext14320 = 124942124;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30402-Context-144-2-0
        /// 自动生产
        /// </summary>
        public const int LGCommonTextContext14420 = 1906809348;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30403-Context-145-2-0
        /// 没有商品了，请尽快制作
        /// </summary>
        public const int LGCommonTextContext14520 = 533929052;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30404-Context-146-2-0
        /// 点击材料即可开始生产
        /// </summary>
        public const int LGCommonTextContext14620 = 1916956604;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30405-Context-147-2-0
        /// {0}级 医院
        /// </summary>
        public const int LGCommonTextContext14720 = 1583417380;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30406-Context-148-2-0
        /// 原材料
        /// </summary>
        public const int LGCommonTextContext14820 = 1469979132;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30407-Context-149-2-0
        /// 成品
        /// </summary>
        public const int LGCommonTextContext14920 = 1802730868;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254024-Context-152-2-0
        /// 夜鳞鲷鱼
        /// </summary>
        public const int LGCommonTextContext15220 = 1312916185;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254025-Context-153-2-0
        /// 优质的食材，可以在中等难度的探索中获得
        /// </summary>
        public const int LGCommonTextContext15320 = 2005836245;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254026-Context-154-2-0
        /// 银头鲑鱼
        /// </summary>
        public const int LGCommonTextContext15420 = 1624600437;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254027-Context-155-2-0
        /// 稀有的食材，可以在困难难度的探索中获得
        /// </summary>
        public const int LGCommonTextContext15520 = 1723918345;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254028-Context-156-2-0
        /// 黑爪龙虾
        /// </summary>
        public const int LGCommonTextContext15620 = 1638110249;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254029-Context-157-2-0
        /// 珍贵的食材，可以在噩梦难度的探索中获得
        /// </summary>
        public const int LGCommonTextContext15720 = 821758573;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254030-Context-158-2-0
        /// 帝王鲑鱼
        /// </summary>
        public const int LGCommonTextContext15820 = 942252934;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254031-Context-159-2-0
        /// 传说的食材，可以在地狱难度的探索中获得
        /// </summary>
        public const int LGCommonTextContext15920 = 711358202;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254032-Context-160-2-0
        /// 澄光石斑
        /// </summary>
        public const int LGCommonTextContext16020 = 1337959623;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254222-Context-162-2-0
        /// 炸鱼
        /// </summary>
        public const int LGCommonTextContext16220 = 1792534030;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254223-Context-163-2-0
        /// 恢复英雄行动力
        /// </summary>
        public const int LGCommonTextContext16320 = 1925501874;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254224-Context-164-2-0
        /// 夜鳞鱼汤
        /// </summary>
        public const int LGCommonTextContext16420 = 486252842;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254226-Context-166-2-0
        /// 腌制鲑鱼
        /// </summary>
        public const int LGCommonTextContext16620 = 27090206;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254228-Context-168-2-0
        /// 香辣龙虾
        /// </summary>
        public const int LGCommonTextContext16820 = 820838370;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254230-Context-170-2-0
        /// 水煮帝鲑
        /// </summary>
        public const int LGCommonTextContext17020 = 509880958;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-254232-Context-172-2-0
        /// 深海石斑
        /// </summary>
        public const int LGCommonTextContext17220 = 2086570846;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30501-Context-174-2-0
        /// 旅店
        /// </summary>
        public const int LGCommonTextContext17420 = 1746919497;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30502-Context-175-2-0
        /// {0}级 旅店
        /// </summary>
        public const int LGCommonTextContext17520 = 1400107395;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30503-Context-176-2-0
        /// 恢复行动力 {0}% · 用餐 {1}秒 · 英雄支付 {2}金币
        /// </summary>
        public const int LGCommonTextContext17620 = 412515217;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30504-Context-177-2-0
        /// 修复旅店：{0}金币
        /// </summary>
        public const int LGCommonTextContext17720 = 367420207;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30505-Context-178-2-0
        /// 完成并领取医院修复任务后开放旅店
        /// </summary>
        public const int LGCommonTextContext17820 = 701417545;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30506-Context-179-2-0
        /// 原料不足，请到交易行购买鱼
        /// </summary>
        public const int LGCommonTextContext17920 = 1303575187;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30507-Context-180-2-0
        /// 安排英雄用餐
        /// </summary>
        public const int LGCommonTextContext18020 = 294636096;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30508-Context-181-2-0
        /// 用餐中，剩余 {0:0.0}秒
        /// </summary>
        public const int LGCommonTextContext18120 = 601768182;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30509-Context-182-2-0
        /// 英雄行动力 {0}%
        /// </summary>
        public const int LGCommonTextContext18220 = 275983520;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30510-Context-183-2-0
        /// 需要已招募英雄、食物和英雄金币，且行动力未满
        /// </summary>
        public const int LGCommonTextContext18320 = 945010585;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30511-Context-184-2-0
        /// 金币不足，无法修复旅店
        /// </summary>
        public const int LGCommonTextContext18420 = 183520591;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30512-Context-185-2-0
        /// 修复后可以制作食物，供英雄恢复行动力
        /// </summary>
        public const int LGCommonTextContext18520 = 497571369;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30513-Context-186-2-0
        /// 食物制作完成
        /// </summary>
        public const int LGCommonTextContext18620 = 685896883;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30514-Context-187-2-0
        /// 旅店修复完成
        /// </summary>
        public const int LGCommonTextContext18720 = 861937401;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710001-Context-188-2-0
        /// 学徒大剑
        /// </summary>
        public const int LGCommonTextContext18820 = 239258958;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710002-Context-189-2-0
        /// 学徒匕首
        /// </summary>
        public const int LGCommonTextContext18920 = 1206991244;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710003-Context-190-2-0
        /// 学徒火枪
        /// </summary>
        public const int LGCommonTextContext19020 = 895396617;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710004-Context-191-2-0
        /// 学徒橡木法杖
        /// </summary>
        public const int LGCommonTextContext19120 = 236986347;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710005-Context-192-2-0
        /// 学徒魔导书
        /// </summary>
        public const int LGCommonTextContext19220 = 1818572717;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-876002-Context-195-2-0
        /// 微光碎片
        /// </summary>
        public const int LGCommonTextContext19520 = 582128738;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30601-Context-196-2-0
        /// 铁匠铺
        /// </summary>
        public const int LGCommonTextContext19620 = 1774752952;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30602-Context-197-2-0
        /// 完成并领取任务 60329 后开放铁匠铺
        /// </summary>
        public const int LGCommonTextContext19720 = 1936787506;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30603-Context-198-2-0
        /// 修复铁匠铺 · {0}金币
        /// </summary>
        public const int LGCommonTextContext19820 = 302488116;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30604-Context-199-2-0
        /// 铁匠铺修复完成
        /// </summary>
        public const int LGCommonTextContext19920 = 1142626778;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30605-Context-200-2-0
        /// 配方
        /// </summary>
        public const int LGCommonTextContext20020 = 2136289958;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30606-Context-201-2-0
        /// 货架
        /// </summary>
        public const int LGCommonTextContext20120 = 1490307164;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30607-Context-202-2-0
        /// 英雄
        /// </summary>
        public const int LGCommonTextContext20220 = 1847013442;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30608-Context-203-2-0
        /// 打造
        /// </summary>
        public const int LGCommonTextContext20320 = 1617903076;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30609-Context-204-2-0
        /// 打造数量 {0}
        /// </summary>
        public const int LGCommonTextContext20420 = 1821012958;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30611-Context-206-2-0
        /// 打造完成，装备已放入货架
        /// </summary>
        public const int LGCommonTextContext20620 = 1520062633;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30612-Context-207-2-0
        /// 材料或金币不足
        /// </summary>
        public const int LGCommonTextContext20720 = 1474718767;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30613-Context-208-2-0
        /// 请先选择配方或装备
        /// </summary>
        public const int LGCommonTextContext20820 = 865945969;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30614-Context-209-2-0
        /// 出售给英雄
        /// </summary>
        public const int LGCommonTextContext20920 = 134519443;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30615-Context-210-2-0
        /// 交易完成，英雄已装备武器
        /// </summary>
        public const int LGCommonTextContext21020 = 1816223894;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30616-Context-211-2-0
        /// 当前英雄职业不适用该武器
        /// </summary>
        public const int LGCommonTextContext21120 = 508275828;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30617-Context-212-2-0
        /// 尚未招募英雄
        /// </summary>
        public const int LGCommonTextContext21220 = 1585574230;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30618-Context-213-2-0
        /// 英雄金币不足
        /// </summary>
        public const int LGCommonTextContext21320 = 1501249008;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30619-Context-214-2-0
        /// 该装备已不在货架上
        /// </summary>
        public const int LGCommonTextContext21420 = 135160710;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30620-Context-215-2-0
        /// 请先修复铁匠铺
        /// </summary>
        public const int LGCommonTextContext21520 = 1763198753;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30622-Context-217-2-0
        /// 售价 {0} 金币
        /// </summary>
        public const int LGCommonTextContext21720 = 1294451729;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30623-Context-218-2-0
        /// 货架 {0} 件
        /// </summary>
        public const int LGCommonTextContext21820 = 68435707;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30624-Context-219-2-0
        /// 已装备：{0}
        /// </summary>
        public const int LGCommonTextContext21920 = 236858353;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30625-Context-220-2-0
        /// 暂无装备
        /// </summary>
        public const int LGCommonTextContext22020 = 1931432826;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30626-Context-221-2-0
        /// 英雄金币 {0}
        /// </summary>
        public const int LGCommonTextContext22120 = 1749335572;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30627-Context-222-2-0
        /// 首级武器 · 打造并出售给英雄
        /// </summary>
        public const int LGCommonTextContext22220 = 1879049094;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30628-Context-223-2-0
        /// 打造中…
        /// </summary>
        public const int LGCommonTextContext22320 = 565785068;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30631-Context-226-2-0
        /// 确认打造
        /// </summary>
        public const int LGCommonTextContext22620 = 1748053229;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30634-Context-229-2-0
        /// 金币不足，无法修复铁匠铺
        /// </summary>
        public const int LGCommonTextContext22920 = 903741819;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30635-Context-230-2-0
        /// 职业 {0}
        /// </summary>
        public const int LGCommonTextContext23020 = 1676029026;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30636-Context-231-2-0
        /// 选择
        /// </summary>
        public const int LGCommonTextContext23120 = 753164524;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30637-Context-232-2-0
        /// 选择配方后确认材料和数量
        /// </summary>
        public const int LGCommonTextContext23220 = 681438810;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30639-Context-234-2-0
        /// 出售并装备 · {0}金币
        /// </summary>
        public const int LGCommonTextContext23420 = 954835322;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30640-Context-235-2-0
        /// 铁匠收入 {0}金币
        /// </summary>
        public const int LGCommonTextContext23520 = 1481140925;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30641-Context-236-2-0
        /// 收取收入
        /// </summary>
        public const int LGCommonTextContext23620 = 1496674255;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900125-Context-237-2-0
        /// 石盾加伦
        /// </summary>
        public const int LGCommonTextContext23720 = 254138813;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900126-Context-238-2-0
        /// 血刃马克斯
        /// </summary>
        public const int LGCommonTextContext23820 = 18350873;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900127-Context-239-2-0
        /// 铁壁格伦
        /// </summary>
        public const int LGCommonTextContext23920 = 230564137;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900128-Context-240-2-0
        /// 铜肩奥恩
        /// </summary>
        public const int LGCommonTextContext24020 = 2060375884;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900129-Context-241-2-0
        /// 影刃凯
        /// </summary>
        public const int LGCommonTextContext24120 = 803886220;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900130-Context-242-2-0
        /// 窃影杰米
        /// </summary>
        public const int LGCommonTextContext24220 = 675522711;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900131-Context-243-2-0
        /// 快刀罗尔
        /// </summary>
        public const int LGCommonTextContext24320 = 1688564631;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900132-Context-244-2-0
        /// 猎峰维克
        /// </summary>
        public const int LGCommonTextContext24420 = 605778551;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900133-Context-245-2-0
        /// 快枪托比
        /// </summary>
        public const int LGCommonTextContext24520 = 1854099239;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900134-Context-246-2-0
        /// 锐射莱姆
        /// </summary>
        public const int LGCommonTextContext24620 = 726126407;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900135-Context-247-2-0
        /// 致命格雷
        /// </summary>
        public const int LGCommonTextContext24720 = 1320863591;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900136-Context-248-2-0
        /// 追猎沃夫
        /// </summary>
        public const int LGCommonTextContext24820 = 621457015;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900137-Context-249-2-0
        /// 烈焰艾拉
        /// </summary>
        public const int LGCommonTextContext24920 = 1462122647;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900138-Context-250-2-0
        /// 奥术科恩
        /// </summary>
        public const int LGCommonTextContext25020 = 369009368;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900139-Context-251-2-0
        /// 寒冰雷姆
        /// </summary>
        public const int LGCommonTextContext25120 = 1040194340;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900140-Context-252-2-0
        /// 剧毒玛拉
        /// </summary>
        public const int LGCommonTextContext25220 = 1052576421;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900141-Context-253-2-0
        /// 赐福伊莱亚
        /// </summary>
        public const int LGCommonTextContext25320 = 1027905945;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900142-Context-254-2-0
        /// 沐光莉亚
        /// </summary>
        public const int LGCommonTextContext25420 = 1029974105;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900143-Context-255-2-0
        /// 护阵科恩
        /// </summary>
        public const int LGCommonTextContext25520 = 864116197;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900144-Context-256-2-0
        /// 盾卫加雷斯
        /// </summary>
        public const int LGCommonTextContext25620 = 1553909493;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900145-Context-257-2-0
        /// 圣光骑士
        /// </summary>
        public const int LGCommonTextContext25720 = 437798561;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900146-Context-258-2-0
        /// 冰霜女巫
        /// </summary>
        public const int LGCommonTextContext25820 = 1686650897;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900147-Context-259-2-0
        /// 赏金枪客
        /// </summary>
        public const int LGCommonTextContext25920 = 1909618149;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900148-Context-260-2-0
        /// 光明使者
        /// </summary>
        public const int LGCommonTextContext26020 = 637615328;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900149-Context-261-2-0
        /// 精灵游侠
        /// </summary>
        public const int LGCommonTextContext26120 = 1572430556;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900150-Context-262-2-0
        /// 自然之主
        /// </summary>
        public const int LGCommonTextContext26220 = 751878603;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900151-Context-263-2-0
        /// 血蹄酋长
        /// </summary>
        public const int LGCommonTextContext26320 = 1128462807;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900152-Context-264-2-0
        /// 迅疾剑客
        /// </summary>
        public const int LGCommonTextContext26420 = 1421389083;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900153-Context-265-2-0
        /// 毁灭先知
        /// </summary>
        public const int LGCommonTextContext26520 = 1823761607;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900154-Context-266-2-0
        /// 逐日卡尔
        /// </summary>
        public const int LGCommonTextContext26620 = 726930163;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900155-Context-267-2-0
        /// 凝甲精灵
        /// </summary>
        public const int LGCommonTextContext26720 = 218863095;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900156-Context-268-2-0
        /// 强袭牧师
        /// </summary>
        public const int LGCommonTextContext26820 = 1510428547;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900157-Context-269-2-0
        /// 风暴酒仙
        /// </summary>
        public const int LGCommonTextContext26920 = 1590279463;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900158-Context-270-2-0
        /// 恶魔之猎
        /// </summary>
        public const int LGCommonTextContext27020 = 216210860;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900159-Context-271-2-0
        /// 复仇领主
        /// </summary>
        public const int LGCommonTextContext27120 = 2010162692;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900160-Context-272-2-0
        /// 月之祭祀
        /// </summary>
        public const int LGCommonTextContext27220 = 1456373085;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900161-Context-273-2-0
        /// 暗影萨满
        /// </summary>
        public const int LGCommonTextContext27320 = 854116837;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900162-Context-274-2-0
        /// 狂怒狱主
        /// </summary>
        public const int LGCommonTextContext27420 = 1485528209;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900163-Context-275-2-0
        /// 巫妖之王
        /// </summary>
        public const int LGCommonTextContext27520 = 2014217185;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900164-Context-276-2-0
        /// 不朽先知
        /// </summary>
        public const int LGCommonTextContext27620 = 281989757;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900165-Context-277-2-0
        /// 深渊海妖
        /// </summary>
        public const int LGCommonTextContext27720 = 853636501;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900166-Context-278-2-0
        /// 风行使者
        /// </summary>
        public const int LGCommonTextContext27820 = 605267945;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900167-Context-279-2-0
        /// 圣光主教
        /// </summary>
        public const int LGCommonTextContext27920 = 673288569;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900168-Context-280-2-0
        /// 剧毒刃拳
        /// </summary>
        public const int LGCommonTextContext28020 = 2118453476;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900169-Context-281-2-0
        /// 瘟疫毒法
        /// </summary>
        public const int LGCommonTextContext28120 = 1072264028;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900170-Context-282-2-0
        /// 凋零游侠
        /// </summary>
        public const int LGCommonTextContext28220 = 1875031831;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900171-Context-283-2-0
        /// 鬼魅猎手
        /// </summary>
        public const int LGCommonTextContext28320 = 217381351;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900172-Context-284-2-0
        /// 怒斩战士
        /// </summary>
        public const int LGCommonTextContext28420 = 961464655;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900173-Context-285-2-0
        /// 汲血之酋
        /// </summary>
        public const int LGCommonTextContext28520 = 483459079;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900174-Context-286-2-0
        /// 炎魔术士
        /// </summary>
        public const int LGCommonTextContext28620 = 1334181479;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900175-Context-287-2-0
        /// 冰霜术士
        /// </summary>
        public const int LGCommonTextContext28720 = 1928316919;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900176-Context-288-2-0
        /// 圣光使者
        /// </summary>
        public const int LGCommonTextContext28820 = 2044784703;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900177-Context-289-2-0
        /// 神圣主教
        /// </summary>
        public const int LGCommonTextContext28920 = 47711831;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900178-Context-290-2-0
        /// 淬毒猎手
        /// </summary>
        public const int LGCommonTextContext29020 = 1910140872;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900179-Context-291-2-0
        /// 烈焰猎手
        /// </summary>
        public const int LGCommonTextContext29120 = 1782023652;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900180-Context-292-2-0
        /// 暗夜刺客
        /// </summary>
        public const int LGCommonTextContext29220 = 325818661;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-900181-Context-293-2-0
        /// 斩杀之刺
        /// </summary>
        public const int LGCommonTextContext29320 = 1100901897;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30324-Context-294-2-0
        /// 1级交易行
        /// </summary>
        public const int LGCommonTextContext29420 = 399152721;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30325-Context-295-2-0
        /// 待售材料
        /// </summary>
        public const int LGCommonTextContext29520 = 824326677;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30326-Context-296-2-0
        /// 材料拍卖
        /// </summary>
        public const int LGCommonTextContext29620 = 801182233;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30327-Context-297-2-0
        /// 装备拍卖
        /// </summary>
        public const int LGCommonTextContext29720 = 68317317;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30328-Context-298-2-0
        /// 交易日报尚未接入
        /// </summary>
        public const int LGCommonTextContext29820 = 17176753;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30329-Context-299-2-0
        /// 10级
        /// </summary>
        public const int LGCommonTextContext29920 = 1870481997;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16056002-Context-300-2-0
        /// 兄弟雷恩
        /// </summary>
        public const int LGCommonTextContext30020 = 1924668279;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16056003-Context-301-2-0
        /// 我这副样子，暂时上不了前线了。但我们还没输。
        /// </summary>
        public const int LGCommonTextContext30120 = 2037062223;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16056005-Context-303-2-0
        /// 拿着狮鹫哨去找管理员。附近的骑士听到急召，会知道斯坦恩村还没倒下。
        /// </summary>
        public const int LGCommonTextContext30320 = 1012756191;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16058002-Context-304-2-0
        /// 狮鹫管理员
        /// </summary>
        public const int LGCommonTextContext30420 = 1607958897;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16058003-Context-305-2-0
        ///  这是骑士团的旧式狮鹫哨。还能响，但上面的传令纹已经裂了，急召不了几次。
        /// </summary>
        public const int LGCommonTextContext30520 = 2031576769;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16060002-Context-306-2-0
        /// 快枪托比（猎人）
        /// </summary>
        public const int LGCommonTextContext30620 = 2054962714;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16060003-Context-307-2-0
        /// 急召我收到了。霍尔山的兽群，我追了它们一路。给我一条山道，我就能把路打通。
        /// </summary>
        public const int LGCommonTextContext30720 = 1517503202;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16062002-Context-308-2-0
        /// 影刃凯（盗贼）
        /// </summary>
        public const int LGCommonTextContext30820 = 1797225798;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16062003-Context-309-2-0
        /// 这哨声真刺耳……不过，我听见了。说吧，谁需要从黑暗里消失？
        /// </summary>
        public const int LGCommonTextContext30920 = 1515445974;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308001-Context-312-2-0
        /// 霍尔山
        /// </summary>
        public const int LGCommonTextContext31220 = 1378688148;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308002-Context-313-2-0
        /// 1.山脚
        /// </summary>
        public const int LGCommonTextContext31320 = 1897929878;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308003-Context-314-2-0
        /// 霍尔山截断了这片平原的去路，进出只有一条残破旧道，断桥与废弃哨站散落沿途。草场上跑着野猪与草原狼，山腰以上是豺狼人的地盘。斯坦恩村是本区仅存的人类聚落。
        /// </summary>
        public const int LGCommonTextContext31420 = 491374520;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308004-Context-315-2-0
        /// 集结
        /// </summary>
        public const int LGCommonTextContext31520 = 1684979190;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308005-Context-316-2-0
        /// 首战入口已解锁
        /// </summary>
        public const int LGCommonTextContext31620 = 1577384012;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308006-Context-317-2-0
        /// 请先招募英雄
        /// </summary>
        public const int LGCommonTextContext31720 = 1950126390;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308008-Context-319-2-0
        /// 推荐战力 {0}
        /// </summary>
        public const int LGCommonTextContext31920 = 925279974;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308009-Context-320-2-0
        /// 已选择霍尔山首关，战斗执行将在后续接入
        /// </summary>
        public const int LGCommonTextContext32020 = 155771181;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308010-Context-321-2-0
        /// 对话
        /// </summary>
        public const int LGCommonTextContext32120 = 462492704;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308011-Context-322-2-0
        /// 招募
        /// </summary>
        public const int LGCommonTextContext32220 = 2127142754;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308012-Context-323-2-0
        /// 吹响哨子
        /// </summary>
        public const int LGCommonTextContext32320 = 1142273964;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308013-Context-324-2-0
        /// 需要残破的狮鹫哨
        /// </summary>
        public const int LGCommonTextContext32420 = 1113223554;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308014-Context-325-2-0
        /// 点击继续
        /// </summary>
        public const int LGCommonTextContext32520 = 833830240;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309001-Context-329-2-0
        /// 升级效果: 商品售价+{0}%
        /// </summary>
        public const int LGCommonTextContext32920 = 1871634911;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309002-Context-330-2-0
        /// 升级效果: 使用时间-{0}s
        /// </summary>
        public const int LGCommonTextContext33020 = 1298687336;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309003-Context-331-2-0
        /// 升级效果: 容纳人数+{0}
        /// </summary>
        public const int LGCommonTextContext33120 = 440931720;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309004-Context-332-2-0
        /// 已满级
        /// </summary>
        public const int LGCommonTextContext33220 = 882164156;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309005-Context-333-2-0
        /// 消耗品说明
        /// </summary>
        public const int LGCommonTextContext33320 = 1795080924;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309006-Context-334-2-0
        /// 1、旅店店主和牧师能够消耗材料来制造回复道具；
        /// 2、旅店店主制造的是回复行动力的道具，牧师制造的是回复血量的道具；
        /// 3、制造所需的原料可以在探索中获取，或在商人处购买；
        /// 4、英雄缺少行动力和血量时会自动来到店铺进行补充；
        /// 5、商品缺货时，英雄会等待补货，请及时补充原料；
        /// </summary>
        public const int LGCommonTextContext33420 = 2112979256;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309007-Context-335-2-0
        /// 可打造配方
        /// </summary>
        public const int LGCommonTextContext33520 = 1332742040;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309008-Context-336-2-0
        /// 库存装备
        /// </summary>
        public const int LGCommonTextContext33620 = 72058708;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309101-Context-338-2-0
        /// 临时营地I
        /// </summary>
        public const int LGCommonTextContext33820 = 26387526;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309102-Context-339-2-0
        /// 临时营地II
        /// </summary>
        public const int LGCommonTextContext33920 = 1901014264;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309103-Context-340-2-0
        /// 临时营地III
        /// </summary>
        public const int LGCommonTextContext34020 = 2035515411;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309104-Context-341-2-0
        /// 初级村庄I
        /// </summary>
        public const int LGCommonTextContext34120 = 617023321;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309105-Context-342-2-0
        /// 初级村庄II
        /// </summary>
        public const int LGCommonTextContext34220 = 1068179371;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309106-Context-343-2-0
        /// 初级村庄III
        /// </summary>
        public const int LGCommonTextContext34320 = 971497997;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309107-Context-344-2-0
        /// 中级村庄I
        /// </summary>
        public const int LGCommonTextContext34420 = 1062778363;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309108-Context-345-2-0
        /// 中级村庄II
        /// </summary>
        public const int LGCommonTextContext34520 = 590413937;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309109-Context-346-2-0
        /// 中级村庄III
        /// </summary>
        public const int LGCommonTextContext34620 = 1112189507;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309110-Context-347-2-0
        /// 高级村庄I
        /// </summary>
        public const int LGCommonTextContext34720 = 363393934;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309111-Context-348-2-0
        /// 高级村庄II
        /// </summary>
        public const int LGCommonTextContext34820 = 2130361612;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309112-Context-349-2-0
        /// 高级村庄III
        /// </summary>
        public const int LGCommonTextContext34920 = 302258902;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309113-Context-350-2-0
        /// 高级村庄IV
        /// </summary>
        public const int LGCommonTextContext35020 = 81856731;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309114-Context-351-2-0
        /// 高级村庄V
        /// </summary>
        public const int LGCommonTextContext35120 = 28989713;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309115-Context-352-2-0
        /// 高级村庄VI
        /// </summary>
        public const int LGCommonTextContext35220 = 1664427919;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309116-Context-353-2-0
        /// 高级村庄VII
        /// </summary>
        public const int LGCommonTextContext35320 = 185000833;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309117-Context-354-2-0
        /// 高级村庄VIII
        /// </summary>
        public const int LGCommonTextContext35420 = 1875940011;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309118-Context-355-2-0
        /// 高级村庄IX
        /// </summary>
        public const int LGCommonTextContext35520 = 1713949185;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309119-Context-356-2-0
        /// 高级村庄X
        /// </summary>
        public const int LGCommonTextContext35620 = 1548309815;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309120-Context-357-2-0
        /// 无畏要塞I
        /// </summary>
        public const int LGCommonTextContext35720 = 696425484;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309121-Context-358-2-0
        /// 无畏要塞II
        /// </summary>
        public const int LGCommonTextContext35820 = 2126773250;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309122-Context-359-2-0
        /// 无畏要塞III
        /// </summary>
        public const int LGCommonTextContext35920 = 1758208640;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309123-Context-360-2-0
        /// 无畏要塞IV
        /// </summary>
        public const int LGCommonTextContext36020 = 742775851;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309124-Context-361-2-0
        /// 无畏要塞V
        /// </summary>
        public const int LGCommonTextContext36120 = 721859341;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309125-Context-362-2-0
        /// 无畏要塞VI
        /// </summary>
        public const int LGCommonTextContext36220 = 1643791043;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309126-Context-363-2-0
        /// 无畏要塞VII
        /// </summary>
        public const int LGCommonTextContext36320 = 1328181537;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309127-Context-364-2-0
        /// 无畏要塞VIII
        /// </summary>
        public const int LGCommonTextContext36420 = 1506339963;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309128-Context-365-2-0
        /// 无畏要塞IX
        /// </summary>
        public const int LGCommonTextContext36520 = 546978405;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309129-Context-366-2-0
        /// 无畏要塞X
        /// </summary>
        public const int LGCommonTextContext36620 = 398513635;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309130-Context-367-2-0
        /// 暴风之城I
        /// </summary>
        public const int LGCommonTextContext36720 = 870013810;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309131-Context-368-2-0
        /// 暴风之城II
        /// </summary>
        public const int LGCommonTextContext36820 = 687667324;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309132-Context-369-2-0
        /// 暴风之城III
        /// </summary>
        public const int LGCommonTextContext36920 = 1812419018;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309133-Context-370-2-0
        /// 暴风之城IV
        /// </summary>
        public const int LGCommonTextContext37020 = 654006587;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309134-Context-371-2-0
        /// 暴风之城V
        /// </summary>
        public const int LGCommonTextContext37120 = 651661837;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309135-Context-372-2-0
        /// 暴风之城VI
        /// </summary>
        public const int LGCommonTextContext37220 = 1661621327;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309136-Context-373-2-0
        /// 暴风之城VII
        /// </summary>
        public const int LGCommonTextContext37320 = 783163733;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309137-Context-374-2-0
        /// 暴风之城VIII
        /// </summary>
        public const int LGCommonTextContext37420 = 583047387;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309138-Context-375-2-0
        /// 暴风之城IX
        /// </summary>
        public const int LGCommonTextContext37520 = 2079018005;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309139-Context-376-2-0
        /// 暴风之城X
        /// </summary>
        public const int LGCommonTextContext37620 = 873026423;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309150-Context-377-2-0
        /// 升级条件: &lt;color=#FD2B2B&gt;村庄达到{0}&lt;/color&gt;
        /// </summary>
        public const int LGCommonTextContext37720 = 618478369;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309151-Context-378-2-0
        /// 前往
        /// </summary>
        public const int LGCommonTextContext37820 = 827358951;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309152-Context-379-2-0
        /// 获取途径
        /// </summary>
        public const int LGCommonTextContext37920 = 885712869;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309203-Context-380-2-0
        /// 村庄容纳6人
        /// </summary>
        public const int LGCommonTextContext38020 = 1658896054;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309204-Context-381-2-0
        /// 英雄开放12级
        /// </summary>
        public const int LGCommonTextContext38120 = 1008938936;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309205-Context-382-2-0
        /// 税收升至21%
        /// </summary>
        public const int LGCommonTextContext38220 = 333421886;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309206-Context-383-2-0
        /// 村庄容纳7人
        /// </summary>
        public const int LGCommonTextContext38320 = 658223372;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309207-Context-384-2-0
        /// 英雄开放15级
        /// </summary>
        public const int LGCommonTextContext38420 = 247276166;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309208-Context-385-2-0
        /// 税收升至22%
        /// </summary>
        public const int LGCommonTextContext38520 = 978367144;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309209-Context-386-2-0
        /// 村庄容纳9人
        /// </summary>
        public const int LGCommonTextContext38620 = 785622814;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309210-Context-387-2-0
        /// 英雄开放18级
        /// </summary>
        public const int LGCommonTextContext38720 = 606726459;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309211-Context-388-2-0
        /// 税收升至23%
        /// </summary>
        public const int LGCommonTextContext38820 = 1457235493;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309212-Context-389-2-0
        /// 村庄容纳10人
        /// </summary>
        public const int LGCommonTextContext38920 = 1446583067;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309213-Context-390-2-0
        /// 英雄开放22级
        /// </summary>
        public const int LGCommonTextContext39020 = 1833722286;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309214-Context-391-2-0
        /// 税收升至24%
        /// </summary>
        public const int LGCommonTextContext39120 = 575775888;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309215-Context-392-2-0
        /// 村庄容纳11人
        /// </summary>
        public const int LGCommonTextContext39220 = 606110738;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309216-Context-393-2-0
        /// 英雄开放25级
        /// </summary>
        public const int LGCommonTextContext39320 = 1519030416;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309217-Context-394-2-0
        /// 税收升至25%
        /// </summary>
        public const int LGCommonTextContext39420 = 1698981590;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309218-Context-395-2-0
        /// 村庄容纳12人
        /// </summary>
        public const int LGCommonTextContext39520 = 670959672;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309219-Context-396-2-0
        /// 英雄开放28级
        /// </summary>
        public const int LGCommonTextContext39620 = 982594658;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309220-Context-397-2-0
        /// 税收升至26%
        /// </summary>
        public const int LGCommonTextContext39720 = 1402561769;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309221-Context-398-2-0
        /// 村庄容纳13人
        /// </summary>
        public const int LGCommonTextContext39820 = 432962051;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309222-Context-399-2-0
        /// 英雄开放32级
        /// </summary>
        public const int LGCommonTextContext39920 = 1847082429;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309223-Context-400-2-0
        /// 税收升至27%
        /// </summary>
        public const int LGCommonTextContext40020 = 11355625;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309224-Context-401-2-0
        /// 村庄容纳14人
        /// </summary>
        public const int LGCommonTextContext40120 = 109164347;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309225-Context-402-2-0
        /// 英雄开放35级
        /// </summary>
        public const int LGCommonTextContext40220 = 1005730873;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309226-Context-403-2-0
        /// 税收升至28%
        /// </summary>
        public const int LGCommonTextContext40320 = 2057474927;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309227-Context-404-2-0
        /// 村庄容纳15人
        /// </summary>
        public const int LGCommonTextContext40420 = 1560079841;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309228-Context-405-2-0
        /// 英雄开放38级
        /// </summary>
        public const int LGCommonTextContext40520 = 2111509027;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309229-Context-406-2-0
        /// 税收提升至29%
        /// </summary>
        public const int LGCommonTextContext40620 = 435093313;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309230-Context-407-2-0
        /// 英雄开放42级
        /// </summary>
        public const int LGCommonTextContext40720 = 565872100;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309231-Context-408-2-0
        /// 税收升至30%
        /// </summary>
        public const int LGCommonTextContext40820 = 1561063582;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309232-Context-409-2-0
        /// 商店新增商品
        /// </summary>
        public const int LGCommonTextContext40920 = 45035980;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309233-Context-410-2-0
        /// 英雄开放45级
        /// </summary>
        public const int LGCommonTextContext41020 = 643082553;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309234-Context-411-2-0
        /// 税收升至31%
        /// </summary>
        public const int LGCommonTextContext41120 = 1719807307;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309236-Context-413-2-0
        /// 英雄开放48级
        /// </summary>
        public const int LGCommonTextContext41320 = 1385346299;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309237-Context-414-2-0
        /// 税收升至32%
        /// </summary>
        public const int LGCommonTextContext41420 = 1055679537;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309239-Context-416-2-0
        /// 英雄开放52级
        /// </summary>
        public const int LGCommonTextContext41620 = 277796221;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309240-Context-417-2-0
        /// 税收升至33%
        /// </summary>
        public const int LGCommonTextContext41720 = 1842154366;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309242-Context-419-2-0
        /// 英雄开放55级
        /// </summary>
        public const int LGCommonTextContext41920 = 479092914;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309243-Context-420-2-0
        /// 税收升至34%
        /// </summary>
        public const int LGCommonTextContext42020 = 397143201;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309245-Context-422-2-0
        /// 英雄开放58级
        /// </summary>
        public const int LGCommonTextContext42220 = 1869242689;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309246-Context-423-2-0
        /// 税收升至35%
        /// </summary>
        public const int LGCommonTextContext42320 = 2050977811;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309248-Context-425-2-0
        /// 英雄开放60级
        /// </summary>
        public const int LGCommonTextContext42520 = 1935355975;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309249-Context-426-2-0
        /// 税收升至36%
        /// </summary>
        public const int LGCommonTextContext42620 = 1784081377;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309251-Context-428-2-0
        /// 税收升至37%
        /// </summary>
        public const int LGCommonTextContext42820 = 1985137998;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309254-Context-430-2-0
        /// 税收升至38%
        /// </summary>
        public const int LGCommonTextContext43020 = 1851954764;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309257-Context-432-2-0
        /// 税收升至39%
        /// </summary>
        public const int LGCommonTextContext43220 = 223875191;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309260-Context-434-2-0
        /// 税收升至40%
        /// </summary>
        public const int LGCommonTextContext43420 = 451010163;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309263-Context-436-2-0
        /// 税收升至41%
        /// </summary>
        public const int LGCommonTextContext43620 = 729366456;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309266-Context-438-2-0
        /// 税收升至42%
        /// </summary>
        public const int LGCommonTextContext43820 = 1070611321;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309269-Context-440-2-0
        /// 税收升至43%
        /// </summary>
        public const int LGCommonTextContext44020 = 1540230967;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309272-Context-442-2-0
        /// 税收升至44%
        /// </summary>
        public const int LGCommonTextContext44220 = 1563702733;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309275-Context-444-2-0
        /// 税收升至45%
        /// </summary>
        public const int LGCommonTextContext44420 = 433311462;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309278-Context-446-2-0
        /// 税收升至46%
        /// </summary>
        public const int LGCommonTextContext44620 = 1460938015;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309281-Context-448-2-0
        /// 税收升至47%
        /// </summary>
        public const int LGCommonTextContext44820 = 1404814989;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309284-Context-450-2-0
        /// 税收升至48%
        /// </summary>
        public const int LGCommonTextContext45020 = 709929283;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309287-Context-452-2-0
        /// 税收升至49%
        /// </summary>
        public const int LGCommonTextContext45220 = 682879868;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309290-Context-454-2-0
        /// 税收升至50%
        /// </summary>
        public const int LGCommonTextContext45420 = 1011377310;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309293-Context-456-2-0
        /// 税收升至51%
        /// </summary>
        public const int LGCommonTextContext45620 = 1495664989;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309296-Context-458-2-0
        /// 税收升至52%
        /// </summary>
        public const int LGCommonTextContext45820 = 259844720;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309299-Context-460-2-0
        /// 税收升至53%
        /// </summary>
        public const int LGCommonTextContext46020 = 117686614;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309302-Context-462-2-0
        /// 税收升至54%
        /// </summary>
        public const int LGCommonTextContext46220 = 1836239019;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309305-Context-464-2-0
        /// 税收升至55%
        /// </summary>
        public const int LGCommonTextContext46420 = 185899712;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309308-Context-466-2-0
        /// 税收升至56%
        /// </summary>
        public const int LGCommonTextContext46620 = 2023879969;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309311-Context-468-2-0
        /// 税收升至57%
        /// </summary>
        public const int LGCommonTextContext46820 = 487945265;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309314-Context-470-2-0
        /// 税收升至58%
        /// </summary>
        public const int LGCommonTextContext47020 = 2032468947;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309153-Context-475-2-0
        /// 村庄晋升
        /// </summary>
        public const int LGCommonTextContext47520 = 348525075;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309154-Context-476-2-0
        /// 晋升预览
        /// </summary>
        public const int LGCommonTextContext47620 = 1599294375;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309155-Context-477-2-0
        /// 晋升条件
        /// </summary>
        public const int LGCommonTextContext47720 = 916990495;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309156-Context-478-2-0
        /// 晋升
        /// </summary>
        public const int LGCommonTextContext47820 = 861623411;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309157-Context-479-2-0
        /// 完成章节任务{0}
        /// </summary>
        public const int LGCommonTextContext47920 = 1941004803;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309158-Context-480-2-0
        /// 通关关卡{0}
        /// </summary>
        public const int LGCommonTextContext48020 = 182666942;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309159-Context-481-2-0
        /// 条件未达成
        /// </summary>
        public const int LGCommonTextContext48120 = 1062365094;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309160-Context-482-2-0
        /// 金币不足，请前往税收获取
        /// </summary>
        public const int LGCommonTextContext48220 = 1271764115;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309161-Context-483-2-0
        /// 升级条件: &lt;color=#FD2B2B&gt;完成章节任务{0}&lt;/color&gt;
        /// </summary>
        public const int LGCommonTextContext48320 = 818865099;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30042-Context-486-2-0
        /// 火是灭了……可病床、药柜和治疗台都毁了。如果不马上修好医院，这些伤员撑不过今晚....
        /// </summary>
        public const int LGCommonTextContext48620 = 1808255285;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30043-Context-487-2-0
        /// 你握紧手中的退伍军饷
        /// 做出了第一个决定
        /// </summary>
        public const int LGCommonTextContext48720 = 710605701;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30044-Context-488-2-0
        /// 我需要进医院治疗一下！
        /// </summary>
        public const int LGCommonTextContext48820 = 1565044777;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30046-Context-490-2-0
        /// 盾战
        /// </summary>
        public const int LGCommonTextContext49020 = 1903462778;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30047-Context-491-2-0
        /// 点击任意处关闭界面
        /// </summary>
        public const int LGCommonTextContext49120 = 1670358534;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30048-Context-492-2-0
        /// 沉重打击
        /// </summary>
        public const int LGCommonTextContext49220 = 618905134;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30049-Context-493-2-0
        /// 坚韧之心
        /// </summary>
        public const int LGCommonTextContext49320 = 823702834;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30050-Context-494-2-0
        /// 身强体壮
        /// </summary>
        public const int LGCommonTextContext49420 = 377513097;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30051-Context-495-2-0
        /// 1级
        /// </summary>
        public const int LGCommonTextContext49520 = 1742957877;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30052-Context-496-2-0
        /// 2星解锁
        /// </summary>
        public const int LGCommonTextContext49620 = 5444241;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30053-Context-497-2-0
        /// 3星解锁
        /// </summary>
        public const int LGCommonTextContext49720 = 1986314165;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319001-Context-498-2-0
        /// 需要三名可出战的英雄
        /// </summary>
        public const int LGCommonTextContext49820 = 1705161669;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319002-Context-499-2-0
        /// 第{0}路 · 第{1}回合
        /// {2}
        /// 英雄生命 {3}　敌方生命 {4}
        /// </summary>
        public const int LGCommonTextContext49920 = 1509404155;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319003-Context-500-2-0
        /// 胜利 · 赢下 {0}/{1} 路
        /// </summary>
        public const int LGCommonTextContext50020 = 654421013;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319004-Context-501-2-0
        /// 战败 · 赢下 {0}/{1} 路
        /// </summary>
        public const int LGCommonTextContext50120 = 1010794087;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319005-Context-502-2-0
        /// 返回主城
        /// </summary>
        public const int LGCommonTextContext50220 = 1738831093;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319006-Context-503-2-0
        /// 跳过战报
        /// </summary>
        public const int LGCommonTextContext50320 = 1532626499;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319011-Context-504-2-0
        /// 加伦 对 野猪
        /// </summary>
        public const int LGCommonTextContext50420 = 1694150738;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319012-Context-505-2-0
        /// 凯 对 豺狼弓箭手
        /// </summary>
        public const int LGCommonTextContext50520 = 1960058608;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319013-Context-506-2-0
        /// 托比 对 豺狼人霍尔
        /// </summary>
        public const int LGCommonTextContext50620 = 456460974;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319020-Context-507-2-0
        /// 队{0}
        /// </summary>
        public const int LGCommonTextContext50720 = 1829876823;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319022-Context-509-2-0
        /// 集结通关需至少赢下两路战斗
        /// </summary>
        public const int LGCommonTextContext50920 = 781370319;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319023-Context-510-2-0
        /// 第{0}波
        /// </summary>
        public const int LGCommonTextContext51020 = 1930816810;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319025-Context-512-2-0
        /// 队{0}
        /// {1}
        /// 
        /// 伤害  {2}
        /// 剩余生命  {3}
        /// </summary>
        public const int LGCommonTextContext51220 = 1443354014;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319026-Context-513-2-0
        /// 通关
        /// </summary>
        public const int LGCommonTextContext51320 = 1135744068;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319027-Context-514-2-0
        /// 战败
        /// </summary>
        public const int LGCommonTextContext51420 = 489638602;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319100-Context-515-2-0
        /// 成员集结中…
        /// </summary>
        public const int LGCommonTextContext51520 = 1867723245;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319101-Context-516-2-0
        /// 冲冲冲
        /// </summary>
        public const int LGCommonTextContext51620 = 999623075;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319102-Context-517-2-0
        /// 首领来袭
        /// </summary>
        public const int LGCommonTextContext51720 = 1185870677;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319103-Context-518-2-0
        /// 豺狼人霍尔
        /// </summary>
        public const int LGCommonTextContext51820 = 290341167;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319104-Context-519-2-0
        /// 怒火连斩
        /// </summary>
        public const int LGCommonTextContext51920 = 1049521701;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319105-Context-520-2-0
        /// 闪避
        /// </summary>
        public const int LGCommonTextContext52020 = 1919013062;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319106-Context-521-2-0
        /// 任务成功
        /// </summary>
        public const int LGCommonTextContext52120 = 77893456;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319107-Context-522-2-0
        /// 任务失败
        /// </summary>
        public const int LGCommonTextContext52220 = 972476122;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319109-Context-524-2-0
        /// 载入中...
        /// </summary>
        public const int LGCommonTextContext52420 = 1724793238;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319110-Context-525-2-0
        /// 通关奖励
        /// </summary>
        public const int LGCommonTextContext52520 = 1553748263;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319111-Context-526-2-0
        /// 队伍{0}
        /// </summary>
        public const int LGCommonTextContext52620 = 1700499425;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319112-Context-527-2-0
        /// 通关霍尔山1.山脚
        /// </summary>
        public const int LGCommonTextContext52720 = 1621203307;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319113-Context-528-2-0
        /// 任务奖励
        /// </summary>
        public const int LGCommonTextContext52820 = 1364221209;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319114-Context-529-2-0
        /// 成员集结完成，准备出发
        /// </summary>
        public const int LGCommonTextContext52920 = 1523833871;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319120-Context-530-2-0
        /// &lt;瞬影连击&gt;
        /// </summary>
        public const int LGCommonTextContext53020 = 868501570;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319121-Context-531-2-0
        /// 连击率提升
        /// </summary>
        public const int LGCommonTextContext53120 = 473164170;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319122-Context-532-2-0
        /// {0}坦克  {1}输出  0治疗
        /// </summary>
        public const int LGCommonTextContext53220 = 1551677778;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319123-Context-533-2-0
        /// &lt;沉重打击&gt;
        /// </summary>
        public const int LGCommonTextContext53320 = 1674337386;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319124-Context-534-2-0
        /// &lt;整装速射&gt;
        /// </summary>
        public const int LGCommonTextContext53420 = 2071917290;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319125-Context-535-2-0
        /// 新生平原
        /// </summary>
        public const int LGCommonTextContext53520 = 1072589234;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319127-Context-537-2-0
        /// 斯坦恩村临时守备令
        /// </summary>
        public const int LGCommonTextContext53720 = 881634578;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319128-Context-538-2-0
        /// ——斯坦恩村临时守备令
        /// </summary>
        public const int LGCommonTextContext53820 = 272406418;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319201-Context-541-2-0
        /// 点击英雄编辑队伍  剩余：&lt;color=#FFE34D&gt;{0}次&lt;/color&gt;
        /// </summary>
        public const int LGCommonTextContext54120 = 1079674030;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319202-Context-542-2-0
        /// 交换
        /// </summary>
        public const int LGCommonTextContext54220 = 436722154;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319203-Context-543-2-0
        /// 替换
        /// </summary>
        public const int LGCommonTextContext54320 = 1545376786;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319204-Context-544-2-0
        /// 生命：{0}%
        /// </summary>
        public const int LGCommonTextContext54420 = 2134998814;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319205-Context-545-2-0
        /// 没有行动次数
        /// </summary>
        public const int LGCommonTextContext54520 = 93900326;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319131-Context-546-2-0
        /// {0}级
        /// </summary>
        public const int LGCommonTextContext54620 = 1402246381;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319133-Context-548-2-0
        /// 瞬影连击
        /// </summary>
        public const int LGCommonTextContext54820 = 659446573;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319135-Context-550-2-0
        /// 整装速射
        /// </summary>
        public const int LGCommonTextContext55020 = 1007819858;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-319206-Context-551-2-0
        /// 人数: {0}
        /// </summary>
        public const int LGCommonTextContext55120 = 1884388370;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-266020-Context-552-2-0
        /// 残破的狮鹫哨
        /// </summary>
        public const int LGCommonTextContext55220 = 1101346926;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-266021-Context-553-2-0
        /// 用于招募英雄的道具
        /// </summary>
        public const int LGCommonTextContext55320 = 1318864658;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16064003-Context-581-2-0
        /// 霍尔山越往深处越危险。只靠现在的人手，恐怕撑不到山顶。狮鹫哨还能再响一次。把最后一次急召用在刀刃上。
        /// </summary>
        public const int LGCommonTextContext58120 = 766785262;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16066003-Context-583-2-0
        /// 嚯，这次回信的都是硬茬。他们愿意来，但老手从不白跑一趟。
        /// </summary>
        public const int LGCommonTextContext58320 = 1198790462;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308020-Context-587-2-0
        /// 2.旧山道
        /// </summary>
        public const int LGCommonTextContext58720 = 1414894269;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308021-Context-588-2-0
        /// 招募  {0}
        /// </summary>
        public const int LGCommonTextContext58820 = 1923611267;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308022-Context-589-2-0
        /// 狮鹫哨不足
        /// </summary>
        public const int LGCommonTextContext58920 = 1244414205;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308023-Context-590-2-0
        /// 本章首次招募已完成
        /// </summary>
        public const int LGCommonTextContext59020 = 1441186680;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308024-Context-591-2-0
        /// 该招募方式尚未开放
        /// </summary>
        public const int LGCommonTextContext59120 = 1575065054;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-308025-Context-592-2-0
        /// 获得英雄：{0}
        /// </summary>
        public const int LGCommonTextContext59220 = 716505044;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16066004-Context-596-2-0
        /// 本次招募未能完成，请确认当前招募状态后重试。
        /// </summary>
        public const int LGCommonTextContext59620 = 2063108957;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30643-Context-599-2-0
        /// 我没有什么可以推荐的了，&lt;color=#ffff00&gt;升级店铺&lt;/color&gt;和&lt;color=#ffff00&gt;英雄探索&lt;/color&gt;可以收集到更多的图纸，打造更高级的装备。
        /// </summary>
        public const int LGCommonTextContext59920 = 256700407;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16066007-Context-601-2-0
        /// 狂怒反击
        /// </summary>
        public const int LGCommonTextContext60120 = 1520431421;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16066008-Context-602-2-0
        /// 奥能静默
        /// </summary>
        public const int LGCommonTextContext60220 = 272840077;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16066009-Context-603-2-0
        /// 圣光惠泽
        /// </summary>
        public const int LGCommonTextContext60320 = 79198085;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30660-Context-604-2-0
        /// 已上阵英雄 {0} / {1}
        /// </summary>
        public const int LGCommonTextContext60420 = 1319973395;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30661-Context-605-2-0
        /// 上阵人数已满
        /// </summary>
        public const int LGCommonTextContext60520 = 1302967787;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30662-Context-606-2-0
        /// 英雄当前状态无法上阵
        /// </summary>
        public const int LGCommonTextContext60620 = 1239519199;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30663-Context-607-2-0
        /// 已集结，无法变更上阵英雄
        /// </summary>
        public const int LGCommonTextContext60720 = 1129657695;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30664-Context-608-2-0
        /// 英雄尚未获得
        /// </summary>
        public const int LGCommonTextContext60820 = 915604915;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30665-Context-609-2-0
        /// 阵容无效，请重新上阵
        /// </summary>
        public const int LGCommonTextContext60920 = 853482395;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30666-Context-610-2-0
        /// 村庄{0}级
        /// </summary>
        public const int LGCommonTextContext61020 = 1539363192;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30667-Context-611-2-0
        /// 已装备 {0} 人 · {1} 件
        /// </summary>
        public const int LGCommonTextContext61120 = 1756815588;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30668-Context-612-2-0
        /// 该功能暂未开放
        /// </summary>
        public const int LGCommonTextContext61220 = 2112120660;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30669-Context-613-2-0
        /// 搭配均衡
        /// </summary>
        public const int LGCommonTextContext61320 = 980487768;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30670-Context-614-2-0
        /// 承伤偏少
        /// </summary>
        public const int LGCommonTextContext61420 = 1709623679;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30671-Context-615-2-0
        /// 治疗偏少
        /// </summary>
        public const int LGCommonTextContext61520 = 336275499;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30672-Context-616-2-0
        /// 群伤偏少
        /// </summary>
        public const int LGCommonTextContext61620 = 777641663;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30673-Context-617-2-0
        /// 输出偏少
        /// </summary>
        public const int LGCommonTextContext61720 = 1746781395;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30674-Context-618-2-0
        /// 刺杀偏少
        /// </summary>
        public const int LGCommonTextContext61820 = 1755188791;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16066011-Context-620-2-0
        /// 打造10级白品武器的材料，蕴含微弱魔法能量的晶体碎片，产自低阶魔物巢穴，微光可附着于武器表面，为基础武器增添一丝杀伤力。
        /// </summary>
        public const int LGCommonTextContext62020 = 432102531;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16066012-Context-621-2-0
        /// 会长经验
        /// </summary>
        public const int LGCommonTextContext62120 = 2114284225;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16066015-Context-624-2-0
        /// 在探索地图中的副本玩法中使用，用于发起副本集结时消耗
        /// </summary>
        public const int LGCommonTextContext62420 = 402829795;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16074003-Context-626-2-0
        /// 别灰心。营火还小，留不住太多人。等斯坦恩村重新站稳脚跟，会有更多人愿意为它拔剑。
        /// </summary>
        public const int LGCommonTextContext62620 = 149823255;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-240017-Context-628-2-0
        /// 萃取永恒之井最纯净的奥术能量凝结而成，稀有资源
        /// </summary>
        public const int LGCommonTextContext62820 = 1541494912;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309400-Context-629-2-0
        /// 霍尔山3.碎石坡通关
        /// </summary>
        public const int LGCommonTextContext62920 = 1657032519;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309401-Context-630-2-0
        /// 霍尔山4.林间岔路通关
        /// </summary>
        public const int LGCommonTextContext63020 = 1412964382;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309402-Context-631-2-0
        /// 致命矿井2.旧矿栈道通关
        /// </summary>
        public const int LGCommonTextContext63120 = 1636669104;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309403-Context-632-2-0
        /// 致命矿井6.毒蛛矿层通关
        /// </summary>
        public const int LGCommonTextContext63220 = 767513246;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309404-Context-633-2-0
        /// 致命矿井10.塌方深井通关
        /// </summary>
        public const int LGCommonTextContext63320 = 1709280756;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309405-Context-634-2-0
        /// 月影湖4.荧火浅滩通关
        /// </summary>
        public const int LGCommonTextContext63420 = 1828393214;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309406-Context-635-2-0
        /// 月影湖12.破网滩涂通关
        /// </summary>
        public const int LGCommonTextContext63520 = 84608176;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309407-Context-636-2-0
        /// 月影湖20.鱼人集结通关
        /// </summary>
        public const int LGCommonTextContext63620 = 1884165566;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309408-Context-637-2-0
        /// 巨骸裂谷4.古木哨点通关
        /// </summary>
        public const int LGCommonTextContext63720 = 1993499884;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309409-Context-638-2-0
        /// 巨骸裂谷12.藤叶暗径通关
        /// </summary>
        public const int LGCommonTextContext63820 = 788594686;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309410-Context-639-2-0
        /// 巨骸裂谷20.雨林集结通关
        /// </summary>
        public const int LGCommonTextContext63920 = 750985795;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309411-Context-640-2-0
        /// 血色庭院4.乌鸦栅门通关
        /// </summary>
        public const int LGCommonTextContext64020 = 2065611768;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309412-Context-641-2-0
        /// 血色庭院12.破旗广场通关
        /// </summary>
        public const int LGCommonTextContext64120 = 1389002354;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309413-Context-642-2-0
        /// 血色庭院20.庭院集结通关
        /// </summary>
        public const int LGCommonTextContext64220 = 1598433924;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309414-Context-643-2-0
        /// 焚骨矿窟10.荒脊集结通关
        /// </summary>
        public const int LGCommonTextContext64320 = 1032966786;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309415-Context-644-2-0
        /// 焚骨矿窟20.矿窟集结通关
        /// </summary>
        public const int LGCommonTextContext64420 = 1037519552;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309416-Context-645-2-0
        /// 焚骨矿窟30.矿脊集结通关
        /// </summary>
        public const int LGCommonTextContext64520 = 1325813282;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309417-Context-646-2-0
        /// 怒涛海崖20.海窟集结通关
        /// </summary>
        public const int LGCommonTextContext64620 = 1505245684;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309418-Context-647-2-0
        /// 怒涛海崖40.风暴集结通关
        /// </summary>
        public const int LGCommonTextContext64720 = 1972461922;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309419-Context-648-2-0
        /// 赤沙荒原20.部落集结通关
        /// </summary>
        public const int LGCommonTextContext64820 = 196677032;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309420-Context-649-2-0
        /// 赤沙荒原40.赤沙集结通关
        /// </summary>
        public const int LGCommonTextContext64920 = 260732883;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309421-Context-650-2-0
        /// 冰霜高地20.冰湖集结通关
        /// </summary>
        public const int LGCommonTextContext65020 = 1806842910;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309422-Context-651-2-0
        /// 冰霜高地40.冰霜集结通关
        /// </summary>
        public const int LGCommonTextContext65120 = 883038124;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309423-Context-652-2-0
        /// 巨魔台地20.村寨集结通关
        /// </summary>
        public const int LGCommonTextContext65220 = 1158680270;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309424-Context-653-2-0
        /// 巨魔台地40.台地集结通关
        /// </summary>
        public const int LGCommonTextContext65320 = 295961992;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309425-Context-654-2-0
        /// 月影废墟20.村寨集结通关
        /// </summary>
        public const int LGCommonTextContext65420 = 612600758;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309426-Context-655-2-0
        /// 月影废墟40.台地集结通关
        /// </summary>
        public const int LGCommonTextContext65520 = 460720252;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309427-Context-656-2-0
        /// 断矛峡谷20.村寨集结通关
        /// </summary>
        public const int LGCommonTextContext65620 = 2139395158;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309428-Context-657-2-0
        /// 断矛峡谷40.台地集结通关
        /// </summary>
        public const int LGCommonTextContext65720 = 1394446400;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309429-Context-658-2-0
        /// 黑铁堡垒20.村寨集结通关
        /// </summary>
        public const int LGCommonTextContext65820 = 58399790;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309430-Context-659-2-0
        /// 黑铁堡垒50.台地集结通关
        /// </summary>
        public const int LGCommonTextContext65920 = 5187487;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309431-Context-660-2-0
        /// 迷雾群岛50.台地集结通关
        /// </summary>
        public const int LGCommonTextContext66020 = 96448180;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309432-Context-661-2-0
        /// 龙骨荒丘50.台地集结通关
        /// </summary>
        public const int LGCommonTextContext66120 = 975574722;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309433-Context-662-2-0
        /// 风暴尖塔50.台地集结通关
        /// </summary>
        public const int LGCommonTextContext66220 = 1773489008;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309434-Context-663-2-0
        /// 熔火裂谷50.台地集结通关
        /// </summary>
        public const int LGCommonTextContext66320 = 1687696866;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309435-Context-664-2-0
        /// 永夜冰原50.台地集结通关
        /// </summary>
        public const int LGCommonTextContext66420 = 681602860;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309436-Context-665-2-0
        /// 星陨荒庭50.台地集结通关
        /// </summary>
        public const int LGCommonTextContext66520 = 521256746;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16074004-Context-666-2-0
        /// 3.碎石坡
        /// </summary>
        public const int LGCommonTextContext66620 = 1354111546;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16074005-Context-667-2-0
        /// 4.林间岔路
        /// </summary>
        public const int LGCommonTextContext66720 = 683965774;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309501-Context-669-2-0
        /// 炉子是修好了，可光有炉火打不出装备。铜锭、部件、金币，哪一样都少不了。
        /// </summary>
        public const int LGCommonTextContext66920 = 926044811;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309503-Context-671-2-0
        /// 村外那些怪物抢走了不少物资，顺路还能挣些金币回来。带人出去打一趟吧。带点材料回来，我就给你开第一炉。
        /// </summary>
        public const int LGCommonTextContext67120 = 2011732420;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309505-Context-673-2-0
        /// 狮鹫哨还能响，说明你们运气不坏。每次吹响它，我都能放出急召信使。
        /// </summary>
        public const int LGCommonTextContext67320 = 743993904;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-309507-Context-675-2-0
        /// 信使会带回三名愿意支援斯坦恩村的人。但谁先踏进村门，就得看命运和狮鹫的眼光了。
        /// </summary>
        public const int LGCommonTextContext67520 = 1515867860;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16074006-Context-676-2-0
        /// 从本层开始，{0}掉落概率提升。
        /// </summary>
        public const int LGCommonTextContext67620 = 1181529913;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16074007-Context-677-2-0
        /// 新生之证
        /// </summary>
        public const int LGCommonTextContext67720 = 1152965185;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16074008-Context-678-2-0
        /// 开拓新生平原的证明，通关霍尔山集结获取。用于提升新生平原地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext67820 = 1648861609;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-9071301-Context-681-2-0
        /// {0}星解锁
        /// </summary>
        public const int LGCommonTextContext68120 = 739728408;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-91970102-Context-683-2-0
        /// 愈战愈勇
        /// </summary>
        public const int LGCommonTextContext68320 = 1856976734;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92090102-Context-687-2-0
        /// 奥能蓄守
        /// </summary>
        public const int LGCommonTextContext68720 = 1897947452;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92090103-Context-688-2-0
        /// 法力澎湃
        /// </summary>
        public const int LGCommonTextContext68820 = 729956494;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-9071323-Context-689-2-0
        /// 法师
        /// </summary>
        public const int LGCommonTextContext68920 = 1577559864;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130102-Context-691-2-0
        /// 救赎之誓
        /// </summary>
        public const int LGCommonTextContext69120 = 1039814592;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130103-Context-692-2-0
        /// 生命赐福
        /// </summary>
        public const int LGCommonTextContext69220 = 359345106;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92080101-Context-694-2-0
        /// 法术散射
        /// </summary>
        public const int LGCommonTextContext69420 = 189291582;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92080102-Context-695-2-0
        /// 术式聚能
        /// </summary>
        public const int LGCommonTextContext69520 = 601583388;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130104-Context-698-2-0
        /// 黑嚎兽栏-普通
        /// </summary>
        public const int LGCommonTextContext69820 = 1110322677;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130105-Context-699-2-0
        /// 消耗副本号角 ×{0}
        /// </summary>
        public const int LGCommonTextContext69920 = 2060901841;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130106-Context-700-2-0
        /// 探索事件奖励：20钻石、500金币（胜利后手动领取）
        /// </summary>
        public const int LGCommonTextContext70020 = 943101533;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130107-Context-701-2-0
        /// 获胜路怪物金币分给参战英雄，回村交税
        /// </summary>
        public const int LGCommonTextContext70120 = 1737968749;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130108-Context-702-2-0
        /// 副本号角不足
        /// </summary>
        public const int LGCommonTextContext70220 = 1642425845;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130109-Context-703-2-0
        /// 村庄收入
        /// </summary>
        public const int LGCommonTextContext70320 = 1488671277;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130111-Context-705-2-0
        /// {0} 在集结战斗中收获金币 {1}，净收益 {2}，缴纳税金 {3}
        /// </summary>
        public const int LGCommonTextContext70520 = 210920446;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130112-Context-706-2-0
        /// {0} 在集结战斗中收获金币 {1}，净收益 {2}，待交税金 {3}
        /// </summary>
        public const int LGCommonTextContext70620 = 137953394;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130113-Context-707-2-0
        /// 消耗{0}，持有{1}
        /// </summary>
        public const int LGCommonTextContext70720 = 1612195930;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130115-Context-709-2-0
        /// 英雄正在前往柜台购买装备
        /// </summary>
        public const int LGCommonTextContext70920 = 988042998;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130116-Context-710-2-0
        /// 英雄或装备正在交易中
        /// </summary>
        public const int LGCommonTextContext71020 = 391291713;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130117-Context-711-2-0
        /// 攻击 {0}→{1}
        /// 生命 {2}→{3}
        /// 护甲 {4}→{5}
        /// </summary>
        public const int LGCommonTextContext71120 = 1564601821;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130118-Context-712-2-0
        /// 这才是像样的装备！
        /// </summary>
        public const int LGCommonTextContext71220 = 5703301;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130119-Context-713-2-0
        /// 暂时无法前往铁匠柜台，请稍后重试
        /// </summary>
        public const int LGCommonTextContext71320 = 1315268073;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710101-Context-714-2-0
        /// 铁刃大剑
        /// </summary>
        public const int LGCommonTextContext71420 = 877720206;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710102-Context-715-2-0
        /// 锋锐匕首
        /// </summary>
        public const int LGCommonTextContext71520 = 1555392740;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710103-Context-716-2-0
        /// 硬木火枪
        /// </summary>
        public const int LGCommonTextContext71620 = 1619481166;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710104-Context-717-2-0
        /// 藤蔓法杖
        /// </summary>
        public const int LGCommonTextContext71720 = 248284888;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710105-Context-718-2-0
        /// 灵语魔导书
        /// </summary>
        public const int LGCommonTextContext71820 = 579504926;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-876005-Context-719-2-0
        /// 坚硬的兽爪
        /// </summary>
        public const int LGCommonTextContext71920 = 931970065;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130120-Context-720-2-0
        /// 探索等级
        /// </summary>
        public const int LGCommonTextContext72020 = 1664694827;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130122-Context-722-2-0
        /// 当前等级
        /// </summary>
        public const int LGCommonTextContext72220 = 1103711407;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130123-Context-723-2-0
        /// 下级等级
        /// </summary>
        public const int LGCommonTextContext72320 = 298657987;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130125-Context-725-2-0
        /// 升级
        /// </summary>
        public const int LGCommonTextContext72520 = 1458993639;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130126-Context-726-2-0
        /// 本阶段暂未开放更高探索等级
        /// </summary>
        public const int LGCommonTextContext72620 = 1836636439;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130127-Context-727-2-0
        /// 已经升级到最高等级
        /// </summary>
        public const int LGCommonTextContext72720 = 1919945827;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130128-Context-728-2-0
        /// {0}不足！
        /// </summary>
        public const int LGCommonTextContext72820 = 721072731;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130129-Context-729-2-0
        /// 探索等级已变化，请重试
        /// </summary>
        public const int LGCommonTextContext72920 = 94734895;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130130-Context-730-2-0
        /// 探索等级提升
        /// </summary>
        public const int LGCommonTextContext73020 = 462597123;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130132-Context-732-2-0
        /// 新解锁
        /// </summary>
        public const int LGCommonTextContext73220 = 275140715;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130133-Context-733-2-0
        /// 概率提升
        /// </summary>
        public const int LGCommonTextContext73320 = 294771979;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130134-Context-734-2-0
        /// 获得奖励
        /// </summary>
        public const int LGCommonTextContext73420 = 1866873315;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130137-Context-737-2-0
        /// 普通
        /// </summary>
        public const int LGCommonTextContext73720 = 823389323;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130138-Context-738-2-0
        /// 绿色
        /// </summary>
        public const int LGCommonTextContext73820 = 590640131;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130139-Context-739-2-0
        /// 蓝色
        /// </summary>
        public const int LGCommonTextContext73920 = 1524100419;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130140-Context-740-2-0
        /// 紫色
        /// </summary>
        public const int LGCommonTextContext74020 = 165010823;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130141-Context-741-2-0
        /// 橙色
        /// </summary>
        public const int LGCommonTextContext74120 = 298975975;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130142-Context-742-2-0
        /// 黑嚎兽栏-困难
        /// </summary>
        public const int LGCommonTextContext74220 = 1151424443;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130143-Context-743-2-0
        /// 探索事件奖励：40钻石、1000金币（胜利后手动领取）
        /// </summary>
        public const int LGCommonTextContext74320 = 1909962635;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130144-Context-744-2-0
        /// {0}已达上限
        /// </summary>
        public const int LGCommonTextContext74420 = 920767151;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130145-Context-745-2-0
        /// 购买次数不足
        /// </summary>
        public const int LGCommonTextContext74520 = 96051967;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130146-Context-746-2-0
        /// {0}不足
        /// </summary>
        public const int LGCommonTextContext74620 = 1862289643;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130149-Context-749-2-0
        /// 每日限购:{0}/{1}
        /// </summary>
        public const int LGCommonTextContext74920 = 406067719;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130150-Context-750-2-0
        /// {0}分钟后，会恢复{1}个{2}
        /// </summary>
        public const int LGCommonTextContext75020 = 1919669511;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130151-Context-751-2-0
        /// 已购买{0}个{1}
        /// </summary>
        public const int LGCommonTextContext75120 = 71318443;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130152-Context-752-2-0
        /// {0}购买已结算，请勿重复领取
        /// </summary>
        public const int LGCommonTextContext75220 = 972669551;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130153-Context-753-2-0
        /// {0}级 铁匠铺
        /// </summary>
        public const int LGCommonTextContext75320 = 2059474995;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130154-Context-754-2-0
        /// 升级条件: &lt;color=#FD2B2B&gt;{0}{1}通关&lt;/color&gt;
        /// </summary>
        public const int LGCommonTextContext75420 = 53678071;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130155-Context-755-2-0
        /// 升级未完成，请检查升级条件、金币和当前等级
        /// </summary>
        public const int LGCommonTextContext75520 = 1825983699;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130156-Context-756-2-0
        /// 建筑升级完成
        /// </summary>
        public const int LGCommonTextContext75620 = 1594128959;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-252011-Context-757-2-0
        /// 打造10级绿品武器的材料，凶猛野兽的利爪经风干硬化后坚锐无比，常被用于武器尖端或护手，增强武器的撕裂伤害与耐用性。
        /// </summary>
        public const int LGCommonTextContext75720 = 1603554314;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130157-Context-758-2-0
        /// {0}万
        /// </summary>
        public const int LGCommonTextContext75820 = 1200893498;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130158-Context-759-2-0
        /// {0}亿
        /// </summary>
        public const int LGCommonTextContext75920 = 828762572;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130159-Context-760-2-0
        /// {0}兆
        /// </summary>
        public const int LGCommonTextContext76020 = 1152618119;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30515-Context-761-2-0
        /// 自动生产：已开启
        /// </summary>
        public const int LGCommonTextContext76120 = 343860412;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30516-Context-762-2-0
        /// 自动生产：已关闭
        /// </summary>
        public const int LGCommonTextContext76220 = 287905876;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30517-Context-763-2-0
        /// {0}正在等候用餐
        /// </summary>
        public const int LGCommonTextContext76320 = 2061399336;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30518-Context-764-2-0
        /// {0}正在前往旅店
        /// </summary>
        public const int LGCommonTextContext76420 = 504606912;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30519-Context-765-2-0
        /// {0}用餐中，剩余{1:0.0}秒
        /// </summary>
        public const int LGCommonTextContext76520 = 90786836;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30520-Context-766-2-0
        /// {0}已完成用餐
        /// </summary>
        public const int LGCommonTextContext76620 = 894264121;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30521-Context-767-2-0
        /// {0} · 行动力 {1}/{2} · 本人金币 {3}
        /// </summary>
        public const int LGCommonTextContext76720 = 168661685;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30522-Context-768-2-0
        /// 领取旅店收入
        /// </summary>
        public const int LGCommonTextContext76820 = 1680952433;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30523-Context-769-2-0
        /// 取消等候
        /// </summary>
        public const int LGCommonTextContext76920 = 2143171661;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30524-Context-770-2-0
        /// 行动力 +{0}
        /// </summary>
        public const int LGCommonTextContext77020 = 1436806398;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30525-Context-771-2-0
        /// 吃完快出来啊！要饿死了！
        /// </summary>
        public const int LGCommonTextContext77120 = 252308350;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30526-Context-772-2-0
        /// 该补货了！
        /// </summary>
        public const int LGCommonTextContext77220 = 1387272686;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30527-Context-773-2-0
        /// 我破产了，打钱！
        /// </summary>
        public const int LGCommonTextContext77320 = 1830807478;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30528-Context-774-2-0
        /// 旅馆快开门吧！
        /// </summary>
        public const int LGCommonTextContext77420 = 1764675622;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30529-Context-775-2-0
        /// 旅店收入 {0}
        /// </summary>
        public const int LGCommonTextContext77520 = 132271238;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30530-Context-776-2-0
        /// {0}已恢复行动力
        /// </summary>
        public const int LGCommonTextContext77620 = 368281137;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30531-Context-777-2-0
        /// 到达灰烬矿脊
        /// </summary>
        public const int LGCommonTextContext77720 = 1302605881;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30532-Context-778-2-0
        /// 到达风暴海岸
        /// </summary>
        public const int LGCommonTextContext77820 = 1087717381;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30533-Context-779-2-0
        /// 到达赤沙荒原
        /// </summary>
        public const int LGCommonTextContext77920 = 550205573;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30534-Context-780-2-0
        /// 到达冰霜高地
        /// </summary>
        public const int LGCommonTextContext78020 = 1342184568;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30535-Context-781-2-0
        /// 到达巨魔台地
        /// </summary>
        public const int LGCommonTextContext78120 = 2037633440;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30536-Context-782-2-0
        /// 到达月影废墟
        /// </summary>
        public const int LGCommonTextContext78220 = 698881148;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30537-Context-783-2-0
        /// 到达断矛峡谷
        /// </summary>
        public const int LGCommonTextContext78320 = 656046204;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30538-Context-784-2-0
        /// 到达黑铁堡垒
        /// </summary>
        public const int LGCommonTextContext78420 = 1163076872;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30539-Context-785-2-0
        /// 到达迷雾群岛
        /// </summary>
        public const int LGCommonTextContext78520 = 704552736;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30540-Context-786-2-0
        /// 到达龙骨荒丘
        /// </summary>
        public const int LGCommonTextContext78620 = 1340388141;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30541-Context-787-2-0
        /// 到达风暴尖塔
        /// </summary>
        public const int LGCommonTextContext78720 = 1517816869;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30542-Context-788-2-0
        /// 到达熔火裂谷
        /// </summary>
        public const int LGCommonTextContext78820 = 1603587453;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30543-Context-789-2-0
        /// 到达永夜冰原
        /// </summary>
        public const int LGCommonTextContext78920 = 1032130877;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30544-Context-790-2-0
        /// 到达星陨荒庭
        /// </summary>
        public const int LGCommonTextContext79020 = 1324815898;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-30545-Context-791-2-0
        /// 到达世界之门
        /// </summary>
        public const int LGCommonTextContext79120 = 584693518;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130160-Context-792-2-0
        /// 自动生产：开启
        /// </summary>
        public const int LGCommonTextContext79220 = 775367342;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130161-Context-793-2-0
        /// 自动生产：关闭
        /// </summary>
        public const int LGCommonTextContext79320 = 1464900346;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130162-Context-794-2-0
        /// 里面的人快点啊！疼死啦！
        /// </summary>
        public const int LGCommonTextContext79420 = 137697874;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130165-Context-797-2-0
        /// 当前无法治疗
        /// </summary>
        public const int LGCommonTextContext79720 = 1525420202;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130167-Context-799-2-0
        /// 原料不足或配方尚未开放
        /// </summary>
        public const int LGCommonTextContext79920 = 219160758;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130169-Context-801-2-0
        /// 拥有数量：{0}
        /// </summary>
        public const int LGCommonTextContext80120 = 548236616;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130170-Context-802-2-0
        /// 该品质副本的搜索、战斗与掉落尚未交付
        /// </summary>
        public const int LGCommonTextContext80220 = 1826643679;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130171-Context-803-2-0
        /// {0}解锁
        /// </summary>
        public const int LGCommonTextContext80320 = 443351799;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130172-Context-804-2-0
        /// {0}后解锁
        /// </summary>
        public const int LGCommonTextContext80420 = 566575823;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130174-Context-806-2-0
        /// 探索中
        /// </summary>
        public const int LGCommonTextContext80620 = 431192487;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130175-Context-807-2-0
        /// 已通关
        /// </summary>
        public const int LGCommonTextContext80720 = 25176991;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130177-Context-809-2-0
        /// 行动力：{0}/{1}
        /// </summary>
        public const int LGCommonTextContext80920 = 1527573303;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130179-Context-811-2-0
        /// 西部旷野
        /// </summary>
        public const int LGCommonTextContext81120 = 1351764900;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130180-Context-812-2-0
        /// 幽暗沼泽
        /// </summary>
        public const int LGCommonTextContext81220 = 562053745;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130181-Context-813-2-0
        /// 环形山脉
        /// </summary>
        public const int LGCommonTextContext81320 = 1976842605;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130182-Context-814-2-0
        /// 埋骨林地
        /// </summary>
        public const int LGCommonTextContext81420 = 1223931653;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130183-Context-815-2-0
        /// 灰烬矿脊
        /// </summary>
        public const int LGCommonTextContext81520 = 1600736993;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130184-Context-816-2-0
        /// 风暴海岸
        /// </summary>
        public const int LGCommonTextContext81620 = 987686601;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130185-Context-817-2-0
        /// 赤沙荒原
        /// </summary>
        public const int LGCommonTextContext81720 = 576104813;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130186-Context-818-2-0
        /// 冰霜高地
        /// </summary>
        public const int LGCommonTextContext81820 = 211039349;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130187-Context-819-2-0
        /// 巨魔台地
        /// </summary>
        public const int LGCommonTextContext81920 = 876055593;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130188-Context-820-2-0
        /// 月影废墟
        /// </summary>
        public const int LGCommonTextContext82020 = 577103868;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130189-Context-821-2-0
        /// 断矛峡谷
        /// </summary>
        public const int LGCommonTextContext82120 = 1808686144;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130190-Context-822-2-0
        /// 黑铁堡垒
        /// </summary>
        public const int LGCommonTextContext82220 = 1568662587;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130191-Context-823-2-0
        /// 迷雾群岛
        /// </summary>
        public const int LGCommonTextContext82320 = 947625415;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130192-Context-824-2-0
        /// 龙骨荒丘
        /// </summary>
        public const int LGCommonTextContext82420 = 2103013179;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130193-Context-825-2-0
        /// 风暴尖塔
        /// </summary>
        public const int LGCommonTextContext82520 = 690771103;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130194-Context-826-2-0
        /// 熔火裂谷
        /// </summary>
        public const int LGCommonTextContext82620 = 1642973595;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130195-Context-827-2-0
        /// 永夜冰原
        /// </summary>
        public const int LGCommonTextContext82720 = 1138169583;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130196-Context-828-2-0
        /// 星陨荒庭
        /// </summary>
        public const int LGCommonTextContext82820 = 164688043;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130197-Context-829-2-0
        /// 世界之门
        /// </summary>
        public const int LGCommonTextContext82920 = 1040908727;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130198-Context-830-2-0
        /// 东部大陆
        /// </summary>
        public const int LGCommonTextContext83020 = 690538700;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130199-Context-831-2-0
        /// 世界边境
        /// </summary>
        public const int LGCommonTextContext83120 = 667024868;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130200-Context-832-2-0
        /// 古代遗迹
        /// </summary>
        public const int LGCommonTextContext83220 = 580868070;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130201-Context-833-2-0
        /// 元素灾变
        /// </summary>
        public const int LGCommonTextContext83320 = 799984222;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130202-Context-834-2-0
        /// 银锭
        /// </summary>
        public const int LGCommonTextContext83420 = 1789669658;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130203-Context-835-2-0
        /// 打造20级装备的基础材料，比铜锭稀有的深层矿山金属，质地坚硬且带净化属性，常与其他矿石搭配提升成品品质。
        /// </summary>
        public const int LGCommonTextContext83520 = 1290451618;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130204-Context-836-2-0
        /// 青铜锭
        /// </summary>
        public const int LGCommonTextContext83620 = 950159742;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130205-Context-837-2-0
        /// 打造30级装备的基础材料，由铜与锡熔炼而成的合金锭，质地坚硬且延展性好，广泛应用于各类三阶物品制作。
        /// </summary>
        public const int LGCommonTextContext83720 = 113404246;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130206-Context-838-2-0
        /// 金锭
        /// </summary>
        public const int LGCommonTextContext83820 = 1031933674;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130207-Context-839-2-0
        /// 打造40级装备的基础材料，由深层金矿熔炼而成的金锭，质地柔软且延展性好，广泛应用于各类四阶物品制作。
        /// </summary>
        public const int LGCommonTextContext83920 = 1119696386;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130208-Context-840-2-0
        /// 秘银锭
        /// </summary>
        public const int LGCommonTextContext84020 = 669735203;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130209-Context-841-2-0
        /// 打造50级装备的基础材料，由深层秘银矿熔炼而成的锭块，质地坚硬且轻盈，自带魔法传导属性，是高阶物品的核心基础材料。
        /// </summary>
        public const int LGCommonTextContext84120 = 485875371;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130210-Context-842-2-0
        /// 源质锭
        /// </summary>
        public const int LGCommonTextContext84220 = 1797917456;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130211-Context-843-2-0
        /// 打造60级装备的基础材料，由源质矿脉熔炼而成的锭块，蕴含元素之力，是打造六十级装备的核心基础材料。
        /// </summary>
        public const int LGCommonTextContext84320 = 749588728;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130212-Context-844-2-0
        /// 西部之证
        /// </summary>
        public const int LGCommonTextContext84420 = 1775701872;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130213-Context-845-2-0
        /// 开拓西部旷野的证明，通关致命矿井集结获取。用于提升西部旷野地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext84520 = 1090415384;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130214-Context-846-2-0
        /// 幽暗之证
        /// </summary>
        public const int LGCommonTextContext84620 = 2000989416;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130215-Context-847-2-0
        /// 开拓幽暗沼泽的证明，通关月影湖集结获取。用于提升幽暗沼泽地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext84720 = 205345200;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130216-Context-848-2-0
        /// 环形之证
        /// </summary>
        public const int LGCommonTextContext84820 = 1707133256;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130217-Context-849-2-0
        /// 开拓环形山脉的证明，通关巨骸裂谷集结获取。用于提升环形山脉地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext84920 = 306965168;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130218-Context-850-2-0
        /// 埋骨之证
        /// </summary>
        public const int LGCommonTextContext85020 = 1782051571;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130219-Context-851-2-0
        /// 开拓埋骨林地的证明，通关血色庭院集结获取。用于提升埋骨林地地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext85120 = 838785711;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130220-Context-852-2-0
        /// 灰烬之证
        /// </summary>
        public const int LGCommonTextContext85220 = 1392184962;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130221-Context-853-2-0
        /// 开拓灰烬矿脊的证明，通关灰烬矿脊集结获取。用于提升灰烬矿脊地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext85320 = 1436132710;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130222-Context-854-2-0
        /// 海岸之证
        /// </summary>
        public const int LGCommonTextContext85420 = 1839597486;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130223-Context-855-2-0
        /// 开拓风暴海岸的证明，通关风暴海岸集结获取。用于提升风暴海岸地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext85520 = 133345530;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130224-Context-856-2-0
        /// 赤沙之证
        /// </summary>
        public const int LGCommonTextContext85620 = 618398178;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130225-Context-857-2-0
        /// 开拓赤沙荒原的证明，通关赤沙荒原集结获取。用于提升赤沙荒原地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext85720 = 325998622;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130226-Context-858-2-0
        /// 冰霜之证
        /// </summary>
        public const int LGCommonTextContext85820 = 1791267382;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130227-Context-859-2-0
        /// 开拓冰霜高地的证明，通关冰霜高地集结获取。用于提升冰霜高地地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext85920 = 44245450;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130228-Context-860-2-0
        /// 巨魔之证
        /// </summary>
        public const int LGCommonTextContext86020 = 1900316763;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130229-Context-861-2-0
        /// 开拓巨魔台地的证明，通关巨魔台地集结获取。用于提升巨魔台地地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext86120 = 1083789303;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130230-Context-862-2-0
        /// 月影之证
        /// </summary>
        public const int LGCommonTextContext86220 = 277516192;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130231-Context-863-2-0
        /// 开拓月影废墟的证明，通关月影废墟集结获取。用于提升月影废墟地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext86320 = 1232166892;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130232-Context-864-2-0
        /// 断矛之证
        /// </summary>
        public const int LGCommonTextContext86420 = 2124171120;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130233-Context-865-2-0
        /// 开拓断矛峡谷的证明，通关断矛峡谷集结获取。用于提升断矛峡谷地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext86520 = 377287484;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130234-Context-866-2-0
        /// 黑铁之证
        /// </summary>
        public const int LGCommonTextContext86620 = 380531256;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130235-Context-867-2-0
        /// 开拓黑铁堡垒的证明，通关黑铁堡垒集结获取。用于提升黑铁堡垒地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext86720 = 1410378780;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130236-Context-868-2-0
        /// 迷雾之证
        /// </summary>
        public const int LGCommonTextContext86820 = 1917873096;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130237-Context-869-2-0
        /// 开拓迷雾群岛的证明，通关迷雾群岛集结获取。用于提升迷雾群岛地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext86920 = 470368684;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130238-Context-870-2-0
        /// 龙骨之证
        /// </summary>
        public const int LGCommonTextContext87020 = 139003955;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130239-Context-871-2-0
        /// 开拓龙骨荒丘的证明，通关龙骨荒丘集结获取。用于提升龙骨荒丘地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext87120 = 1183204403;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130240-Context-872-2-0
        /// 尖塔之证
        /// </summary>
        public const int LGCommonTextContext87220 = 650302014;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130241-Context-873-2-0
        /// 开拓风暴尖塔的证明，通关风暴尖塔集结获取。用于提升风暴尖塔地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext87320 = 1174216670;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130242-Context-874-2-0
        /// 熔火之证
        /// </summary>
        public const int LGCommonTextContext87420 = 1113703994;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130243-Context-875-2-0
        /// 开拓熔火裂谷的证明，通关熔火裂谷集结获取。用于提升熔火裂谷地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext87520 = 1621057634;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130244-Context-876-2-0
        /// 永夜之证
        /// </summary>
        public const int LGCommonTextContext87620 = 1416889606;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130245-Context-877-2-0
        /// 开拓永夜冰原的证明，通关永夜冰原集结获取。用于提升永夜冰原地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext87720 = 1133356790;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130246-Context-878-2-0
        /// 星陨之证
        /// </summary>
        public const int LGCommonTextContext87820 = 738494890;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130247-Context-879-2-0
        /// 开拓星陨荒庭的证明，通关星陨荒庭集结获取。用于提升星陨荒庭地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext87920 = 1683189538;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130248-Context-880-2-0
        /// 世界之证
        /// </summary>
        public const int LGCommonTextContext88020 = 824093363;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130249-Context-881-2-0
        /// 开拓世界之门的证明，通关世界之门集结获取。用于提升世界之门地图的探索等级，提升地图出现稀有副本的概率
        /// </summary>
        public const int LGCommonTextContext88120 = 230352883;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130250-Context-882-2-0
        /// 灵魂圣所
        /// </summary>
        public const int LGCommonTextContext88220 = 2140077728;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130251-Context-883-2-0
        /// 灵魂医者
        /// </summary>
        public const int LGCommonTextContext88320 = 602623080;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130252-Context-884-2-0
        /// 排队中...
        /// </summary>
        public const int LGCommonTextContext88420 = 154065072;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130253-Context-885-2-0
        /// 暂无英雄
        /// </summary>
        public const int LGCommonTextContext88520 = 794769280;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130254-Context-886-2-0
        /// 加速复活
        /// </summary>
        public const int LGCommonTextContext88620 = 1172316696;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130255-Context-887-2-0
        /// 建造
        /// </summary>
        public const int LGCommonTextContext88720 = 1114199072;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130256-Context-888-2-0
        /// 复活时间：{0}秒
        /// </summary>
        public const int LGCommonTextContext88820 = 1898181160;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130257-Context-889-2-0
        /// 复活人数：{0}/{1}
        /// </summary>
        public const int LGCommonTextContext88920 = 2131811176;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130259-Context-891-2-0
        /// 当前复活状态已改变
        /// </summary>
        public const int LGCommonTextContext89120 = 719526879;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130260-Context-892-2-0
        /// {0}级灵魂圣所
        /// </summary>
        public const int LGCommonTextContext89220 = 1433914594;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130261-Context-893-2-0
        /// 复活完成
        /// </summary>
        public const int LGCommonTextContext89320 = 1942845254;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130262-Context-894-2-0
        /// 领取主线任务奖励后开放
        /// </summary>
        public const int LGCommonTextContext89420 = 262271014;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130263-Context-895-2-0
        /// 村庄达到临时营地II
        /// </summary>
        public const int LGCommonTextContext89520 = 1894899818;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130264-Context-896-2-0
        /// 村庄达到初级村庄I
        /// </summary>
        public const int LGCommonTextContext89620 = 708424322;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130265-Context-897-2-0
        /// 村庄达到初级村庄III
        /// </summary>
        public const int LGCommonTextContext89720 = 171870302;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130266-Context-898-2-0
        /// 村庄达到中级村庄II
        /// </summary>
        public const int LGCommonTextContext89820 = 1683327294;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130267-Context-899-2-0
        /// 村庄达到高级村庄I
        /// </summary>
        public const int LGCommonTextContext89920 = 2105614682;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130268-Context-900-2-0
        /// 村庄达到高级村庄III
        /// </summary>
        public const int LGCommonTextContext90020 = 1152377110;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130269-Context-901-2-0
        /// 村庄达到高级村庄VI
        /// </summary>
        public const int LGCommonTextContext90120 = 542519966;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130270-Context-902-2-0
        /// 村庄达到无畏要塞I
        /// </summary>
        public const int LGCommonTextContext90220 = 202277365;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130271-Context-903-2-0
        /// 墓地说明
        /// </summary>
        public const int LGCommonTextContext90320 = 1212762421;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130272-Context-904-2-0
        /// 1、英雄在遭遇致命伤害时会变成死亡状态；
        /// 2、死亡状态下英雄会自己来到灵魂医者处进行复活；
        /// 3、复活需要等待一定时间；
        /// 4、消耗金币可进行快速复活。
        /// </summary>
        public const int LGCommonTextContext90420 = 2079135637;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130274-Context-906-2-0
        /// 点击切换到最新地图
        /// </summary>
        public const int LGCommonTextContext90620 = 269473685;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130275-Context-907-2-0
        /// 通关{0}后可查看
        /// </summary>
        public const int LGCommonTextContext90720 = 1091486197;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130277-Context-909-2-0
        /// 奖励预览
        /// </summary>
        public const int LGCommonTextContext90920 = 2078713165;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130278-Context-910-2-0
        /// 拥有数量: {0}
        /// </summary>
        public const int LGCommonTextContext91020 = 529209714;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130279-Context-911-2-0
        /// 霍尔山12.山顶集结地通关
        /// </summary>
        public const int LGCommonTextContext91120 = 866562238;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130280-Context-912-2-0
        /// 致命矿井12.矿底集结通关
        /// </summary>
        public const int LGCommonTextContext91220 = 31245395;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130281-Context-913-2-0
        /// 月影湖30.月湖集结通关
        /// </summary>
        public const int LGCommonTextContext91320 = 71961319;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130282-Context-914-2-0
        /// 巨骸裂谷30.巨骨集结通关
        /// </summary>
        public const int LGCommonTextContext91420 = 111900735;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130283-Context-915-2-0
        /// 血色庭院30.血色集结通关
        /// </summary>
        public const int LGCommonTextContext91520 = 1450976915;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130289-Context-921-2-0
        /// 月影废墟50.台地集结通关
        /// </summary>
        public const int LGCommonTextContext92120 = 1021359162;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130290-Context-922-2-0
        /// 断矛峡谷50.台地集结通关
        /// </summary>
        public const int LGCommonTextContext92220 = 1558636413;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130298-Context-930-2-0
        /// 未到解锁时间
        /// </summary>
        public const int LGCommonTextContext93020 = 114450026;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130299-Context-931-2-0
        /// {0}天
        /// </summary>
        public const int LGCommonTextContext93120 = 344511474;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130300-Context-932-2-0
        /// {0}小时
        /// </summary>
        public const int LGCommonTextContext93220 = 1619380838;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130301-Context-933-2-0
        /// {0}分钟
        /// </summary>
        public const int LGCommonTextContext93320 = 1616599470;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130302-Context-934-2-0
        /// {0}秒
        /// </summary>
        public const int LGCommonTextContext93420 = 726885410;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130303-Context-935-2-0
        /// 复活耗时（秒）
        /// </summary>
        public const int LGCommonTextContext93520 = 1722666314;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360102-Context-938-2-0
        /// 建筑配置不可用
        /// </summary>
        public const int LGCommonTextContext93820 = 868659358;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360103-Context-939-2-0
        /// 建筑尚未开放
        /// </summary>
        public const int LGCommonTextContext93920 = 1088449430;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360105-Context-941-2-0
        /// 已解锁配方
        /// </summary>
        public const int LGCommonTextContext94120 = 789573823;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360106-Context-942-2-0
        /// 村庄等级已改变，请重新确认
        /// </summary>
        public const int LGCommonTextContext94220 = 436722187;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360107-Context-943-2-0
        /// 村庄可驻扎{0}人
        /// </summary>
        public const int LGCommonTextContext94320 = 1207627843;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360108-Context-944-2-0
        /// 英雄可升{0}级
        /// </summary>
        public const int LGCommonTextContext94420 = 704698719;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360109-Context-945-2-0
        /// 税率提升至{0}%
        /// </summary>
        public const int LGCommonTextContext94520 = 1915897975;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360200-Context-946-2-0
        /// 炼金商店
        /// </summary>
        public const int LGCommonTextContext94620 = 390281576;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360201-Context-947-2-0
        /// 珠宝匠
        /// </summary>
        public const int LGCommonTextContext94720 = 179667408;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360202-Context-948-2-0
        /// 裁缝店
        /// </summary>
        public const int LGCommonTextContext94820 = 1331296800;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360203-Context-949-2-0
        /// 裁缝
        /// </summary>
        public const int LGCommonTextContext94920 = 1278028120;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360205-Context-951-2-0
        /// 霍尔山8.蛛网密林通关
        /// </summary>
        public const int LGCommonTextContext95120 = 916104743;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360207-Context-953-2-0
        /// 致命矿井4.碎石矿坑通关
        /// </summary>
        public const int LGCommonTextContext95320 = 1169017535;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360208-Context-954-2-0
        /// 致命矿井8.炸药仓库通关
        /// </summary>
        public const int LGCommonTextContext95420 = 156156395;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360210-Context-956-2-0
        /// 月影湖8.灰藤岔路通关
        /// </summary>
        public const int LGCommonTextContext95620 = 1365489012;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360211-Context-957-2-0
        /// 月影湖16.乱鳞巢穴通关
        /// </summary>
        public const int LGCommonTextContext95720 = 1601460816;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360213-Context-959-2-0
        /// 巨骸裂谷8.暴龙足迹通关
        /// </summary>
        public const int LGCommonTextContext95920 = 2022036004;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360214-Context-960-2-0
        /// 巨骸裂谷16.沉木营地通关
        /// </summary>
        public const int LGCommonTextContext96020 = 559612437;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360216-Context-962-2-0
        /// 血色庭院8.白骨岗哨通关
        /// </summary>
        public const int LGCommonTextContext96220 = 1078121497;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360217-Context-963-2-0
        /// 血色庭院16.圣像残庭通关
        /// </summary>
        public const int LGCommonTextContext96320 = 1993239509;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360219-Context-965-2-0
        /// 焚骨矿窟8.蛛巢矿窟通关
        /// </summary>
        public const int LGCommonTextContext96520 = 461835577;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360220-Context-966-2-0
        /// 焚骨矿窟16.悬空矿梯通关
        /// </summary>
        public const int LGCommonTextContext96620 = 1923023660;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360221-Context-967-2-0
        /// 完成章节任务3-4
        /// </summary>
        public const int LGCommonTextContext96720 = 2099042784;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360222-Context-968-2-0
        /// 完成章节任务7-1
        /// </summary>
        public const int LGCommonTextContext96820 = 1060994636;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360228-Context-974-2-0
        /// 粗布外衣
        /// </summary>
        public const int LGCommonTextContext97420 = 1412049631;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360229-Context-975-2-0
        /// 铜质戒指
        /// </summary>
        public const int LGCommonTextContext97520 = 123358415;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360235-Context-981-2-0
        /// 亚麻外衣
        /// </summary>
        public const int LGCommonTextContext98120 = 2076639429;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360236-Context-982-2-0
        /// 青铜戒指
        /// </summary>
        public const int LGCommonTextContext98220 = 1378326897;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360237-Context-983-2-0
        /// 钢纹大剑
        /// </summary>
        public const int LGCommonTextContext98320 = 1086477217;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360238-Context-984-2-0
        /// 淬毒匕首
        /// </summary>
        public const int LGCommonTextContext98420 = 2026248093;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360239-Context-985-2-0
        /// 精工火枪
        /// </summary>
        public const int LGCommonTextContext98520 = 1233164437;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360240-Context-986-2-0
        /// 水之法杖
        /// </summary>
        public const int LGCommonTextContext98620 = 264489864;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360241-Context-987-2-0
        /// 秘法魔导书
        /// </summary>
        public const int LGCommonTextContext98720 = 1402003824;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360242-Context-988-2-0
        /// 锁甲外衣
        /// </summary>
        public const int LGCommonTextContext98820 = 170094496;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360243-Context-989-2-0
        /// 银质戒指
        /// </summary>
        public const int LGCommonTextContext98920 = 472338352;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360244-Context-990-2-0
        /// 重铁大剑
        /// </summary>
        public const int LGCommonTextContext99020 = 202822155;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360245-Context-991-2-0
        /// 迅捷匕首
        /// </summary>
        public const int LGCommonTextContext99120 = 921254247;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360246-Context-992-2-0
        /// 雕花火枪
        /// </summary>
        public const int LGCommonTextContext99220 = 824563603;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360247-Context-993-2-0
        /// 云杉法杖
        /// </summary>
        public const int LGCommonTextContext99320 = 1338162567;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360248-Context-994-2-0
        /// 学者魔导书
        /// </summary>
        public const int LGCommonTextContext99420 = 2145303179;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360249-Context-995-2-0
        /// 棉质外衣
        /// </summary>
        public const int LGCommonTextContext99520 = 898605839;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360250-Context-996-2-0
        /// 赤铜戒指
        /// </summary>
        public const int LGCommonTextContext99620 = 676064252;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360251-Context-997-2-0
        /// 裂岩大剑
        /// </summary>
        public const int LGCommonTextContext99720 = 582842704;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360252-Context-998-2-0
        /// 影牙匕首
        /// </summary>
        public const int LGCommonTextContext99820 = 1543210592;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360253-Context-999-2-0
        /// 鹰角火枪
        /// </summary>
        public const int LGCommonTextContext99920 = 841750468;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360254-Context-1000-2-0
        /// 荆棘法杖
        /// </summary>
        public const int LGCommonTextContext100020 = 638688013;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360255-Context-1001-2-0
        /// 自然魔导书
        /// </summary>
        public const int LGCommonTextContext100120 = 1697032163;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360256-Context-1002-2-0
        /// 毛料外衣
        /// </summary>
        public const int LGCommonTextContext100220 = 1156226969;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360257-Context-1003-2-0
        /// 星纹戒指
        /// </summary>
        public const int LGCommonTextContext100320 = 1199317491;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360258-Context-1004-2-0
        /// 寒钢大剑
        /// </summary>
        public const int LGCommonTextContext100420 = 574581693;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360259-Context-1005-2-0
        /// 刺骨匕首
        /// </summary>
        public const int LGCommonTextContext100520 = 606263851;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360260-Context-1006-2-0
        /// 鹰隼火枪
        /// </summary>
        public const int LGCommonTextContext100620 = 1830193066;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360261-Context-1007-2-0
        /// 火焰法杖
        /// </summary>
        public const int LGCommonTextContext100720 = 1365247808;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360262-Context-1008-2-0
        /// 奥术魔导书
        /// </summary>
        public const int LGCommonTextContext100820 = 696159310;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360263-Context-1009-2-0
        /// 精钢外衣
        /// </summary>
        public const int LGCommonTextContext100920 = 931796440;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360264-Context-1010-2-0
        /// 青铜纹戒指
        /// </summary>
        public const int LGCommonTextContext101020 = 491066481;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360265-Context-1011-2-0
        /// 精铁大剑
        /// </summary>
        public const int LGCommonTextContext101120 = 1175933703;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360266-Context-1012-2-0
        /// 轻盈匕首
        /// </summary>
        public const int LGCommonTextContext101220 = 251877733;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360267-Context-1013-2-0
        /// 精工雕花枪
        /// </summary>
        public const int LGCommonTextContext101320 = 299811695;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360268-Context-1014-2-0
        /// 橡木之心法杖
        /// </summary>
        public const int LGCommonTextContext101420 = 1750171249;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360269-Context-1015-2-0
        /// 博学者魔导书
        /// </summary>
        public const int LGCommonTextContext101520 = 247904591;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360270-Context-1016-2-0
        /// 丝绸外衣
        /// </summary>
        public const int LGCommonTextContext101620 = 308083960;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360271-Context-1017-2-0
        /// 白银戒指
        /// </summary>
        public const int LGCommonTextContext101720 = 669072254;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360272-Context-1018-2-0
        /// 巨熊大剑
        /// </summary>
        public const int LGCommonTextContext101820 = 1271555388;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360273-Context-1019-2-0
        /// 猎豹匕首
        /// </summary>
        public const int LGCommonTextContext101920 = 1599664886;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360274-Context-1020-2-0
        /// 狩猎火枪
        /// </summary>
        public const int LGCommonTextContext102020 = 806041417;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360275-Context-1021-2-0
        /// 生命法杖
        /// </summary>
        public const int LGCommonTextContext102120 = 26454999;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360276-Context-1022-2-0
        /// 丛林魔导书
        /// </summary>
        public const int LGCommonTextContext102220 = 166031469;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360277-Context-1023-2-0
        /// 魔纹外衣
        /// </summary>
        public const int LGCommonTextContext102320 = 859959439;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360278-Context-1024-2-0
        /// 翡翠戒指
        /// </summary>
        public const int LGCommonTextContext102420 = 600412529;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360279-Context-1025-2-0
        /// 雷霆大剑
        /// </summary>
        public const int LGCommonTextContext102520 = 905588327;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360280-Context-1026-2-0
        /// 冰霜匕首
        /// </summary>
        public const int LGCommonTextContext102620 = 1195681534;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360281-Context-1027-2-0
        /// 风行者火枪
        /// </summary>
        public const int LGCommonTextContext102720 = 892263020;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360282-Context-1028-2-0
        /// 元素法杖
        /// </summary>
        public const int LGCommonTextContext102820 = 1407375570;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360283-Context-1029-2-0
        /// 星辰魔导书
        /// </summary>
        public const int LGCommonTextContext102920 = 151155524;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360284-Context-1030-2-0
        /// 板甲外衣
        /// </summary>
        public const int LGCommonTextContext103020 = 39367901;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360285-Context-1031-2-0
        /// 蓝宝石戒指
        /// </summary>
        public const int LGCommonTextContext103120 = 1496242715;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360286-Context-1032-2-0
        /// 工匠大剑
        /// </summary>
        public const int LGCommonTextContext103220 = 1487280185;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360287-Context-1033-2-0
        /// 工匠匕首
        /// </summary>
        public const int LGCommonTextContext103320 = 75847419;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360288-Context-1034-2-0
        /// 工匠火枪
        /// </summary>
        public const int LGCommonTextContext103420 = 1012237877;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360289-Context-1035-2-0
        /// 工匠枫木法杖
        /// </summary>
        public const int LGCommonTextContext103520 = 1011245259;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360290-Context-1036-2-0
        /// 工匠魔导书
        /// </summary>
        public const int LGCommonTextContext103620 = 1343796328;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360291-Context-1037-2-0
        /// 细布外衣
        /// </summary>
        public const int LGCommonTextContext103720 = 1972108054;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360292-Context-1038-2-0
        /// 黄铜戒指
        /// </summary>
        public const int LGCommonTextContext103820 = 1415748884;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360293-Context-1039-2-0
        /// 锯齿大剑
        /// </summary>
        public const int LGCommonTextContext103920 = 528211126;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360294-Context-1040-2-0
        /// 毒牙匕首
        /// </summary>
        public const int LGCommonTextContext104020 = 2100149325;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360295-Context-1041-2-0
        /// 强化火枪
        /// </summary>
        public const int LGCommonTextContext104120 = 1735145571;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360296-Context-1042-2-0
        /// 野藤法杖
        /// </summary>
        public const int LGCommonTextContext104220 = 2079007185;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360297-Context-1043-2-0
        /// 低语魔导书
        /// </summary>
        public const int LGCommonTextContext104320 = 1477958251;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360298-Context-1044-2-0
        /// 厚亚麻外衣
        /// </summary>
        public const int LGCommonTextContext104420 = 536854813;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360299-Context-1045-2-0
        /// 青铜雕花戒指
        /// </summary>
        public const int LGCommonTextContext104520 = 1915638091;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360300-Context-1046-2-0
        /// 蓝钢大剑
        /// </summary>
        public const int LGCommonTextContext104620 = 1370311393;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360301-Context-1047-2-0
        /// 寒冰匕首
        /// </summary>
        public const int LGCommonTextContext104720 = 1718955323;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360302-Context-1048-2-0
        /// 迅捷火枪
        /// </summary>
        public const int LGCommonTextContext104820 = 609061913;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360303-Context-1049-2-0
        /// 烈焰法杖
        /// </summary>
        public const int LGCommonTextContext104920 = 1009417135;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360304-Context-1050-2-0
        /// 光辉魔导书
        /// </summary>
        public const int LGCommonTextContext105020 = 1902400326;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360305-Context-1051-2-0
        /// 合金外衣
        /// </summary>
        public const int LGCommonTextContext105120 = 981761616;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360306-Context-1052-2-0
        /// 水银戒指
        /// </summary>
        public const int LGCommonTextContext105220 = 1979293014;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360307-Context-1053-2-0
        /// 狂狮大剑
        /// </summary>
        public const int LGCommonTextContext105320 = 1370739476;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360308-Context-1054-2-0
        /// 猛虎匕首
        /// </summary>
        public const int LGCommonTextContext105420 = 1311724174;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360309-Context-1055-2-0
        /// 掠食者火枪
        /// </summary>
        public const int LGCommonTextContext105520 = 1493406328;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360310-Context-1056-2-0
        /// 野性法杖
        /// </summary>
        public const int LGCommonTextContext105620 = 80179035;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360311-Context-1057-2-0
        /// 自然之语魔导书
        /// </summary>
        public const int LGCommonTextContext105720 = 1215668789;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360312-Context-1058-2-0
        /// 符文布外衣
        /// </summary>
        public const int LGCommonTextContext105820 = 1384667203;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360313-Context-1059-2-0
        /// 祖母绿戒指
        /// </summary>
        public const int LGCommonTextContext105920 = 706505017;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360314-Context-1060-2-0
        /// 风暴大剑
        /// </summary>
        public const int LGCommonTextContext106020 = 896677134;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360315-Context-1061-2-0
        /// 闪电匕首
        /// </summary>
        public const int LGCommonTextContext106120 = 327172224;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360316-Context-1062-2-0
        /// 破空火枪
        /// </summary>
        public const int LGCommonTextContext106220 = 1559291982;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360317-Context-1063-2-0
        /// 雷霆法杖
        /// </summary>
        public const int LGCommonTextContext106320 = 552912244;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360318-Context-1064-2-0
        /// 苍穹魔导书
        /// </summary>
        public const int LGCommonTextContext106420 = 785768494;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360319-Context-1065-2-0
        /// 泰坦外衣
        /// </summary>
        public const int LGCommonTextContext106520 = 1992726816;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360320-Context-1066-2-0
        /// 钻石戒指
        /// </summary>
        public const int LGCommonTextContext106620 = 1393395925;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360321-Context-1067-2-0
        /// 炼狱大剑
        /// </summary>
        public const int LGCommonTextContext106720 = 609906103;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360322-Context-1068-2-0
        /// 炼狱匕首
        /// </summary>
        public const int LGCommonTextContext106820 = 754226973;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360323-Context-1069-2-0
        /// 炼狱火枪
        /// </summary>
        public const int LGCommonTextContext106920 = 811304523;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360324-Context-1070-2-0
        /// 炼狱法杖
        /// </summary>
        public const int LGCommonTextContext107020 = 1556459634;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360325-Context-1071-2-0
        /// 炼狱魔导书
        /// </summary>
        public const int LGCommonTextContext107120 = 1098126468;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360326-Context-1072-2-0
        /// 炼狱外衣
        /// </summary>
        public const int LGCommonTextContext107220 = 563099322;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360327-Context-1073-2-0
        /// 炼狱戒指
        /// </summary>
        public const int LGCommonTextContext107320 = 1029647056;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360328-Context-1074-2-0
        /// 陨铁大剑
        /// </summary>
        public const int LGCommonTextContext107420 = 1418880210;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360329-Context-1075-2-0
        /// 陨铁匕首
        /// </summary>
        public const int LGCommonTextContext107520 = 835173092;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360330-Context-1076-2-0
        /// 陨铁火枪
        /// </summary>
        public const int LGCommonTextContext107620 = 771673819;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360331-Context-1077-2-0
        /// 陨铁法杖
        /// </summary>
        public const int LGCommonTextContext107720 = 879491709;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360332-Context-1078-2-0
        /// 陨铁魔导书
        /// </summary>
        public const int LGCommonTextContext107820 = 718835403;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360333-Context-1079-2-0
        /// 陨铁外衣
        /// </summary>
        public const int LGCommonTextContext107920 = 1509662793;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360334-Context-1080-2-0
        /// 陨铁戒指
        /// </summary>
        public const int LGCommonTextContext108020 = 93399562;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360335-Context-1081-2-0
        /// 秘银大剑
        /// </summary>
        public const int LGCommonTextContext108120 = 753882740;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360336-Context-1082-2-0
        /// 秘银匕首
        /// </summary>
        public const int LGCommonTextContext108220 = 1916971754;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360337-Context-1083-2-0
        /// 秘银火枪
        /// </summary>
        public const int LGCommonTextContext108320 = 2002305672;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360338-Context-1084-2-0
        /// 秘银法杖
        /// </summary>
        public const int LGCommonTextContext108420 = 1533810898;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360339-Context-1085-2-0
        /// 秘银魔导书
        /// </summary>
        public const int LGCommonTextContext108520 = 278319964;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360340-Context-1086-2-0
        /// 秘银外衣
        /// </summary>
        public const int LGCommonTextContext108620 = 585705241;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360341-Context-1087-2-0
        /// 秘银戒指
        /// </summary>
        public const int LGCommonTextContext108720 = 223226115;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360342-Context-1088-2-0
        /// 寒渊大剑
        /// </summary>
        public const int LGCommonTextContext108820 = 274022985;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360343-Context-1089-2-0
        /// 寒渊匕首
        /// </summary>
        public const int LGCommonTextContext108920 = 216175455;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360344-Context-1090-2-0
        /// 寒渊火枪
        /// </summary>
        public const int LGCommonTextContext109020 = 186981086;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360345-Context-1091-2-0
        /// 寒渊法杖
        /// </summary>
        public const int LGCommonTextContext109120 = 265990040;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360346-Context-1092-2-0
        /// 寒渊魔导书
        /// </summary>
        public const int LGCommonTextContext109220 = 648838438;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360347-Context-1093-2-0
        /// 寒渊外衣
        /// </summary>
        public const int LGCommonTextContext109320 = 2128315236;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360348-Context-1094-2-0
        /// 寒渊戒指
        /// </summary>
        public const int LGCommonTextContext109420 = 1875981894;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360349-Context-1095-2-0
        /// 订单任务/挂机/探索/地图/招募
        /// </summary>
        public const int LGCommonTextContext109520 = 1969111712;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360350-Context-1096-2-0
        /// 村庄可驻扎6人
        /// </summary>
        public const int LGCommonTextContext109620 = 1993050435;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360351-Context-1097-2-0
        /// 英雄可升12级
        /// </summary>
        public const int LGCommonTextContext109720 = 811425213;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360352-Context-1098-2-0
        /// 税率提升至21%
        /// </summary>
        public const int LGCommonTextContext109820 = 135623747;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360353-Context-1099-2-0
        /// 村庄可驻扎7人
        /// </summary>
        public const int LGCommonTextContext109920 = 100406281;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360354-Context-1100-2-0
        /// 英雄可升15级
        /// </summary>
        public const int LGCommonTextContext110020 = 922988767;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360355-Context-1101-2-0
        /// 税率提升至22%
        /// </summary>
        public const int LGCommonTextContext110120 = 1942631961;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360356-Context-1102-2-0
        /// 村庄可驻扎9人
        /// </summary>
        public const int LGCommonTextContext110220 = 1002433887;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360357-Context-1103-2-0
        /// 英雄可升18级
        /// </summary>
        public const int LGCommonTextContext110320 = 395611253;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360358-Context-1104-2-0
        /// 税率提升至23%
        /// </summary>
        public const int LGCommonTextContext110420 = 1536825959;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360359-Context-1105-2-0
        /// 村庄可驻扎10人
        /// </summary>
        public const int LGCommonTextContext110520 = 1982445145;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360360-Context-1106-2-0
        /// 英雄可升22级
        /// </summary>
        public const int LGCommonTextContext110620 = 674354644;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360361-Context-1107-2-0
        /// 税率提升至24%
        /// </summary>
        public const int LGCommonTextContext110720 = 1521724574;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360362-Context-1108-2-0
        /// 村庄可驻扎11人
        /// </summary>
        public const int LGCommonTextContext110820 = 774257348;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360363-Context-1109-2-0
        /// 英雄可升25级
        /// </summary>
        public const int LGCommonTextContext110920 = 351992842;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360364-Context-1110-2-0
        /// 税率提升至25%
        /// </summary>
        public const int LGCommonTextContext111020 = 1924620215;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360365-Context-1111-2-0
        /// 村庄可驻扎12人
        /// </summary>
        public const int LGCommonTextContext111120 = 2136502297;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360366-Context-1112-2-0
        /// 英雄可升28级
        /// </summary>
        public const int LGCommonTextContext111220 = 502504911;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360367-Context-1113-2-0
        /// 税率提升至26%
        /// </summary>
        public const int LGCommonTextContext111320 = 349961757;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360368-Context-1114-2-0
        /// 村庄可驻扎13人
        /// </summary>
        public const int LGCommonTextContext111420 = 1730320615;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360369-Context-1115-2-0
        /// 英雄可升32级
        /// </summary>
        public const int LGCommonTextContext111520 = 884585889;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360370-Context-1116-2-0
        /// 税率提升至27%
        /// </summary>
        public const int LGCommonTextContext111620 = 1706123610;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360371-Context-1117-2-0
        /// 村庄可驻扎14人
        /// </summary>
        public const int LGCommonTextContext111720 = 1089424604;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360372-Context-1118-2-0
        /// 英雄可升35级
        /// </summary>
        public const int LGCommonTextContext111820 = 512432426;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360373-Context-1119-2-0
        /// 税率提升至28%
        /// </summary>
        public const int LGCommonTextContext111920 = 306101112;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360374-Context-1120-2-0
        /// 村庄可驻扎15人
        /// </summary>
        public const int LGCommonTextContext112020 = 375141267;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360375-Context-1121-2-0
        /// 英雄可升38级
        /// </summary>
        public const int LGCommonTextContext112120 = 1500030357;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360376-Context-1122-2-0
        /// 税率提升至29%
        /// </summary>
        public const int LGCommonTextContext112220 = 738924947;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360378-Context-1124-2-0
        /// 英雄可升42级
        /// </summary>
        public const int LGCommonTextContext112420 = 212078699;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360379-Context-1125-2-0
        /// 税率提升至30%
        /// </summary>
        public const int LGCommonTextContext112520 = 1077154549;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360381-Context-1127-2-0
        /// 英雄可升45级
        /// </summary>
        public const int LGCommonTextContext112720 = 2088842322;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360382-Context-1128-2-0
        /// 税率提升至31%
        /// </summary>
        public const int LGCommonTextContext112820 = 1906954520;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360384-Context-1130-2-0
        /// 英雄可升48级
        /// </summary>
        public const int LGCommonTextContext113020 = 2037207491;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360385-Context-1131-2-0
        /// 税率提升至32%
        /// </summary>
        public const int LGCommonTextContext113120 = 964112573;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360387-Context-1133-2-0
        /// 英雄可升52级
        /// </summary>
        public const int LGCommonTextContext113320 = 455013953;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360388-Context-1134-2-0
        /// 税率提升至33%
        /// </summary>
        public const int LGCommonTextContext113420 = 2059046371;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360390-Context-1136-2-0
        /// 英雄可升55级
        /// </summary>
        public const int LGCommonTextContext113620 = 1416725034;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360391-Context-1137-2-0
        /// 税率提升至34%
        /// </summary>
        public const int LGCommonTextContext113720 = 576520068;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360393-Context-1139-2-0
        /// 英雄可升58级
        /// </summary>
        public const int LGCommonTextContext113920 = 1387075120;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360394-Context-1140-2-0
        /// 税率提升至35%
        /// </summary>
        public const int LGCommonTextContext114020 = 1879500815;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360396-Context-1142-2-0
        /// 英雄可升60级
        /// </summary>
        public const int LGCommonTextContext114220 = 13093087;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360397-Context-1143-2-0
        /// 税率提升至36%
        /// </summary>
        public const int LGCommonTextContext114320 = 1581252797;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360444-Context-1190-2-0
        /// 税率提升至58%
        /// </summary>
        public const int LGCommonTextContext119020 = 750827250;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370001-Context-1191-2-0
        /// 5.半山营地
        /// </summary>
        public const int LGCommonTextContext119120 = 1837634809;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370002-Context-1192-2-0
        /// 6.断桥
        /// </summary>
        public const int LGCommonTextContext119220 = 1185860079;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370003-Context-1193-2-0
        /// 7.兽群巢穴
        /// </summary>
        public const int LGCommonTextContext119320 = 1999611917;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370004-Context-1194-2-0
        /// 8.蛛网密林
        /// </summary>
        public const int LGCommonTextContext119420 = 2088722991;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370005-Context-1195-2-0
        /// 9.豺狼人哨站
        /// </summary>
        public const int LGCommonTextContext119520 = 1042539609;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370006-Context-1196-2-0
        /// 10.山腰废墟
        /// </summary>
        public const int LGCommonTextContext119620 = 1731819991;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370007-Context-1197-2-0
        /// 11.风暴山径
        /// </summary>
        public const int LGCommonTextContext119720 = 1886543365;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370008-Context-1198-2-0
        /// 12.山顶集结地
        /// </summary>
        public const int LGCommonTextContext119820 = 113355975;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370012-Context-1202-2-0
        /// 不屈意志
        /// </summary>
        public const int LGCommonTextContext120220 = 1943377152;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370013-Context-1203-2-0
        /// 嗜血之力
        /// </summary>
        public const int LGCommonTextContext120320 = 248060282;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370018-Context-1208-2-0
        /// 枯甲之击
        /// </summary>
        public const int LGCommonTextContext120820 = 1624315680;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370019-Context-1209-2-0
        /// 枯甲守护
        /// </summary>
        public const int LGCommonTextContext120920 = 1498199526;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370022-Context-1212-2-0
        /// 迅刃迭击
        /// </summary>
        public const int LGCommonTextContext121220 = 1997849252;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370023-Context-1213-2-0
        /// 致命打击
        /// </summary>
        public const int LGCommonTextContext121320 = 1026164774;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370024-Context-1214-2-0
        /// 掠攻暗刺
        /// </summary>
        public const int LGCommonTextContext121420 = 1062947532;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370025-Context-1215-2-0
        /// 追窃绝杀
        /// </summary>
        public const int LGCommonTextContext121520 = 336664874;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370027-Context-1217-2-0
        /// 绝命收割
        /// </summary>
        public const int LGCommonTextContext121720 = 889592534;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370028-Context-1218-2-0
        /// 盛血裁决
        /// </summary>
        public const int LGCommonTextContext121820 = 726556132;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370030-Context-1220-2-0
        /// 追猎连斩
        /// </summary>
        public const int LGCommonTextContext122020 = 1549825352;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370031-Context-1221-2-0
        /// 穷寇猛击
        /// </summary>
        public const int LGCommonTextContext122120 = 1207618126;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370034-Context-1224-2-0
        /// 裂血狂击
        /// </summary>
        public const int LGCommonTextContext122420 = 801140496;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370035-Context-1225-2-0
        /// 弱点识破
        /// </summary>
        public const int LGCommonTextContext122520 = 1492722806;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370036-Context-1226-2-0
        /// 锐矢连射
        /// </summary>
        public const int LGCommonTextContext122620 = 896305160;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370037-Context-1227-2-0
        /// 锐击增伤
        /// </summary>
        public const int LGCommonTextContext122720 = 792276922;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370039-Context-1229-2-0
        /// 致命一击
        /// </summary>
        public const int LGCommonTextContext122920 = 1705058734;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370040-Context-1230-2-0
        /// 摧坚破甲
        /// </summary>
        public const int LGCommonTextContext123020 = 677699652;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370042-Context-1232-2-0
        /// 追痕爆击
        /// </summary>
        public const int LGCommonTextContext123220 = 1690783996;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370043-Context-1233-2-0
        /// 猎踪标记
        /// </summary>
        public const int LGCommonTextContext123320 = 1819410670;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370045-Context-1235-2-0
        /// 灼魂之焰
        /// </summary>
        public const int LGCommonTextContext123520 = 344561474;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370046-Context-1236-2-0
        /// 焚身痛击
        /// </summary>
        public const int LGCommonTextContext123620 = 752887452;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370054-Context-1244-2-0
        /// 净毒破法
        /// </summary>
        public const int LGCommonTextContext124420 = 1834703368;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370055-Context-1245-2-0
        /// 淬毒咒击
        /// </summary>
        public const int LGCommonTextContext124520 = 2121442070;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370057-Context-1247-2-0
        /// 残血圣疗
        /// </summary>
        public const int LGCommonTextContext124720 = 77994298;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370058-Context-1248-2-0
        /// 圣恩赐力
        /// </summary>
        public const int LGCommonTextContext124820 = 591332856;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370060-Context-1250-2-0
        /// 圣佑回生
        /// </summary>
        public const int LGCommonTextContext125020 = 1409380356;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370061-Context-1251-2-0
        /// 圣谕同沐
        /// </summary>
        public const int LGCommonTextContext125120 = 1075043546;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370066-Context-1256-2-0
        /// 圣光庇盾
        /// </summary>
        public const int LGCommonTextContext125620 = 2110483364;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370067-Context-1257-2-0
        /// 振奋之力
        /// </summary>
        public const int LGCommonTextContext125720 = 2001081750;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370069-Context-1259-2-0
        /// 铁壁怒击
        /// </summary>
        public const int LGCommonTextContext125920 = 963627546;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370070-Context-1260-2-0
        /// 盾御固甲
        /// </summary>
        public const int LGCommonTextContext126020 = 699577008;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370072-Context-1262-2-0
        /// 凝霜冰封
        /// </summary>
        public const int LGCommonTextContext126220 = 1655054192;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370073-Context-1263-2-0
        /// 冰锢生息
        /// </summary>
        public const int LGCommonTextContext126320 = 1372735026;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370075-Context-1265-2-0
        /// 残猎绝杀
        /// </summary>
        public const int LGCommonTextContext126520 = 698454534;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370076-Context-1266-2-0
        /// 众志猎心
        /// </summary>
        public const int LGCommonTextContext126620 = 1521189288;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370078-Context-1268-2-0
        /// 圣佑坚壁
        /// </summary>
        public const int LGCommonTextContext126820 = 1226922736;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370079-Context-1269-2-0
        /// 神恩再临
        /// </summary>
        public const int LGCommonTextContext126920 = 29163358;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370081-Context-1271-2-0
        /// 追猎强袭
        /// </summary>
        public const int LGCommonTextContext127120 = 252618250;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370082-Context-1272-2-0
        /// 破血猎袭
        /// </summary>
        public const int LGCommonTextContext127220 = 564648228;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370084-Context-1274-2-0
        /// 圣脉生机
        /// </summary>
        public const int LGCommonTextContext127420 = 1902615572;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370085-Context-1275-2-0
        /// 生机慑敌
        /// </summary>
        public const int LGCommonTextContext127520 = 1451921482;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370087-Context-1277-2-0
        /// 撼地重击
        /// </summary>
        public const int LGCommonTextContext127720 = 1085702742;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370088-Context-1278-2-0
        /// 不灭战魂
        /// </summary>
        public const int LGCommonTextContext127820 = 1851116292;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370090-Context-1280-2-0
        /// 残影猎杀
        /// </summary>
        public const int LGCommonTextContext128020 = 2031750768;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370091-Context-1281-2-0
        /// 伺机爆击
        /// </summary>
        public const int LGCommonTextContext128120 = 325754326;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370093-Context-1283-2-0
        /// 绝愈重咒
        /// </summary>
        public const int LGCommonTextContext128320 = 882670762;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370094-Context-1284-2-0
        /// 禁愈结界
        /// </summary>
        public const int LGCommonTextContext128420 = 1409091376;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370096-Context-1286-2-0
        /// 炽焰凰击
        /// </summary>
        public const int LGCommonTextContext128620 = 1152328048;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370097-Context-1287-2-0
        /// 炽火瞬燎
        /// </summary>
        public const int LGCommonTextContext128720 = 1724518306;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370099-Context-1289-2-0
        /// 汲取之箭
        /// </summary>
        public const int LGCommonTextContext128920 = 711149110;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370100-Context-1290-2-0
        /// 固甲锐攻
        /// </summary>
        public const int LGCommonTextContext129020 = 72656315;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370102-Context-1292-2-0
        /// 亡灵渡生
        /// </summary>
        public const int LGCommonTextContext129220 = 1879870439;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370103-Context-1293-2-0
        /// 幽魂战赋
        /// </summary>
        public const int LGCommonTextContext129320 = 1911856933;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370105-Context-1295-2-0
        /// 三仙聚灵
        /// </summary>
        public const int LGCommonTextContext129520 = 848903453;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370106-Context-1296-2-0
        /// 聚灵焚衣
        /// </summary>
        public const int LGCommonTextContext129620 = 636645359;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370108-Context-1298-2-0
        /// 三仙聚灵-土
        /// </summary>
        public const int LGCommonTextContext129820 = 511505355;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370109-Context-1299-2-0
        /// 三仙聚灵-风
        /// </summary>
        public const int LGCommonTextContext129920 = 943442821;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370110-Context-1300-2-0
        /// 三仙聚灵-火
        /// </summary>
        public const int LGCommonTextContext130020 = 811042434;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370111-Context-1301-2-0
        /// 猎魔连斩
        /// </summary>
        public const int LGCommonTextContext130120 = 979590684;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370112-Context-1302-2-0
        /// 灼刃噬魂
        /// </summary>
        public const int LGCommonTextContext130220 = 966373318;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370114-Context-1304-2-0
        /// 影刃淬毒
        /// </summary>
        public const int LGCommonTextContext130420 = 418540450;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370115-Context-1305-2-0
        /// 影毒暗侵
        /// </summary>
        public const int LGCommonTextContext130520 = 1759743772;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370117-Context-1307-2-0
        /// 群星坠落
        /// </summary>
        public const int LGCommonTextContext130720 = 1024296556;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370118-Context-1308-2-0
        /// 灼热之箭
        /// </summary>
        public const int LGCommonTextContext130820 = 260486130;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370120-Context-1310-2-0
        /// 暗灵愈潮
        /// </summary>
        public const int LGCommonTextContext131020 = 959479602;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370121-Context-1311-2-0
        /// 巫毒附着
        /// </summary>
        public const int LGCommonTextContext131120 = 486407260;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370123-Context-1313-2-0
        /// 旋风斩击
        /// </summary>
        public const int LGCommonTextContext131320 = 1299453740;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370124-Context-1314-2-0
        /// 地狱战歌
        /// </summary>
        public const int LGCommonTextContext131420 = 1630265618;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370126-Context-1316-2-0
        /// 霜冻新星
        /// </summary>
        public const int LGCommonTextContext131620 = 1907411694;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370127-Context-1317-2-0
        /// 寒霜护甲
        /// </summary>
        public const int LGCommonTextContext131720 = 1778448540;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370129-Context-1319-2-0
        /// 圣光预言
        /// </summary>
        public const int LGCommonTextContext131920 = 2125486380;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370130-Context-1320-2-0
        /// 预见之力
        /// </summary>
        public const int LGCommonTextContext132020 = 633841090;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370132-Context-1322-2-0
        /// 致命刺击
        /// </summary>
        public const int LGCommonTextContext132220 = 308020054;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370133-Context-1323-2-0
        /// 法术屏障
        /// </summary>
        public const int LGCommonTextContext132320 = 1335468860;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370135-Context-1325-2-0
        /// 虚空斥力
        /// </summary>
        public const int LGCommonTextContext132520 = 1286603548;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370136-Context-1326-2-0
        /// 熵能共鸣
        /// </summary>
        public const int LGCommonTextContext132620 = 1133983086;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370138-Context-1328-2-0
        /// 圣佑恩赐
        /// </summary>
        public const int LGCommonTextContext132820 = 106689954;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370139-Context-1329-2-0
        /// 圣光永驻
        /// </summary>
        public const int LGCommonTextContext132920 = 1302185884;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370141-Context-1331-2-0
        /// 致命穿刺
        /// </summary>
        public const int LGCommonTextContext133120 = 1215664868;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370142-Context-1332-2-0
        /// 尖刺甲壳
        /// </summary>
        public const int LGCommonTextContext133220 = 997669262;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370144-Context-1334-2-0
        /// 灾厄毒液
        /// </summary>
        public const int LGCommonTextContext133420 = 1594269466;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370145-Context-1335-2-0
        /// 剧毒摧残
        /// </summary>
        public const int LGCommonTextContext133520 = 718920404;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370147-Context-1337-2-0
        /// 蓄力毒击
        /// </summary>
        public const int LGCommonTextContext133720 = 1537296836;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370148-Context-1338-2-0
        /// 凋零积蓄
        /// </summary>
        public const int LGCommonTextContext133820 = 776889754;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370150-Context-1340-2-0
        /// 影刃收割
        /// </summary>
        public const int LGCommonTextContext134020 = 148765410;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370151-Context-1341-2-0
        /// 致命追猎
        /// </summary>
        public const int LGCommonTextContext134120 = 1660030940;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370153-Context-1343-2-0
        /// 裂魂连击
        /// </summary>
        public const int LGCommonTextContext134320 = 272870636;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370154-Context-1344-2-0
        /// 血怒回复
        /// </summary>
        public const int LGCommonTextContext134420 = 1611289490;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370156-Context-1346-2-0
        /// 嗜血狂击
        /// </summary>
        public const int LGCommonTextContext134620 = 1941158702;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370157-Context-1347-2-0
        /// 御盾凝聚
        /// </summary>
        public const int LGCommonTextContext134720 = 174061228;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370159-Context-1349-2-0
        /// 邪能烈焰
        /// </summary>
        public const int LGCommonTextContext134920 = 787807788;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370160-Context-1350-2-0
        /// 灼热连击
        /// </summary>
        public const int LGCommonTextContext135020 = 809974034;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370162-Context-1352-2-0
        /// 寒冰风暴
        /// </summary>
        public const int LGCommonTextContext135220 = 564017206;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370163-Context-1353-2-0
        /// 冰霜迟滞
        /// </summary>
        public const int LGCommonTextContext135320 = 384658684;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370165-Context-1355-2-0
        /// 圣光治愈
        /// </summary>
        public const int LGCommonTextContext135520 = 171243436;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370166-Context-1356-2-0
        /// 圣光庇护
        /// </summary>
        public const int LGCommonTextContext135620 = 1942902830;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370168-Context-1358-2-0
        /// 神圣新星
        /// </summary>
        public const int LGCommonTextContext135820 = 1563138626;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370169-Context-1359-2-0
        /// 圣光祝福
        /// </summary>
        public const int LGCommonTextContext135920 = 504896508;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370171-Context-1361-2-0
        /// 毒箭突袭
        /// </summary>
        public const int LGCommonTextContext136120 = 388313308;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370172-Context-1362-2-0
        /// 淬毒追击
        /// </summary>
        public const int LGCommonTextContext136220 = 1546864694;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370174-Context-1364-2-0
        /// 炎火枪击
        /// </summary>
        public const int LGCommonTextContext136420 = 279310450;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370175-Context-1365-2-0
        /// 灼热追击
        /// </summary>
        public const int LGCommonTextContext136520 = 2046774044;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370177-Context-1367-2-0
        /// 暗影突袭
        /// </summary>
        public const int LGCommonTextContext136720 = 2097451372;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370178-Context-1368-2-0
        /// 暗影蓄势
        /// </summary>
        public const int LGCommonTextContext136820 = 722663010;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370180-Context-1370-2-0
        /// 致命猎杀
        /// </summary>
        public const int LGCommonTextContext137020 = 2018851162;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370181-Context-1371-2-0
        /// 处刑时刻
        /// </summary>
        public const int LGCommonTextContext137120 = 1769020212;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370184-Context-1374-2-0
        /// 刀光掠影
        /// </summary>
        public const int LGCommonTextContext137420 = 1527909914;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370185-Context-1375-2-0
        /// 狂轰滥炸
        /// </summary>
        public const int LGCommonTextContext137520 = 1971324820;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370186-Context-1376-2-0
        /// 圣光弹
        /// </summary>
        public const int LGCommonTextContext137620 = 862017110;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370187-Context-1377-2-0
        /// 巨浪奔袭
        /// </summary>
        public const int LGCommonTextContext137720 = 1508019188;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370188-Context-1378-2-0
        /// 陨石雨
        /// </summary>
        public const int LGCommonTextContext137820 = 936983834;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370189-Context-1379-2-0
        /// 剧毒蛛网
        /// </summary>
        public const int LGCommonTextContext137920 = 816113028;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370190-Context-1380-2-0
        /// 枪林弹雨
        /// </summary>
        public const int LGCommonTextContext138020 = 1499898434;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370191-Context-1381-2-0
        /// 地狱吼叫
        /// </summary>
        public const int LGCommonTextContext138120 = 1709405996;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370192-Context-1382-2-0
        /// 猎爪怒劈
        /// </summary>
        public const int LGCommonTextContext138220 = 1591726934;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370193-Context-1383-2-0
        /// 幽冥魂击
        /// </summary>
        public const int LGCommonTextContext138320 = 81622492;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370194-Context-1384-2-0
        /// 虚空打击
        /// </summary>
        public const int LGCommonTextContext138420 = 1637345810;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370195-Context-1385-2-0
        /// 怒拳连击
        /// </summary>
        public const int LGCommonTextContext138520 = 249367644;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370196-Context-1386-2-0
        /// 高压水柱
        /// </summary>
        public const int LGCommonTextContext138620 = 426989966;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370197-Context-1387-2-0
        /// 致命之歌
        /// </summary>
        public const int LGCommonTextContext138720 = 1573734812;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370198-Context-1388-2-0
        /// 魔石爆裂
        /// </summary>
        public const int LGCommonTextContext138820 = 109491058;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370199-Context-1389-2-0
        /// 烈焰冲锋
        /// </summary>
        public const int LGCommonTextContext138920 = 2692332;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370200-Context-1390-2-0
        /// 魔能激光
        /// </summary>
        public const int LGCommonTextContext139020 = 1191810899;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370201-Context-1391-2-0
        /// 天火降临
        /// </summary>
        public const int LGCommonTextContext139120 = 45378889;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370202-Context-1392-2-0
        /// 邪焰焚烧
        /// </summary>
        public const int LGCommonTextContext139220 = 989232579;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370203-Context-1393-2-0
        /// 荆棘藤曼
        /// </summary>
        public const int LGCommonTextContext139320 = 1104705629;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370204-Context-1394-2-0
        /// 爆炎狂怒
        /// </summary>
        public const int LGCommonTextContext139420 = 294192547;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370205-Context-1395-2-0
        /// 电光落雷
        /// </summary>
        public const int LGCommonTextContext139520 = 1141142361;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370206-Context-1396-2-0
        /// 寒霜冰击
        /// </summary>
        public const int LGCommonTextContext139620 = 1788027619;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370207-Context-1397-2-0
        /// 魔能锁链
        /// </summary>
        public const int LGCommonTextContext139720 = 2012696613;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370208-Context-1398-2-0
        /// 烈焰陨落
        /// </summary>
        public const int LGCommonTextContext139820 = 208088259;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370209-Context-1399-2-0
        /// 魔能炮击
        /// </summary>
        public const int LGCommonTextContext139920 = 1232817481;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370210-Context-1400-2-0
        /// 海盗巨炮
        /// </summary>
        public const int LGCommonTextContext140020 = 110740368;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370211-Context-1401-2-0
        /// 逐风电击
        /// </summary>
        public const int LGCommonTextContext140120 = 1985014738;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370212-Context-1402-2-0
        /// 缠丝缚魂
        /// </summary>
        public const int LGCommonTextContext140220 = 13476624;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370213-Context-1403-2-0
        /// 灵魂汲取
        /// </summary>
        public const int LGCommonTextContext140320 = 436443686;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370214-Context-1404-2-0
        /// 虚空落石
        /// </summary>
        public const int LGCommonTextContext140420 = 1942965312;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370215-Context-1405-2-0
        /// 攻击提升
        /// </summary>
        public const int LGCommonTextContext140520 = 452558362;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370216-Context-1406-2-0
        /// 护甲提升
        /// </summary>
        public const int LGCommonTextContext140620 = 1521844848;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370217-Context-1407-2-0
        /// 恢复降低
        /// </summary>
        public const int LGCommonTextContext140720 = 2112083494;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370218-Context-1408-2-0
        /// 嘲讽率提升
        /// </summary>
        public const int LGCommonTextContext140820 = 1417071168;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370219-Context-1409-2-0
        /// 速度降低
        /// </summary>
        public const int LGCommonTextContext140920 = 231412514;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370220-Context-1410-2-0
        /// 闪避值提升
        /// </summary>
        public const int LGCommonTextContext141020 = 505606900;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370221-Context-1411-2-0
        /// 暴击率提升
        /// </summary>
        public const int LGCommonTextContext141120 = 768456886;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370222-Context-1412-2-0
        /// 爆伤提升
        /// </summary>
        public const int LGCommonTextContext141220 = 1348625812;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370224-Context-1414-2-0
        /// 反击率提升
        /// </summary>
        public const int LGCommonTextContext141420 = 594699444;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370225-Context-1415-2-0
        /// 吸血提升
        /// </summary>
        public const int LGCommonTextContext141520 = 1040394398;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370226-Context-1416-2-0
        /// 伤害提升
        /// </summary>
        public const int LGCommonTextContext141620 = 228371732;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370227-Context-1417-2-0
        /// 伤减提升
        /// </summary>
        public const int LGCommonTextContext141720 = 193003546;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370228-Context-1418-2-0
        /// 灼烧
        /// </summary>
        public const int LGCommonTextContext141820 = 1633499572;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370229-Context-1419-2-0
        /// 坚固
        /// </summary>
        public const int LGCommonTextContext141920 = 14173798;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370230-Context-1420-2-0
        /// 破甲
        /// </summary>
        public const int LGCommonTextContext142020 = 14381112;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370231-Context-1421-2-0
        /// 标记
        /// </summary>
        public const int LGCommonTextContext142120 = 1133904378;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370232-Context-1422-2-0
        /// 会心
        /// </summary>
        public const int LGCommonTextContext142220 = 1643003664;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370233-Context-1423-2-0
        /// 鼓舞
        /// </summary>
        public const int LGCommonTextContext142320 = 924863030;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370234-Context-1424-2-0
        /// 充能
        /// </summary>
        public const int LGCommonTextContext142420 = 421743984;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370235-Context-1425-2-0
        /// 生机
        /// </summary>
        public const int LGCommonTextContext142520 = 1212899258;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370236-Context-1426-2-0
        /// 中毒
        /// </summary>
        public const int LGCommonTextContext142620 = 1166607896;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370237-Context-1427-2-0
        /// 圣印秘钥
        /// </summary>
        public const int LGCommonTextContext142720 = 1413963950;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370238-Context-1428-2-0
        /// 用于圣印之塔的扫荡
        /// </summary>
        public const int LGCommonTextContext142820 = 1058323208;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-360801-Context-1430-2-0
        /// {0}不足，请前往税收获取
        /// </summary>
        public const int LGCommonTextContext143020 = 296759734;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370500-Context-1431-2-0
        /// 英雄招募
        /// </summary>
        public const int LGCommonTextContext143120 = 1204818236;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370505-Context-1436-2-0
        /// 装备打造
        /// </summary>
        public const int LGCommonTextContext143620 = 1995584556;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370510-Context-1441-2-0
        /// 职业比例调整
        /// </summary>
        public const int LGCommonTextContext144120 = 1369908520;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370531-Context-1462-2-0
        /// 圣印强化
        /// </summary>
        public const int LGCommonTextContext146220 = 1339298084;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370532-Context-1463-2-0
        /// 致命矿井
        /// </summary>
        public const int LGCommonTextContext146320 = 484415912;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370533-Context-1464-2-0
        /// 1.矿口营地
        /// </summary>
        public const int LGCommonTextContext146420 = 1398732160;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370535-Context-1466-2-0
        /// 2.旧矿栈道
        /// </summary>
        public const int LGCommonTextContext146620 = 411270236;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370537-Context-1468-2-0
        /// 3.断轨深处
        /// </summary>
        public const int LGCommonTextContext146820 = 471354752;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370539-Context-1470-2-0
        /// 4.碎石矿坑
        /// </summary>
        public const int LGCommonTextContext147020 = 2103680455;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370541-Context-1472-2-0
        /// 5.鼠人巷道
        /// </summary>
        public const int LGCommonTextContext147220 = 570774276;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370543-Context-1474-2-0
        /// 6.毒蛛矿层
        /// </summary>
        public const int LGCommonTextContext147420 = 1774805840;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370545-Context-1476-2-0
        /// 7.鼠人巷道
        /// </summary>
        public const int LGCommonTextContext147620 = 80134700;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370547-Context-1478-2-0
        /// 8.炸药仓库
        /// </summary>
        public const int LGCommonTextContext147820 = 412984752;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370549-Context-1480-2-0
        /// 9.黑铁熔炉
        /// </summary>
        public const int LGCommonTextContext148020 = 1895166761;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370551-Context-1482-2-0
        /// 10.塌方深井
        /// </summary>
        public const int LGCommonTextContext148220 = 1635005384;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370553-Context-1484-2-0
        /// 11.头目矿厅
        /// </summary>
        public const int LGCommonTextContext148420 = 1922291180;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370555-Context-1486-2-0
        /// 12.矿底集结
        /// </summary>
        public const int LGCommonTextContext148620 = 1180347928;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370556-Context-1487-2-0
        /// 月影湖
        /// </summary>
        public const int LGCommonTextContext148720 = 1316485252;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370557-Context-1488-2-0
        /// 1.雾沼入口
        /// </summary>
        public const int LGCommonTextContext148820 = 1437639172;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370559-Context-1490-2-0
        /// 4.荧火浅滩
        /// </summary>
        public const int LGCommonTextContext149020 = 143137947;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370561-Context-1492-2-0
        /// 6.沼泽边哨
        /// </summary>
        public const int LGCommonTextContext149220 = 512637560;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370563-Context-1494-2-0
        /// 8.灰藤岔路
        /// </summary>
        public const int LGCommonTextContext149420 = 841706940;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370565-Context-1496-2-0
        /// 10.雾沼集结
        /// </summary>
        public const int LGCommonTextContext149620 = 1389543528;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370567-Context-1498-2-0
        /// 12.破网滩涂
        /// </summary>
        public const int LGCommonTextContext149820 = 215629412;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370569-Context-1500-2-0
        /// 14.泡沫水洼
        /// </summary>
        public const int LGCommonTextContext150020 = 202005520;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370571-Context-1502-2-0
        /// 16.乱鳞巢穴
        /// </summary>
        public const int LGCommonTextContext150220 = 462266265;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370573-Context-1504-2-0
        /// 18.潮声洞口
        /// </summary>
        public const int LGCommonTextContext150420 = 1573774573;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370575-Context-1506-2-0
        /// 20.鱼人集结
        /// </summary>
        public const int LGCommonTextContext150620 = 1498149321;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370577-Context-1508-2-0
        /// 24.断舟码头
        /// </summary>
        public const int LGCommonTextContext150820 = 2001399781;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370579-Context-1510-2-0
        /// 30.月湖集结
        /// </summary>
        public const int LGCommonTextContext151020 = 1668577158;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370580-Context-1511-2-0
        /// 巨骸裂谷
        /// </summary>
        public const int LGCommonTextContext151120 = 1790392529;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370581-Context-1512-2-0
        /// 4.古木哨点
        /// </summary>
        public const int LGCommonTextContext151220 = 169337269;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370583-Context-1514-2-0
        /// 8.暴龙足迹
        /// </summary>
        public const int LGCommonTextContext151420 = 607792865;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370585-Context-1516-2-0
        /// 12.藤叶暗径
        /// </summary>
        public const int LGCommonTextContext151620 = 693171549;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370587-Context-1518-2-0
        /// 16.沉木营地
        /// </summary>
        public const int LGCommonTextContext151820 = 1095771169;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370589-Context-1520-2-0
        /// 20.雨林集结
        /// </summary>
        public const int LGCommonTextContext152020 = 2036333712;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370591-Context-1522-2-0
        /// 30.巨骨集结
        /// </summary>
        public const int LGCommonTextContext152220 = 2115839821;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370592-Context-1523-2-0
        /// 血色庭院
        /// </summary>
        public const int LGCommonTextContext152320 = 495329973;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370593-Context-1524-2-0
        /// 4.乌鸦栅门
        /// </summary>
        public const int LGCommonTextContext152420 = 2126329401;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370595-Context-1526-2-0
        /// 8.白骨岗哨
        /// </summary>
        public const int LGCommonTextContext152620 = 944193261;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370597-Context-1528-2-0
        /// 12.破旗广场
        /// </summary>
        public const int LGCommonTextContext152820 = 1498637345;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370599-Context-1530-2-0
        /// 16.圣像残庭
        /// </summary>
        public const int LGCommonTextContext153020 = 1567110282;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370601-Context-1532-2-0
        /// 20.庭院集结
        /// </summary>
        public const int LGCommonTextContext153220 = 1977332432;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370603-Context-1534-2-0
        /// 24.猩红钟楼
        /// </summary>
        public const int LGCommonTextContext153420 = 1352786784;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370605-Context-1536-2-0
        /// 28.暗仪回声
        /// </summary>
        public const int LGCommonTextContext153620 = 595417328;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370607-Context-1538-2-0
        /// 30.血色集结
        /// </summary>
        public const int LGCommonTextContext153820 = 1732724288;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370608-Context-1539-2-0
        /// 焚骨矿窟
        /// </summary>
        public const int LGCommonTextContext153920 = 520228420;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370609-Context-1540-2-0
        /// 4.饿狼岩口
        /// </summary>
        public const int LGCommonTextContext154020 = 510963109;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370611-Context-1542-2-0
        /// 8.蛛巢矿窟
        /// </summary>
        public const int LGCommonTextContext154220 = 1313415204;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370613-Context-1544-2-0
        /// 12.塌陷矿区
        /// </summary>
        public const int LGCommonTextContext154420 = 2041605996;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370615-Context-1546-2-0
        /// 16.悬空矿梯
        /// </summary>
        public const int LGCommonTextContext154620 = 1874939212;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370617-Context-1548-2-0
        /// 20.矿窟集结
        /// </summary>
        public const int LGCommonTextContext154820 = 6023380;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370619-Context-1550-2-0
        /// 24.兽骸残坡
        /// </summary>
        public const int LGCommonTextContext155020 = 1886653623;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370621-Context-1552-2-0
        /// 28.焚风长廊
        /// </summary>
        public const int LGCommonTextContext155220 = 950549388;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370623-Context-1554-2-0
        /// 30.矿脊集结
        /// </summary>
        public const int LGCommonTextContext155420 = 1593128980;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370624-Context-1555-2-0
        /// 怒涛海崖
        /// </summary>
        public const int LGCommonTextContext155520 = 2046772912;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370625-Context-1556-2-0
        /// 4.地精哨卡
        /// </summary>
        public const int LGCommonTextContext155620 = 324848076;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370627-Context-1558-2-0
        /// 8.海难营地
        /// </summary>
        public const int LGCommonTextContext155820 = 1486477476;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370629-Context-1560-2-0
        /// 12.断桅船骸
        /// </summary>
        public const int LGCommonTextContext156020 = 240194069;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370631-Context-1562-2-0
        /// 16.珊瑚残礁
        /// </summary>
        public const int LGCommonTextContext156220 = 48706912;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370633-Context-1564-2-0
        /// 20.海窟集结
        /// </summary>
        public const int LGCommonTextContext156420 = 552248016;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370635-Context-1566-2-0
        /// 24.悬藤木桥
        /// </summary>
        public const int LGCommonTextContext156620 = 1733733368;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370637-Context-1568-2-0
        /// 28.不朽墓室
        /// </summary>
        public const int LGCommonTextContext156820 = 1538076808;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370639-Context-1570-2-0
        /// 32.风蚀石林
        /// </summary>
        public const int LGCommonTextContext157020 = 1953063859;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370641-Context-1572-2-0
        /// 36.双刃回廊
        /// </summary>
        public const int LGCommonTextContext157220 = 2047239680;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370643-Context-1574-2-0
        /// 40.风暴集结
        /// </summary>
        public const int LGCommonTextContext157420 = 1407672160;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370645-Context-1576-2-0
        /// 4.鸟妖巢崖
        /// </summary>
        public const int LGCommonTextContext157620 = 1994053424;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370647-Context-1578-2-0
        /// 8.沙暴哨卡
        /// </summary>
        public const int LGCommonTextContext157820 = 759118608;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370649-Context-1580-2-0
        /// 12.兽群围栏
        /// </summary>
        public const int LGCommonTextContext158020 = 1949596461;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370651-Context-1582-2-0
        /// 16.图腾石阵
        /// </summary>
        public const int LGCommonTextContext158220 = 912197164;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370653-Context-1584-2-0
        /// 20.部落集结
        /// </summary>
        public const int LGCommonTextContext158420 = 1825901444;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370655-Context-1586-2-0
        /// 24.兽栅残迹
        /// </summary>
        public const int LGCommonTextContext158620 = 1017395412;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370657-Context-1588-2-0
        /// 28.掩尘遗迹
        /// </summary>
        public const int LGCommonTextContext158820 = 1885349756;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370659-Context-1590-2-0
        /// 32.炙阳石林
        /// </summary>
        public const int LGCommonTextContext159020 = 1608775407;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370661-Context-1592-2-0
        /// 36.弹坑凹地
        /// </summary>
        public const int LGCommonTextContext159220 = 1841413156;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370663-Context-1594-2-0
        /// 40.赤沙集结
        /// </summary>
        public const int LGCommonTextContext159420 = 1005594700;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370665-Context-1596-2-0
        /// 4.冰晶石柱
        /// </summary>
        public const int LGCommonTextContext159620 = 1530366052;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370667-Context-1598-2-0
        /// 8.深谷兽穴
        /// </summary>
        public const int LGCommonTextContext159820 = 1652102796;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370669-Context-1600-2-0
        /// 12.封冻浅湾
        /// </summary>
        public const int LGCommonTextContext160020 = 871066954;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370671-Context-1602-2-0
        /// 16.雾凇哨口
        /// </summary>
        public const int LGCommonTextContext160220 = 57929255;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370673-Context-1604-2-0
        /// 20.冰湖集结
        /// </summary>
        public const int LGCommonTextContext160420 = 1716701895;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370675-Context-1606-2-0
        /// 24.悬索吊桥
        /// </summary>
        public const int LGCommonTextContext160620 = 1716092935;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370677-Context-1608-2-0
        /// 28.冷雾回廊
        /// </summary>
        public const int LGCommonTextContext160820 = 1956402487;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370679-Context-1610-2-0
        /// 32.霜牙石丛
        /// </summary>
        public const int LGCommonTextContext161020 = 568052168;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370681-Context-1612-2-0
        /// 36.霜风长廊
        /// </summary>
        public const int LGCommonTextContext161220 = 1433136799;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370683-Context-1614-2-0
        /// 40.冰霜集结
        /// </summary>
        public const int LGCommonTextContext161420 = 1108030471;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370685-Context-1616-2-0
        /// 4.兽人哨棚
        /// </summary>
        public const int LGCommonTextContext161620 = 1205358215;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370687-Context-1618-2-0
        /// 8.颅骨栅墙
        /// </summary>
        public const int LGCommonTextContext161820 = 2118436447;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370689-Context-1620-2-0
        /// 12.烟熏铁炉
        /// </summary>
        public const int LGCommonTextContext162020 = 938728434;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370691-Context-1622-2-0
        /// 16.囚笼围场
        /// </summary>
        public const int LGCommonTextContext162220 = 1992399867;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370693-Context-1624-2-0
        /// 20.村寨集结
        /// </summary>
        public const int LGCommonTextContext162420 = 1627882891;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370695-Context-1626-2-0
        /// 24.龙牙陡阶
        /// </summary>
        public const int LGCommonTextContext162620 = 1032187411;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370697-Context-1628-2-0
        /// 28.骸骨谷地
        /// </summary>
        public const int LGCommonTextContext162820 = 1882315235;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370699-Context-1630-2-0
        /// 32.哨卫石像
        /// </summary>
        public const int LGCommonTextContext163020 = 142200700;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370701-Context-1632-2-0
        /// 36.残偶废坑
        /// </summary>
        public const int LGCommonTextContext163220 = 1716664760;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370703-Context-1634-2-0
        /// 40.台地集结
        /// </summary>
        public const int LGCommonTextContext163420 = 2128638140;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370705-Context-1636-2-0
        /// 5.崖边货栈
        /// </summary>
        public const int LGCommonTextContext163620 = 820157336;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370707-Context-1638-2-0
        /// 10.崖脚集结
        /// </summary>
        public const int LGCommonTextContext163820 = 812621028;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370709-Context-1640-2-0
        /// 15.龙骨梁桥
        /// </summary>
        public const int LGCommonTextContext164020 = 1409886301;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370713-Context-1644-2-0
        /// 25.腐骨祭坑
        /// </summary>
        public const int LGCommonTextContext164420 = 1053125784;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370715-Context-1646-2-0
        /// 30.龙骨集结
        /// </summary>
        public const int LGCommonTextContext164620 = 1153720132;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370717-Context-1648-2-0
        /// 35.石偶工坊
        /// </summary>
        public const int LGCommonTextContext164820 = 1393526624;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370721-Context-1652-2-0
        /// 45.台地集结
        /// </summary>
        public const int LGCommonTextContext165220 = 2102671468;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370723-Context-1654-2-0
        /// 50.台地集结
        /// </summary>
        public const int LGCommonTextContext165420 = 1670693608;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370904-Context-1835-2-0
        /// 返回
        /// </summary>
        public const int LGCommonTextContext183520 = 100095540;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370905-Context-1836-2-0
        /// 再试一次
        /// </summary>
        public const int LGCommonTextContext183620 = 1341005924;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370906-Context-1837-2-0
        /// 下一步
        /// </summary>
        public const int LGCommonTextContext183720 = 1902861616;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370907-Context-1838-2-0
        /// 一无所获
        /// </summary>
        public const int LGCommonTextContext183820 = 1945155480;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370908-Context-1839-2-0
        /// 点击任意位置返回主城
        /// </summary>
        public const int LGCommonTextContext183920 = 80832332;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370909-Context-1840-2-0
        /// 全体获得
        /// </summary>
        public const int LGCommonTextContext184020 = 985413449;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370910-Context-1841-2-0
        /// 战斗统计
        /// </summary>
        public const int LGCommonTextContext184120 = 1651325152;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370911-Context-1842-2-0
        /// 伤害
        /// </summary>
        public const int LGCommonTextContext184220 = 247573656;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370912-Context-1843-2-0
        /// 承伤
        /// </summary>
        public const int LGCommonTextContext184320 = 2139295180;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370913-Context-1844-2-0
        /// 治疗
        /// </summary>
        public const int LGCommonTextContext184420 = 54142852;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-370916-Context-1847-2-0
        /// 碰到硬茬子了，你得跟雷恩商量一下，再招几个战斗的好手来。
        /// </summary>
        public const int LGCommonTextContext184720 = 75153076;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900001-Context-1848-2-0
        /// 已上阵英雄 {0}/{1}
        /// </summary>
        public const int LGCommonTextContext184820 = 96050084;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900002-Context-1849-2-0
        /// {0}.{1}星
        /// </summary>
        public const int LGCommonTextContext184920 = 921580308;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900003-Context-1850-2-0
        /// 等级:{0}
        /// </summary>
        public const int LGCommonTextContext185020 = 998145055;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900004-Context-1851-2-0
        /// 经验 {0}/{1}
        /// </summary>
        public const int LGCommonTextContext185120 = 1427349027;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900005-Context-1852-2-0
        /// 战力: {0}
        /// </summary>
        public const int LGCommonTextContext185220 = 279791167;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900006-Context-1853-2-0
        /// 未获得
        /// </summary>
        public const int LGCommonTextContext185320 = 1635889027;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900007-Context-1854-2-0
        /// 碎片不足！
        /// </summary>
        public const int LGCommonTextContext185420 = 1343984559;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900008-Context-1855-2-0
        /// 英雄已升至满星
        /// </summary>
        public const int LGCommonTextContext185520 = 1234692283;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900009-Context-1856-2-0
        /// 使用通用碎片（{0}）
        /// </summary>
        public const int LGCommonTextContext185620 = 1826389519;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900011-Context-1858-2-0
        /// 当前星级:{0}星
        /// </summary>
        public const int LGCommonTextContext185820 = 61603842;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900012-Context-1859-2-0
        /// 下一星级:{0}星
        /// </summary>
        public const int LGCommonTextContext185920 = 1494577662;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900016-Context-1863-2-0
        /// {0}级：{1}
        /// </summary>
        public const int LGCommonTextContext186320 = 1120770599;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900017-Context-1864-2-0
        /// {0}    {1}级 → {2}级
        /// </summary>
        public const int LGCommonTextContext186420 = 1979631555;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900018-Context-1865-2-0
        /// 解锁新技能  {0}
        /// </summary>
        public const int LGCommonTextContext186520 = 271177687;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900019-Context-1866-2-0
        /// 攻击: {0}
        /// </summary>
        public const int LGCommonTextContext186620 = 982392707;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900020-Context-1867-2-0
        /// 生命: {0}
        /// </summary>
        public const int LGCommonTextContext186720 = 1189967576;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900021-Context-1868-2-0
        /// 护甲: {0}
        /// </summary>
        public const int LGCommonTextContext186820 = 1968076000;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900022-Context-1869-2-0
        /// 暂未开放
        /// </summary>
        public const int LGCommonTextContext186920 = 100026880;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900024-Context-1871-2-0
        /// 盗贼
        /// </summary>
        public const int LGCommonTextContext187120 = 433643927;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900025-Context-1872-2-0
        /// 猎人
        /// </summary>
        public const int LGCommonTextContext187220 = 1721825787;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900028-Context-1875-2-0
        /// 攻击 {0}      生命 {1}      护甲 {2}
        /// </summary>
        public const int LGCommonTextContext187520 = 650668759;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900029-Context-1876-2-0
        /// 升星效果: 攻击 / 血量 / 护甲 提升   {0}% → &lt;color=#5cce00&gt;{1}%&lt;/color&gt;
        /// </summary>
        public const int LGCommonTextContext187620 = 267722099;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900030-Context-1877-2-0
        /// 集齐{0}个{1}碎片可招募该英雄，招募后碎片可用于提升英雄星级。
        /// </summary>
        public const int LGCommonTextContext187720 = 504772846;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900031-Context-1878-2-0
        /// {0}星预览
        /// </summary>
        public const int LGCommonTextContext187820 = 999092010;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900032-Context-1879-2-0
        /// 合成
        /// </summary>
        public const int LGCommonTextContext187920 = 1216592710;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900033-Context-1880-2-0
        /// 升星
        /// </summary>
        public const int LGCommonTextContext188020 = 3766623;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900034-Context-1881-2-0
        /// 当前装备: {0}
        /// </summary>
        public const int LGCommonTextContext188120 = 563900707;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900035-Context-1882-2-0
        /// 未装备
        /// </summary>
        public const int LGCommonTextContext188220 = 1137813615;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900037-Context-1884-2-0
        /// {0}  {1}级
        /// </summary>
        public const int LGCommonTextContext188420 = 1933248111;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900038-Context-1885-2-0
        /// 可合成
        /// </summary>
        public const int LGCommonTextContext188520 = 928753995;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900039-Context-1886-2-0
        /// 技能升级
        /// </summary>
        public const int LGCommonTextContext188620 = 1118376399;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900040-Context-1887-2-0
        /// 解锁新技能
        /// </summary>
        public const int LGCommonTextContext188720 = 602918572;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900041-Context-1888-2-0
        /// 专属碎片 {0}/{1}
        /// </summary>
        public const int LGCommonTextContext188820 = 877427044;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900042-Context-1889-2-0
        /// 英雄列表
        /// </summary>
        public const int LGCommonTextContext188920 = 400899020;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900043-Context-1890-2-0
        /// 未上阵英雄
        /// </summary>
        public const int LGCommonTextContext189020 = 1354842775;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900045-Context-1892-2-0
        /// 上阵
        /// </summary>
        public const int LGCommonTextContext189220 = 1549810015;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900047-Context-1894-2-0
        /// 宠物分配
        /// </summary>
        public const int LGCommonTextContext189420 = 1644510023;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900048-Context-1895-2-0
        /// 英雄星级达到上限
        /// </summary>
        public const int LGCommonTextContext189520 = 1983166059;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900049-Context-1896-2-0
        /// 技能
        /// </summary>
        public const int LGCommonTextContext189620 = 1154000111;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900050-Context-1897-2-0
        /// 装备
        /// </summary>
        public const int LGCommonTextContext189720 = 945853558;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900051-Context-1898-2-0
        /// 宠物
        /// </summary>
        public const int LGCommonTextContext189820 = 2091201306;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900052-Context-1899-2-0
        /// 前往装备
        /// </summary>
        public const int LGCommonTextContext189920 = 1637481150;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900053-Context-1900-2-0
        /// 升星成功
        /// </summary>
        public const int LGCommonTextContext190020 = 691167830;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900054-Context-1901-2-0
        /// [ 无技能变化 ]
        /// </summary>
        public const int LGCommonTextContext190120 = 1239249398;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900056-Context-1903-2-0
        /// {0}    未解锁 → {1}级
        /// </summary>
        public const int LGCommonTextContext190320 = 784672646;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900057-Context-1904-2-0
        /// （{0}星解锁）
        /// </summary>
        public const int LGCommonTextContext190420 = 1978809582;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900058-Context-1905-2-0
        /// 基础属性
        /// </summary>
        public const int LGCommonTextContext190520 = 415234590;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900059-Context-1906-2-0
        /// 加成属性
        /// </summary>
        public const int LGCommonTextContext190620 = 1392537590;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900060-Context-1907-2-0
        /// 特殊属性
        /// </summary>
        public const int LGCommonTextContext190720 = 441467009;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900062-Context-1909-2-0
        /// 属性详情
        /// </summary>
        public const int LGCommonTextContext190920 = 1445939809;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900063-Context-1910-2-0
        /// 可上阵{0}人
        /// </summary>
        public const int LGCommonTextContext191020 = 1440732786;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70900065-Context-1912-2-0
        /// 升级效果
        /// </summary>
        public const int LGCommonTextContext191220 = 1024096818;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910001-Context-1913-2-0
        /// 可招募英雄将在&lt;color=#4fec18&gt;{0}&lt;/color&gt;后自动刷新
        /// </summary>
        public const int LGCommonTextContext191320 = 2112024442;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910002-Context-1914-2-0
        /// {0}倍
        /// </summary>
        public const int LGCommonTextContext191420 = 405746272;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910003-Context-1915-2-0
        /// 刷新次数：{0}
        /// </summary>
        public const int LGCommonTextContext191520 = 281647710;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910004-Context-1916-2-0
        /// 当前等级：{0}
        /// </summary>
        public const int LGCommonTextContext191620 = 127371360;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910005-Context-1917-2-0
        /// 下一等级：{0}
        /// </summary>
        public const int LGCommonTextContext191720 = 1275956322;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910006-Context-1918-2-0
        /// 已达最高等级
        /// </summary>
        public const int LGCommonTextContext191820 = 5812112;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910007-Context-1919-2-0
        /// 招募等级提升至 {0}
        /// </summary>
        public const int LGCommonTextContext191920 = 1982253390;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910009-Context-1921-2-0
        /// 1. 在狮鹫管理员处，会探查到领地附近可招募的英雄，领主可向其支付一定的报酬进行招募，同时间内只会出现 3 名可招募英雄。
        /// 2. 可招募英雄有四种刷新方式：
        /// ①. 3 名英雄全部被招募入队时，会立即刷新所有可招募英雄。
        /// ②. 招募至少 1 名英雄入队后，可手动更换一批英雄。
        /// ③. 通过消耗免费刷新次数或消耗钻石进行手动刷新，每日数量有限。
        /// ④. 若 3 名英雄未全部招募入队，且不使用手动刷新方式时，可招募英雄会在附近停留三十分钟，到时间后，领主再次点开招募界面时，当前所有英雄将会被自动刷新。
        /// 每日有 10 次自动刷新次数（前 3 种方式不占用该次数），次数用完后所有英雄不会再进行自动刷新，自动刷新次数将在 0 点（UTC+8）重置。
        /// 3. 每次进行招募都会获得招募等级经验，招募等级提升后，高品质英雄出现的概率将增加。
        /// 4.3倍招募：勾选后进行招募，一次消耗3倍资源并获得3倍奖励。
        /// 5.招募到已拥有英雄时，会自动转化为英雄碎片。
        /// </summary>
        public const int LGCommonTextContext192120 = 857335403;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910010-Context-1922-2-0
        /// 钻石不足
        /// </summary>
        public const int LGCommonTextContext192220 = 574205160;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910011-Context-1923-2-0
        /// 刷新
        /// </summary>
        public const int LGCommonTextContext192320 = 1932620690;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910012-Context-1924-2-0
        /// 免费刷新
        /// </summary>
        public const int LGCommonTextContext192420 = 355303008;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910013-Context-1925-2-0
        /// 钻石刷新
        /// </summary>
        public const int LGCommonTextContext192520 = 1843006542;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910014-Context-1926-2-0
        /// 再次招募
        /// </summary>
        public const int LGCommonTextContext192620 = 288529280;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910015-Context-1927-2-0
        /// 换一批
        /// </summary>
        public const int LGCommonTextContext192720 = 1296064946;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910016-Context-1928-2-0
        /// 放弃本轮剩余可招募英雄，重新生成候选英雄？
        /// </summary>
        public const int LGCommonTextContext192820 = 1700983896;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910017-Context-1929-2-0
        /// 确定
        /// </summary>
        public const int LGCommonTextContext192920 = 541965238;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910019-Context-1931-2-0
        /// 招募等级
        /// </summary>
        public const int LGCommonTextContext193120 = 16665445;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910020-Context-1932-2-0
        /// 招募概率
        /// </summary>
        public const int LGCommonTextContext193220 = 1985192348;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910022-Context-1934-2-0
        /// 英雄已达满级
        /// </summary>
        public const int LGCommonTextContext193420 = 1240155284;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910023-Context-1935-2-0
        /// 经验已保留，提升村庄等级后可继续升级
        /// </summary>
        public const int LGCommonTextContext193520 = 1558769882;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-70910100-Context-1936-2-0
        /// 该英雄的资源尚未就绪
        /// </summary>
        public const int LGCommonTextContext193620 = 1393219843;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130304-Context-1937-2-0
        /// 今日 {0}
        /// </summary>
        public const int LGCommonTextContext193720 = 1621764988;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130305-Context-1938-2-0
        /// 历史
        /// </summary>
        public const int LGCommonTextContext193820 = 1498421064;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130306-Context-1939-2-0
        /// 物资×{0}
        /// </summary>
        public const int LGCommonTextContext193920 = 1564280488;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130307-Context-1940-2-0
        /// 已领取税金 {0}
        /// </summary>
        public const int LGCommonTextContext194020 = 1798836257;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130308-Context-1941-2-0
        /// 可领取税金 {0}
        /// </summary>
        public const int LGCommonTextContext194120 = 989450865;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130309-Context-1942-2-0
        /// 副本搜索
        /// </summary>
        public const int LGCommonTextContext194220 = 1067448845;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130311-Context-1944-2-0
        /// 下次自动刷新: {0}
        /// </summary>
        public const int LGCommonTextContext194420 = 130469176;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130312-Context-1945-2-0
        /// 集结完成，请出发！
        /// </summary>
        public const int LGCommonTextContext194520 = 797090728;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130313-Context-1946-2-0
        /// 暂无可替换的事件
        /// </summary>
        public const int LGCommonTextContext194620 = 1417609492;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130314-Context-1947-2-0
        /// 副本随机券不足
        /// </summary>
        public const int LGCommonTextContext194720 = 154738460;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130317-Context-1950-2-0
        /// 探索事件奖励：永恒晶钻×20、金币×500（胜利后手动领取）
        /// </summary>
        public const int LGCommonTextContext195020 = 657411943;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130320-Context-1953-2-0
        /// 探索事件奖励：永恒晶钻×40、金币×1000（胜利后手动领取）
        /// </summary>
        public const int LGCommonTextContext195320 = 605559040;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130321-Context-1954-2-0
        /// 黑嚎兽栏-地狱
        /// </summary>
        public const int LGCommonTextContext195420 = 44655484;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130322-Context-1955-2-0
        /// 探索事件奖励：永恒晶钻×60、金币×2000（胜利后手动领取）
        /// </summary>
        public const int LGCommonTextContext195520 = 373669756;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130323-Context-1956-2-0
        /// 赤巾矿窟-普通
        /// </summary>
        public const int LGCommonTextContext195620 = 118748048;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130326-Context-1959-2-0
        /// 赤巾矿窟-困难
        /// </summary>
        public const int LGCommonTextContext195920 = 544805068;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130328-Context-1961-2-0
        /// 赤巾矿窟-地狱
        /// </summary>
        public const int LGCommonTextContext196120 = 573113385;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130330-Context-1963-2-0
        /// 致命藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext196320 = 1761069384;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130331-Context-1964-2-0
        /// 探索事件奖励：永恒晶钻×20、铜锭×20、宁神花×20、美味小鱼×20（胜利后手动领取）
        /// </summary>
        public const int LGCommonTextContext196420 = 1379199604;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130332-Context-1965-2-0
        /// 幽鳞水窟-普通
        /// </summary>
        public const int LGCommonTextContext196520 = 236650316;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130335-Context-1968-2-0
        /// 幽鳞水窟-困难
        /// </summary>
        public const int LGCommonTextContext196820 = 1467670924;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130337-Context-1970-2-0
        /// 幽鳞水窟-地狱
        /// </summary>
        public const int LGCommonTextContext197020 = 272612739;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130339-Context-1972-2-0
        /// 月影藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext197220 = 377801231;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130341-Context-1974-2-0
        /// 月影藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext197420 = 360397080;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130342-Context-1975-2-0
        /// 探索事件奖励：永恒晶钻×40、铜锭×20、宁神花×20、美味小鱼×20（胜利后手动领取）
        /// </summary>
        public const int LGCommonTextContext197520 = 1862946992;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130343-Context-1976-2-0
        /// 巨骨兽栏-普通
        /// </summary>
        public const int LGCommonTextContext197620 = 1624798620;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130346-Context-1979-2-0
        /// 巨骨兽栏-困难
        /// </summary>
        public const int LGCommonTextContext197920 = 714797600;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130348-Context-1981-2-0
        /// 巨骨兽栏-地狱
        /// </summary>
        public const int LGCommonTextContext198120 = 1135117153;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130350-Context-1983-2-0
        /// 巨骸藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext198320 = 879532484;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130351-Context-1984-2-0
        /// 探索事件奖励：永恒晶钻×20、银锭×20、银叶草×20、夜鳞鲷鱼×20（胜利后手动领取）
        /// </summary>
        public const int LGCommonTextContext198420 = 910869928;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130352-Context-1985-2-0
        /// 巨骸藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext198520 = 1888711296;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130353-Context-1986-2-0
        /// 探索事件奖励：永恒晶钻×40、银锭×20、银叶草×20、夜鳞鲷鱼×20（胜利后手动领取）
        /// </summary>
        public const int LGCommonTextContext198620 = 1631615300;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130354-Context-1987-2-0
        /// 血烛墓堂-普通
        /// </summary>
        public const int LGCommonTextContext198720 = 1173120116;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130357-Context-1990-2-0
        /// 血烛墓堂-困难
        /// </summary>
        public const int LGCommonTextContext199020 = 1107333879;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130359-Context-1992-2-0
        /// 血烛墓堂-地狱
        /// </summary>
        public const int LGCommonTextContext199220 = 1874808539;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130361-Context-1994-2-0
        /// 血色藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext199420 = 241079044;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130363-Context-1996-2-0
        /// 血色藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext199620 = 1152874072;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130365-Context-1998-2-0
        /// 骨焰熔窟-普通
        /// </summary>
        public const int LGCommonTextContext199820 = 2031485364;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130368-Context-2001-2-0
        /// 骨焰熔窟-困难
        /// </summary>
        public const int LGCommonTextContext200120 = 1224782627;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130370-Context-2003-2-0
        /// 骨焰熔窟-地狱
        /// </summary>
        public const int LGCommonTextContext200320 = 1309252162;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130372-Context-2005-2-0
        /// 焚骨藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext200520 = 1078510122;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130374-Context-2007-2-0
        /// 焚骨藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext200720 = 555620122;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130376-Context-2009-2-0
        /// 风暴藏宝洞-白
        /// </summary>
        public const int LGCommonTextContext200920 = 242627090;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130377-Context-2010-2-0
        /// 无额外事件奖励
        /// </summary>
        public const int LGCommonTextContext201020 = 368960973;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130379-Context-2012-2-0
        /// 风暴藏宝洞-绿
        /// </summary>
        public const int LGCommonTextContext201220 = 345053653;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130381-Context-2014-2-0
        /// 风暴藏宝洞-蓝
        /// </summary>
        public const int LGCommonTextContext201420 = 1930492942;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130383-Context-2016-2-0
        /// 风暴藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext201620 = 422216278;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130385-Context-2018-2-0
        /// 风暴藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext201820 = 1579712814;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130387-Context-2020-2-0
        /// 风暴藏宝洞-强化
        /// </summary>
        public const int LGCommonTextContext202020 = 173333247;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130395-Context-2028-2-0
        /// 风暴藏宝洞-图纸
        /// </summary>
        public const int LGCommonTextContext202820 = 198337458;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130401-Context-2034-2-0
        /// 风暴藏宝洞-结晶
        /// </summary>
        public const int LGCommonTextContext203420 = 576097251;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130405-Context-2038-2-0
        /// 赤沙藏宝洞-白
        /// </summary>
        public const int LGCommonTextContext203820 = 112604971;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130408-Context-2041-2-0
        /// 赤沙藏宝洞-绿
        /// </summary>
        public const int LGCommonTextContext204120 = 87159846;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130410-Context-2043-2-0
        /// 赤沙藏宝洞-蓝
        /// </summary>
        public const int LGCommonTextContext204320 = 57829631;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130412-Context-2045-2-0
        /// 赤沙藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext204520 = 1053924499;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130414-Context-2047-2-0
        /// 赤沙藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext204720 = 597262519;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130416-Context-2049-2-0
        /// 赤沙藏宝洞-强化
        /// </summary>
        public const int LGCommonTextContext204920 = 704387715;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130424-Context-2057-2-0
        /// 赤沙藏宝洞-图纸
        /// </summary>
        public const int LGCommonTextContext205720 = 2137805339;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130430-Context-2063-2-0
        /// 赤沙藏宝洞-结晶
        /// </summary>
        public const int LGCommonTextContext206320 = 433652499;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130434-Context-2067-2-0
        /// 冰霜藏宝洞-白
        /// </summary>
        public const int LGCommonTextContext206720 = 1655915427;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130437-Context-2070-2-0
        /// 冰霜藏宝洞-绿
        /// </summary>
        public const int LGCommonTextContext207020 = 466389820;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130439-Context-2072-2-0
        /// 冰霜藏宝洞-蓝
        /// </summary>
        public const int LGCommonTextContext207220 = 1443823816;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130441-Context-2074-2-0
        /// 冰霜藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext207420 = 632118595;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130443-Context-2076-2-0
        /// 冰霜藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext207620 = 431769351;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130445-Context-2078-2-0
        /// 冰霜藏宝洞-强化
        /// </summary>
        public const int LGCommonTextContext207820 = 720199867;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130453-Context-2086-2-0
        /// 冰霜藏宝洞-图纸
        /// </summary>
        public const int LGCommonTextContext208620 = 115943575;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130459-Context-2092-2-0
        /// 冰霜藏宝洞-结晶
        /// </summary>
        public const int LGCommonTextContext209220 = 784239740;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130463-Context-2096-2-0
        /// 巨魔藏宝洞-白
        /// </summary>
        public const int LGCommonTextContext209620 = 432777315;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130466-Context-2099-2-0
        /// 巨魔藏宝洞-绿
        /// </summary>
        public const int LGCommonTextContext209920 = 267219863;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130468-Context-2101-2-0
        /// 巨魔藏宝洞-蓝
        /// </summary>
        public const int LGCommonTextContext210120 = 1984297139;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130470-Context-2103-2-0
        /// 巨魔藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext210320 = 1093040442;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130472-Context-2105-2-0
        /// 巨魔藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext210520 = 388173142;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130474-Context-2107-2-0
        /// 巨魔藏宝洞-强化
        /// </summary>
        public const int LGCommonTextContext210720 = 995288386;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130482-Context-2115-2-0
        /// 巨魔藏宝洞-图纸
        /// </summary>
        public const int LGCommonTextContext211520 = 1183146110;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130488-Context-2121-2-0
        /// 巨魔藏宝洞-结晶
        /// </summary>
        public const int LGCommonTextContext212120 = 1276953387;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130492-Context-2125-2-0
        /// 月影藏宝洞-白
        /// </summary>
        public const int LGCommonTextContext212520 = 1603907986;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130495-Context-2128-2-0
        /// 月影藏宝洞-绿
        /// </summary>
        public const int LGCommonTextContext212820 = 94100574;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130497-Context-2130-2-0
        /// 月影藏宝洞-蓝
        /// </summary>
        public const int LGCommonTextContext213020 = 1101598009;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130503-Context-2136-2-0
        /// 月影藏宝洞-强化
        /// </summary>
        public const int LGCommonTextContext213620 = 1924338673;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130511-Context-2144-2-0
        /// 月影藏宝洞-图纸
        /// </summary>
        public const int LGCommonTextContext214420 = 878076045;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130517-Context-2150-2-0
        /// 月影藏宝洞-结晶
        /// </summary>
        public const int LGCommonTextContext215020 = 721074186;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130521-Context-2154-2-0
        /// 断矛藏宝洞-白
        /// </summary>
        public const int LGCommonTextContext215420 = 5924253;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130524-Context-2157-2-0
        /// 断矛藏宝洞-绿
        /// </summary>
        public const int LGCommonTextContext215720 = 1301073593;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130526-Context-2159-2-0
        /// 断矛藏宝洞-蓝
        /// </summary>
        public const int LGCommonTextContext215920 = 229091489;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130528-Context-2161-2-0
        /// 断矛藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext216120 = 1429548284;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130531-Context-2164-2-0
        /// 断矛藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext216420 = 1747788761;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130533-Context-2166-2-0
        /// 断矛藏宝洞-强化
        /// </summary>
        public const int LGCommonTextContext216620 = 1290425609;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130541-Context-2174-2-0
        /// 断矛藏宝洞-图纸
        /// </summary>
        public const int LGCommonTextContext217420 = 1035676153;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130547-Context-2180-2-0
        /// 断矛藏宝洞-结晶
        /// </summary>
        public const int LGCommonTextContext218020 = 667611960;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130551-Context-2184-2-0
        /// 黑铁藏宝洞-白
        /// </summary>
        public const int LGCommonTextContext218420 = 426385125;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130554-Context-2187-2-0
        /// 黑铁藏宝洞-绿
        /// </summary>
        public const int LGCommonTextContext218720 = 1367722441;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130556-Context-2189-2-0
        /// 黑铁藏宝洞-蓝
        /// </summary>
        public const int LGCommonTextContext218920 = 543159257;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130558-Context-2191-2-0
        /// 黑铁藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext219120 = 1405540602;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130561-Context-2194-2-0
        /// 黑铁藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext219420 = 519183989;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130563-Context-2196-2-0
        /// 黑铁藏宝洞-强化
        /// </summary>
        public const int LGCommonTextContext219620 = 869308317;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130571-Context-2204-2-0
        /// 黑铁藏宝洞-图纸
        /// </summary>
        public const int LGCommonTextContext220420 = 815166214;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130577-Context-2210-2-0
        /// 黑铁藏宝洞-结晶
        /// </summary>
        public const int LGCommonTextContext221020 = 82276901;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130581-Context-2214-2-0
        /// 迷雾藏宝洞-白
        /// </summary>
        public const int LGCommonTextContext221420 = 1548511990;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130584-Context-2217-2-0
        /// 迷雾藏宝洞-绿
        /// </summary>
        public const int LGCommonTextContext221720 = 1996556334;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130586-Context-2219-2-0
        /// 迷雾藏宝洞-蓝
        /// </summary>
        public const int LGCommonTextContext221920 = 578012950;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130588-Context-2221-2-0
        /// 迷雾藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext222120 = 1606481543;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130591-Context-2224-2-0
        /// 迷雾藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext222420 = 1810091330;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130593-Context-2226-2-0
        /// 迷雾藏宝洞-强化
        /// </summary>
        public const int LGCommonTextContext222620 = 625683050;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130601-Context-2234-2-0
        /// 迷雾藏宝洞-图纸
        /// </summary>
        public const int LGCommonTextContext223420 = 1374946883;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130607-Context-2240-2-0
        /// 迷雾藏宝洞-结晶
        /// </summary>
        public const int LGCommonTextContext224020 = 1260934310;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130611-Context-2244-2-0
        /// 龙骨藏宝洞-白
        /// </summary>
        public const int LGCommonTextContext224420 = 1615675627;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130613-Context-2246-2-0
        /// 龙骨藏宝洞-绿
        /// </summary>
        public const int LGCommonTextContext224620 = 381038023;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130615-Context-2248-2-0
        /// 龙骨藏宝洞-蓝
        /// </summary>
        public const int LGCommonTextContext224820 = 190023603;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130617-Context-2250-2-0
        /// 龙骨藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext225020 = 1291239464;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130619-Context-2252-2-0
        /// 龙骨藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext225220 = 589681820;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130621-Context-2254-2-0
        /// 龙骨藏宝洞-强化
        /// </summary>
        public const int LGCommonTextContext225420 = 914430031;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130629-Context-2262-2-0
        /// 龙骨藏宝洞-图纸
        /// </summary>
        public const int LGCommonTextContext226220 = 1036102146;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130635-Context-2268-2-0
        /// 龙骨藏宝洞-结晶
        /// </summary>
        public const int LGCommonTextContext226820 = 1695059511;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130667-Context-2300-2-0
        /// 熔火藏宝洞-白
        /// </summary>
        public const int LGCommonTextContext230020 = 1568517975;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130669-Context-2302-2-0
        /// 熔火藏宝洞-绿
        /// </summary>
        public const int LGCommonTextContext230220 = 1698294643;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130671-Context-2304-2-0
        /// 熔火藏宝洞-蓝
        /// </summary>
        public const int LGCommonTextContext230420 = 981091202;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130673-Context-2306-2-0
        /// 熔火藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext230620 = 908006206;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130675-Context-2308-2-0
        /// 熔火藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext230820 = 897803922;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130677-Context-2310-2-0
        /// 熔火藏宝洞-强化
        /// </summary>
        public const int LGCommonTextContext231020 = 593388181;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130685-Context-2318-2-0
        /// 熔火藏宝洞-图纸
        /// </summary>
        public const int LGCommonTextContext231820 = 937781658;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130691-Context-2324-2-0
        /// 熔火藏宝洞-结晶
        /// </summary>
        public const int LGCommonTextContext232420 = 1701015158;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130695-Context-2328-2-0
        /// 永夜藏宝洞-白
        /// </summary>
        public const int LGCommonTextContext232820 = 1653566134;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130698-Context-2331-2-0
        /// 永夜藏宝洞-绿
        /// </summary>
        public const int LGCommonTextContext233120 = 1854218317;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130700-Context-2333-2-0
        /// 永夜藏宝洞-蓝
        /// </summary>
        public const int LGCommonTextContext233320 = 89615549;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130702-Context-2335-2-0
        /// 永夜藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext233520 = 787313613;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130705-Context-2338-2-0
        /// 永夜藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext233820 = 1985034349;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130707-Context-2340-2-0
        /// 永夜藏宝洞-强化
        /// </summary>
        public const int LGCommonTextContext234020 = 431993260;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130715-Context-2348-2-0
        /// 永夜藏宝洞-图纸
        /// </summary>
        public const int LGCommonTextContext234820 = 400510345;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130721-Context-2354-2-0
        /// 永夜藏宝洞-结晶
        /// </summary>
        public const int LGCommonTextContext235420 = 97419905;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130725-Context-2358-2-0
        /// 星陨藏宝洞-白
        /// </summary>
        public const int LGCommonTextContext235820 = 2076487649;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130728-Context-2361-2-0
        /// 星陨藏宝洞-绿
        /// </summary>
        public const int LGCommonTextContext236120 = 1333191980;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130730-Context-2363-2-0
        /// 星陨藏宝洞-蓝
        /// </summary>
        public const int LGCommonTextContext236320 = 1649128509;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130732-Context-2365-2-0
        /// 星陨藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext236520 = 1110302637;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130735-Context-2368-2-0
        /// 星陨藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext236820 = 515422029;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130737-Context-2370-2-0
        /// 星陨藏宝洞-强化
        /// </summary>
        public const int LGCommonTextContext237020 = 1298721322;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130745-Context-2378-2-0
        /// 星陨藏宝洞-图纸
        /// </summary>
        public const int LGCommonTextContext237820 = 738068853;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130751-Context-2384-2-0
        /// 星陨藏宝洞-结晶
        /// </summary>
        public const int LGCommonTextContext238420 = 2128551433;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130755-Context-2388-2-0
        /// 世界藏宝洞-白
        /// </summary>
        public const int LGCommonTextContext238820 = 644236921;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130758-Context-2391-2-0
        /// 世界藏宝洞-绿
        /// </summary>
        public const int LGCommonTextContext239120 = 855725898;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130760-Context-2393-2-0
        /// 世界藏宝洞-蓝
        /// </summary>
        public const int LGCommonTextContext239320 = 7024089;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130762-Context-2395-2-0
        /// 世界藏宝洞-紫
        /// </summary>
        public const int LGCommonTextContext239520 = 560991697;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130765-Context-2398-2-0
        /// 世界藏宝洞-橙
        /// </summary>
        public const int LGCommonTextContext239820 = 232442689;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130767-Context-2400-2-0
        /// 世界藏宝洞-强化
        /// </summary>
        public const int LGCommonTextContext240020 = 1694271023;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130775-Context-2408-2-0
        /// 世界藏宝洞-图纸
        /// </summary>
        public const int LGCommonTextContext240820 = 407064718;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130781-Context-2414-2-0
        /// 世界藏宝洞-结晶
        /// </summary>
        public const int LGCommonTextContext241420 = 1183098966;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130789-Context-2422-2-0
        /// 轻羽毛
        /// </summary>
        public const int LGCommonTextContext242220 = 630281159;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130790-Context-2423-2-0
        /// 打造10级白品防具的材料，取自平原飞行生物的羽翼，轻盈且韧性十足，处理后嵌入防具内层，能减轻装备重量，提升穿戴透气性。
        /// </summary>
        public const int LGCommonTextContext242320 = 1866461102;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130791-Context-2424-2-0
        /// 蛛魔之眼
        /// </summary>
        public const int LGCommonTextContext242420 = 271266114;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130792-Context-2425-2-0
        /// 打造10级白品饰品的材料，低阶蛛魔的核心器官，保留着微弱感知能力，打磨后制成饰品，可让佩戴者对周围危险产生轻微警觉。
        /// </summary>
        public const int LGCommonTextContext242520 = 1788635054;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130795-Context-2428-2-0
        /// 熔火护甲片
        /// </summary>
        public const int LGCommonTextContext242820 = 1317179210;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130796-Context-2429-2-0
        /// 打造10级绿品防具的材料，采用火山附近耐热矿石锻造，具备基础防火性能，适合应对火焰环境，为冒险者提供基础防护。
        /// </summary>
        public const int LGCommonTextContext242920 = 2013530270;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130797-Context-2430-2-0
        /// 冰刺剑饰
        /// </summary>
        public const int LGCommonTextContext243020 = 401007601;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130798-Context-2431-2-0
        /// 打造10级绿品饰品的材料，采自诺森德冰冠冰川冰鳞尖鳍鱼脊鳞，经符文锻铸凝霜寒之气，是北境行者珍视的稀有饰件。
        /// </summary>
        public const int LGCommonTextContext243120 = 537377713;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130799-Context-2432-2-0
        /// 重型兽爪
        /// </summary>
        public const int LGCommonTextContext243220 = 1411345937;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130800-Context-2433-2-0
        /// 打造10级蓝品武器的材料，高阶猛兽的粗壮利爪，带有天然纹路，需击败强力野兽才能获取，成品锋利度远超普通装备。
        /// </summary>
        public const int LGCommonTextContext243320 = 1251632791;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130801-Context-2434-2-0
        /// 幽影羽毛
        /// </summary>
        public const int LGCommonTextContext243420 = 1297636339;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130802-Context-2435-2-0
        /// 打造10级蓝品防具的材料，产自暗影森林的夜行飞鸟羽毛，蕴含微弱暗影能量，制成的防具能提升使用者隐蔽性，不易被敌人察觉。
        /// </summary>
        public const int LGCommonTextContext243520 = 2099717739;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130803-Context-2436-2-0
        /// 火焰之心
        /// </summary>
        public const int LGCommonTextContext243620 = 613105647;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130804-Context-2437-2-0
        /// 打造10级蓝品饰品的材料，火山深处诞生的火焰结晶，散发恒定温热，制成的饰品可抵御低温，还能轻微提升火焰抗性。
        /// </summary>
        public const int LGCommonTextContext243720 = 1095719191;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130807-Context-2440-2-0
        /// 水晶蜥蜴的脊骨
        /// </summary>
        public const int LGCommonTextContext244020 = 1322994918;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130808-Context-2441-2-0
        /// 打造20级白品武器的材料，水晶蜥蜴钙化后的半透明脊骨，内部能量可增强武器穿刺力。
        /// </summary>
        public const int LGCommonTextContext244120 = 1119521006;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130809-Context-2442-2-0
        /// 裂羽鳞片
        /// </summary>
        public const int LGCommonTextContext244220 = 950119602;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130810-Context-2443-2-0
        /// 打造20级白品防具的材料，沼泽飞蜥带天然裂纹的鳞片，能分散冲击力，加工后嵌入防具，可显著提升装备抗冲击能力，应对中阶魔物攻击。
        /// </summary>
        public const int LGCommonTextContext244320 = 2013612031;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130811-Context-2444-2-0
        /// 安瑟瑞尔花
        /// </summary>
        public const int LGCommonTextContext244420 = 2053327579;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130812-Context-2445-2-0
        /// 打造20级白品饰品的材料，静谧林地的珍稀花卉，花瓣散发安神香气，晒干研磨后融入饰品，能帮助佩戴者平复情绪，抵御轻微精神干扰。
        /// </summary>
        public const int LGCommonTextContext244520 = 1977613091;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130813-Context-2446-2-0
        /// 带角骷髅头
        /// </summary>
        public const int LGCommonTextContext244620 = 408182887;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130814-Context-2447-2-0
        /// 打造20级绿品武器的材料，低阶亡灵生物的带角颅骨，尖角坚硬异常，用于武器的装饰与配重，既能增强威力，又能威慑普通魔物。
        /// </summary>
        public const int LGCommonTextContext244720 = 592546887;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130815-Context-2448-2-0
        /// 龟壳
        /// </summary>
        public const int LGCommonTextContext244820 = 1569112235;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130816-Context-2449-2-0
        /// 打造20级绿品防具的材料，深水巨龟的龟甲经处理后坚硬轻便，尤其适合盾牌与胸甲制作。
        /// </summary>
        public const int LGCommonTextContext244920 = 1066867363;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130817-Context-2450-2-0
        /// 黄金矿石
        /// </summary>
        public const int LGCommonTextContext245020 = 399724048;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130818-Context-2451-2-0
        /// 打造20级绿品饰品的材料，产自金矿脉的天然矿石，蕴含微量金属能量，打磨抛光后制成饰品，不仅外观华贵，还能小幅提升佩戴者的体质。
        /// </summary>
        public const int LGCommonTextContext245120 = 226699532;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130819-Context-2452-2-0
        /// 巨型兽爪
        /// </summary>
        public const int LGCommonTextContext245220 = 980955420;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130820-Context-2453-2-0
        /// 打造20级蓝品武器的材料，巨型野兽的锋利爪刃，比普通兽爪更具破坏力，能对敌人造成重创。
        /// </summary>
        public const int LGCommonTextContext245320 = 932924187;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130821-Context-2454-2-0
        /// 厚毛皮
        /// </summary>
        public const int LGCommonTextContext245420 = 420878751;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130822-Context-2455-2-0
        /// 打造20级蓝品防具的材料，厚皮野兽的致密毛皮，经鞣制后兼具保暖与防护性能，适合寒冷地区探险使用。
        /// </summary>
        public const int LGCommonTextContext245520 = 74198135;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130823-Context-2456-2-0
        /// 黑莲花
        /// </summary>
        public const int LGCommonTextContext245620 = 1130057051;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130824-Context-2457-2-0
        /// 打造20级蓝品饰品的材料，生长在阴暗山谷的珍稀花朵，花瓣呈墨色，蕴含微弱暗影能量，制成饰品后可提升佩戴者的潜行能力。
        /// </summary>
        public const int LGCommonTextContext245720 = 818266611;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130825-Context-2458-2-0
        /// 断裂的英雄之剑
        /// </summary>
        public const int LGCommonTextContext245820 = 1632595295;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130826-Context-2459-2-0
        /// 打造20级紫品武器的材料，远古英雄断裂的佩剑残片，残留着微弱的神圣能量，需通过秘境探索获取。
        /// </summary>
        public const int LGCommonTextContext245920 = 906646711;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130827-Context-2460-2-0
        /// 熟化厚毛皮
        /// </summary>
        public const int LGCommonTextContext246020 = 1663436886;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130828-Context-2461-2-0
        /// 打造20级紫品防具的材料，高阶野兽毛皮经特殊工艺熟化而成，质地柔软且防御性极强，成品防护效果远超普通皮甲。
        /// </summary>
        public const int LGCommonTextContext246120 = 954766462;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130829-Context-2462-2-0
        /// 诺兹多姆的徽记
        /// </summary>
        public const int LGCommonTextContext246220 = 710849442;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130830-Context-2463-2-0
        /// 打造20级紫品饰品的材料，传说中守护时光的巨龙留下的徽记碎片，蕴含微弱的时间能量，需在古老遗迹中探寻。
        /// </summary>
        public const int LGCommonTextContext246320 = 1829178947;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130833-Context-2466-2-0
        /// 硬化兽角
        /// </summary>
        public const int LGCommonTextContext246620 = 439639179;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130834-Context-2467-2-0
        /// 打造30级白品武器的材料，高阶野兽经过千锤百炼的硬化兽角，坚硬如铁且锋利无比，能轻易撕裂魔物护甲。
        /// </summary>
        public const int LGCommonTextContext246720 = 1983110179;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130835-Context-2468-2-0
        /// 战熊皮
        /// </summary>
        public const int LGCommonTextContext246820 = 1526691455;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130836-Context-2469-2-0
        /// 打造30级白品防具的材料，产自北方冰原战熊的厚实皮毛，经鞣制后兼具保暖与防护性能，适合极寒地区探险。
        /// </summary>
        public const int LGCommonTextContext246920 = 1908110591;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130837-Context-2470-2-0
        /// 翡翠徽记
        /// </summary>
        public const int LGCommonTextContext247020 = 1987324812;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130838-Context-2471-2-0
        /// 打造30级白品饰品的材料，由高品质翡翠雕琢而成的徽记，蕴含自然能量，能提升佩戴者与自然的亲和力，小幅恢复体力。
        /// </summary>
        public const int LGCommonTextContext247120 = 398860864;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130839-Context-2472-2-0
        /// 巨魔战鼓
        /// </summary>
        public const int LGCommonTextContext247220 = 1901208112;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130840-Context-2473-2-0
        /// 打造30级绿品武器的材料，巨魔部落传承的古老战鼓碎片，蕴含野性的力量，能增强武器的震慑效果。
        /// </summary>
        public const int LGCommonTextContext247320 = 1080968487;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130841-Context-2474-2-0
        /// 坚固的骸骨
        /// </summary>
        public const int LGCommonTextContext247420 = 817779443;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130842-Context-2475-2-0
        /// 打造30级绿品防具的材料，远古巨兽遗留的坚固骸骨，质地坚硬且重量较轻，能有效抵御利刃与钝器的攻击。
        /// </summary>
        public const int LGCommonTextContext247520 = 2026787523;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130843-Context-2476-2-0
        /// 弧光金币
        /// </summary>
        public const int LGCommonTextContext247620 = 249385031;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130844-Context-2477-2-0
        /// 打造30级绿品饰品的材料，由弧光矿石锻造而成的金币，蕴含微弱的雷电能量，制成饰品后可提升佩戴者的雷电抗性，还能在黑暗中发出微光。
        /// </summary>
        public const int LGCommonTextContext247720 = 1203980951;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130845-Context-2478-2-0
        /// 箭矢残片
        /// </summary>
        public const int LGCommonTextContext247820 = 1845623899;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130846-Context-2479-2-0
        /// 打造30级蓝品武器的材料，远古箭矢残留的金属残片，经过岁月洗礼依然锋利，能提升箭矢的穿透力。
        /// </summary>
        public const int LGCommonTextContext247920 = 1603035115;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130847-Context-2480-2-0
        /// 恶魔布
        /// </summary>
        public const int LGCommonTextContext248020 = 1419805878;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130848-Context-2481-2-0
        /// 打造30级蓝品防具的材料，产自深渊恶魔的致密布料，蕴含微弱的暗影能量，能提升防具的魔法抗性。
        /// </summary>
        public const int LGCommonTextContext248120 = 1367453526;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130849-Context-2482-2-0
        /// 符文铜棒
        /// </summary>
        public const int LGCommonTextContext248220 = 1310020458;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130850-Context-2483-2-0
        /// 打造30级蓝品饰品的材料，由铜棒与符文铭刻而成的道具，蕴含魔法能量，能为饰品附加基础的魔法效果。
        /// </summary>
        public const int LGCommonTextContext248320 = 1748559887;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130851-Context-2484-2-0
        /// 霜狼战旗
        /// </summary>
        public const int LGCommonTextContext248420 = 1212330923;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130852-Context-2485-2-0
        /// 打造30级紫品武器的材料，霜狼部落的神圣战旗碎片，蕴含冰霜与野性的双重能量，需在霜狼圣地中探寻。
        /// </summary>
        public const int LGCommonTextContext248520 = 1506368411;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130853-Context-2486-2-0
        /// 坚韧魔骨
        /// </summary>
        public const int LGCommonTextContext248620 = 1423834735;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130854-Context-2487-2-0
        /// 打造30级紫品防具的材料，由魔物骨骼经魔法强化而成的坚韧魔骨，质地坚硬且韧性十足，成品防御效果卓越。
        /// </summary>
        public const int LGCommonTextContext248720 = 804566103;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130855-Context-2488-2-0
        /// 符文银棒
        /// </summary>
        public const int LGCommonTextContext248820 = 1437226139;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130856-Context-2489-2-0
        /// 打造30级紫品饰品的材料，由银棒与高阶符文铭刻而成的道具，蕴含强大的魔法能量，能为饰品附加强力魔法效果。
        /// </summary>
        public const int LGCommonTextContext248920 = 199322571;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130857-Context-2490-2-0
        /// 猎头者的图腾
        /// </summary>
        public const int LGCommonTextContext249020 = 764922744;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130858-Context-2491-2-0
        /// 打造30级橙品武器的材料，猎头者部落传承的古老图腾碎片，蕴含蛮荒的力量，需击败猎头者首领才能获取。
        /// </summary>
        public const int LGCommonTextContext249120 = 609332284;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130859-Context-2492-2-0
        /// 灵纹布卷
        /// </summary>
        public const int LGCommonTextContext249220 = 901037484;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130860-Context-2493-2-0
        /// 打造30级橙品防具的材料，由灵纹布缝制而成的布卷，蕴含强大的魔法能量，成品魔法抗性远超普通装备。
        /// </summary>
        public const int LGCommonTextContext249320 = 900494227;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130861-Context-2494-2-0
        /// 巨型獠牙
        /// </summary>
        public const int LGCommonTextContext249420 = 446404407;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130862-Context-2495-2-0
        /// 打造30级橙品饰品的材料，巨型猛兽遗留的锋利獠牙，经过岁月洗礼依然尖锐，需击败巨型猛兽才能获取。
        /// </summary>
        public const int LGCommonTextContext249520 = 1265808039;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130863-Context-2496-2-0
        /// 永恒之土
        /// </summary>
        public const int LGCommonTextContext249620 = 1641302267;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130864-Context-2497-2-0
        /// 打造30级橙品装备的通用材料，蕴含永恒土元素能量的结晶，产自元素位面的土之领域，需通过元素秘境探索获取。
        /// </summary>
        public const int LGCommonTextContext249720 = 593750315;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130867-Context-2500-2-0
        /// 倒刺尖牙
        /// </summary>
        public const int LGCommonTextContext250020 = 495579359;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130868-Context-2501-2-0
        /// 打造40级白品武器的材料，产自蛮荒之地凶兽的倒刺尖牙，坚硬如钻且带有剧毒，能轻易刺穿敌人护甲并注入毒素。
        /// </summary>
        public const int LGCommonTextContext250120 = 486316971;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130869-Context-2502-2-0
        /// 月布
        /// </summary>
        public const int LGCommonTextContext250220 = 323199915;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130870-Context-2503-2-0
        /// 打造40级白品防具的材料，由月光丝线编织而成的月布，蕴含月光能量，能提升防具的魔法抗性与隐蔽性。
        /// </summary>
        public const int LGCommonTextContext250320 = 110886474;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130871-Context-2504-2-0
        /// 红玉坠饰
        /// </summary>
        public const int LGCommonTextContext250420 = 1321582394;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130872-Context-2505-2-0
        /// 打造40级白品饰品的材料，由高品质红玉雕琢而成的坠饰，蕴含火焰能量，能提升佩戴者的火焰抗性，小幅提升攻击力。
        /// </summary>
        public const int LGCommonTextContext250520 = 1589121942;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130873-Context-2506-2-0
        /// 精钢箭头
        /// </summary>
        public const int LGCommonTextContext250620 = 1436855606;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130874-Context-2507-2-0
        /// 打造40级绿品武器的材料，由精钢打造的箭头残片，经过魔法强化后锋利无比，能提升箭矢的破坏力。
        /// </summary>
        public const int LGCommonTextContext250720 = 1382775554;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130875-Context-2508-2-0
        /// 奥术水晶
        /// </summary>
        public const int LGCommonTextContext250820 = 2002859650;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130876-Context-2509-2-0
        /// 打造40级绿品防具的材料，产自魔法水晶矿脉的奥术水晶，蕴含强大的奥术能量，能有效抵御魔法攻击。
        /// </summary>
        public const int LGCommonTextContext250920 = 1729550998;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130877-Context-2510-2-0
        /// 魔法水晶球
        /// </summary>
        public const int LGCommonTextContext251020 = 505472917;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130878-Context-2511-2-0
        /// 打造40级绿品饰品的材料，由魔法水晶雕琢而成的水晶球，蕴含强大的魔法能量，能为饰品附加强力的魔法效果。
        /// </summary>
        public const int LGCommonTextContext251120 = 1974162429;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130879-Context-2512-2-0
        /// 断裂的混乱之触
        /// </summary>
        public const int LGCommonTextContext251220 = 667261593;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130880-Context-2513-2-0
        /// 打造40级蓝品武器的材料，远古混乱之神遗留的武器残片，残留着狂暴的混乱能量，触碰者需拥有强大的意志力才能驾驭。
        /// </summary>
        public const int LGCommonTextContext251320 = 1148783746;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130881-Context-2514-2-0
        /// 冰虫鳞片
        /// </summary>
        public const int LGCommonTextContext251420 = 1953990506;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130882-Context-2515-2-0
        /// 打造40级蓝品防具的材料，产自极寒之地冰虫的鳞片，蕴含浓郁的冰霜能量，能大幅提升防具的抗寒与防御能力。
        /// </summary>
        public const int LGCommonTextContext251520 = 541109022;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130883-Context-2516-2-0
        /// 盲目之眼
        /// </summary>
        public const int LGCommonTextContext251620 = 281767526;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130884-Context-2517-2-0
        /// 打造40级蓝品饰品的材料，盲目魔物的核心眼球，蕴含微弱的洞察能量，制成饰品后可让佩戴者看破低级幻术。
        /// </summary>
        public const int LGCommonTextContext251720 = 641439522;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130885-Context-2518-2-0
        /// 损坏的黑曜石斧
        /// </summary>
        public const int LGCommonTextContext251820 = 366050954;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130886-Context-2519-2-0
        /// 打造40级紫品武器的材料，远古黑曜石战斧的破损残片，残留着熔岩的灼热能量，需在火山深处的遗迹中探寻。
        /// </summary>
        public const int LGCommonTextContext251920 = 1780215734;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130887-Context-2520-2-0
        /// 蓝龙鳞片
        /// </summary>
        public const int LGCommonTextContext252020 = 1868041223;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130888-Context-2521-2-0
        /// 打造40级紫品防具的材料，产自蓝龙巢穴的龙鳞，蕴含纯净的冰霜能量，制成的防具兼具防御与控场能力。
        /// </summary>
        public const int LGCommonTextContext252120 = 1537047315;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130889-Context-2522-2-0
        /// 大地之核
        /// </summary>
        public const int LGCommonTextContext252220 = 229051219;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130890-Context-2523-2-0
        /// 打造40级紫品饰品的材料，大地深处孕育的土元素核心，蕴含厚重的大地能量，能提升佩戴者的抗冲击能力。
        /// </summary>
        public const int LGCommonTextContext252320 = 1731431438;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130891-Context-2524-2-0
        /// 绿龙鳞片
        /// </summary>
        public const int LGCommonTextContext252420 = 1161950982;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130892-Context-2525-2-0
        /// 打造40级橙品防具的材料，产自绿龙栖息地的龙鳞，蕴含充沛的自然能量，制成的防具能缓慢恢复穿戴者的体力。
        /// </summary>
        public const int LGCommonTextContext252520 = 103339842;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130893-Context-2526-2-0
        /// 成年龙爪
        /// </summary>
        public const int LGCommonTextContext252620 = 1617615010;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130894-Context-2527-2-0
        /// 打造40级橙品饰品的材料，成年巨龙的锋利爪牙，蕴含磅礴的龙威能量，能威慑低阶魔物不敢靠近。
        /// </summary>
        public const int LGCommonTextContext252720 = 209760838;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130895-Context-2528-2-0
        /// 永恒生命
        /// </summary>
        public const int LGCommonTextContext252820 = 284457006;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130896-Context-2529-2-0
        /// 打造40级橙品装备的通用材料，蕴含永恒生命能量的结晶，产自生命之树的根部，需守护生命秘境的守护者认可才能获取。
        /// </summary>
        public const int LGCommonTextContext252920 = 1111772242;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130899-Context-2532-2-0
        /// 萨隆邪铁矿石
        /// </summary>
        public const int LGCommonTextContext253220 = 1158171837;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130900-Context-2533-2-0
        /// 打造50级白品武器的材料，产自暗影深渊的萨隆邪铁矿石，蕴含浓郁的暗影能量，带有轻微的腐蚀效果。
        /// </summary>
        public const int LGCommonTextContext253320 = 910058477;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130901-Context-2534-2-0
        /// 魔纹布卷
        /// </summary>
        public const int LGCommonTextContext253420 = 2114132817;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130902-Context-2535-2-0
        /// 打造50级白品防具的材料，由魔纹丝线编织而成的布卷，蕴含神秘的魔法纹路，能增强防具的魔法防御效果。
        /// </summary>
        public const int LGCommonTextContext253520 = 723781229;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130903-Context-2536-2-0
        /// 深渊水晶
        /// </summary>
        public const int LGCommonTextContext253620 = 1477602769;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130904-Context-2537-2-0
        /// 打造50级白品饰品的材料，深渊深处孕育的水晶碎片，蕴含混沌的深渊能量，能提升佩戴者的黑暗抗性。
        /// </summary>
        public const int LGCommonTextContext253720 = 1947152701;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130905-Context-2538-2-0
        /// 燃铁矿石
        /// </summary>
        public const int LGCommonTextContext253820 = 1269375705;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130906-Context-2539-2-0
        /// 打造50级绿品武器的材料，产自火山深处的燃铁矿石，蕴含灼热的火焰能量，触碰时会散发出高温。
        /// </summary>
        public const int LGCommonTextContext253920 = 1980950285;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130907-Context-2540-2-0
        /// 火焰抗性徽章
        /// </summary>
        public const int LGCommonTextContext254020 = 2024506720;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130908-Context-2541-2-0
        /// 打造50级绿品防具的材料，由火焰抗性矿石打造的徽章，蕴含防火能量，能大幅提升穿戴者的抗火能力。
        /// </summary>
        public const int LGCommonTextContext254120 = 1066183836;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130909-Context-2542-2-0
        /// 泰坦神铁粉末
        /// </summary>
        public const int LGCommonTextContext254220 = 784602736;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130910-Context-2543-2-0
        /// 打造50级绿品饰品的材料，泰坦神铁研磨而成的粉末，蕴含古老的泰坦能量，能小幅提升饰品的魔法效果。
        /// </summary>
        public const int LGCommonTextContext254320 = 1782288377;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130911-Context-2544-2-0
        /// 氪金矿石
        /// </summary>
        public const int LGCommonTextContext254420 = 879729973;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130912-Context-2545-2-0
        /// 打造50级蓝品武器的材料，产自氪金矿脉的稀有矿石，蕴含璀璨的圣光能量，对魔物有额外的克制效果。
        /// </summary>
        public const int LGCommonTextContext254520 = 297493345;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130913-Context-2546-2-0
        /// 铁网蛛丝
        /// </summary>
        public const int LGCommonTextContext254620 = 374037461;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130914-Context-2547-2-0
        /// 打造50级蓝品防具的材料，产自巨型铁网蜘蛛的蛛丝，蕴含坚韧的丝线能量，制成的防具轻便且防御强悍。
        /// </summary>
        public const int LGCommonTextContext254720 = 1176942945;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130915-Context-2548-2-0
        /// 符文恒金棒
        /// </summary>
        public const int LGCommonTextContext254820 = 2107487109;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130916-Context-2549-2-0
        /// 打造50级蓝品饰品的材料，由恒金与符文铭刻而成的法杖部件，蕴含强大的魔法增幅能量。
        /// </summary>
        public const int LGCommonTextContext254920 = 1143963385;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130917-Context-2550-2-0
        /// 破损闪烁冰剑
        /// </summary>
        public const int LGCommonTextContext255020 = 501538194;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130918-Context-2551-2-0
        /// 打造50级紫品武器的材料，闪烁着寒冰光芒的破损冰剑，蕴含极寒的冰霜能量，需在极北冰川的秘境中获取。
        /// </summary>
        public const int LGCommonTextContext255120 = 2111449778;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130919-Context-2552-2-0
        /// 冰冷的龙鳞
        /// </summary>
        public const int LGCommonTextContext255220 = 630761858;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130920-Context-2553-2-0
        /// 打造50级紫品防具的材料，产自极地巨龙的冰冷龙鳞，蕴含极致的冰霜能量，能冻结靠近的敌人。
        /// </summary>
        public const int LGCommonTextContext255320 = 200043753;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130921-Context-2554-2-0
        /// 萨弗拉斯之眼
        /// </summary>
        public const int LGCommonTextContext255420 = 1044331741;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130922-Context-2555-2-0
        /// 打造50级紫品饰品的材料，火焰领主萨弗拉斯的右眼碎片，蕴含焚尽一切的火焰能量，威力极强。
        /// </summary>
        public const int LGCommonTextContext255520 = 936911825;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130923-Context-2556-2-0
        /// 龙银矿石
        /// </summary>
        public const int LGCommonTextContext255620 = 1824889197;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130924-Context-2557-2-0
        /// 打造50级橙品武器的材料，产自龙银矿脉的稀有矿石，蕴含神圣的龙威能量，对黑暗生物有克制作用。
        /// </summary>
        public const int LGCommonTextContext255720 = 822414473;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130925-Context-2558-2-0
        /// 极地毛皮
        /// </summary>
        public const int LGCommonTextContext255820 = 428015269;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130926-Context-2559-2-0
        /// 打造50级橙品防具的材料，产自极地巨兽的厚实毛皮，蕴含抗寒能量，能抵御极寒之地的恶劣环境。
        /// </summary>
        public const int LGCommonTextContext255920 = 1069241025;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130927-Context-2560-2-0
        /// 梦境碎片
        /// </summary>
        public const int LGCommonTextContext256020 = 1761883792;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130928-Context-2561-2-0
        /// 打造50级橙品饰品的材料，梦境位面飘落的碎片，蕴含虚幻的梦境能量，能让佩戴者进入浅度梦境探查信息。
        /// </summary>
        public const int LGCommonTextContext256120 = 2033860076;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130929-Context-2562-2-0
        /// 不完美虚无石
        /// </summary>
        public const int LGCommonTextContext256220 = 582108448;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130930-Context-2563-2-0
        /// 打造50级橙品装备的通用材料，蕴含虚无能量的不完美结晶，产自虚无位面的边缘地带，能量不稳定但潜力巨大。
        /// </summary>
        public const int LGCommonTextContext256320 = 301065509;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130933-Context-2566-2-0
        /// 邪魔矿石
        /// </summary>
        public const int LGCommonTextContext256620 = 1652395657;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130934-Context-2567-2-0
        /// 打造60级白品武器的材料，产自邪能侵蚀过的魔铁矿脉，蕴含狂暴的邪能，锻造出的武器锋利异常。
        /// </summary>
        public const int LGCommonTextContext256720 = 613517277;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130935-Context-2568-2-0
        /// 邪魔布卷
        /// </summary>
        public const int LGCommonTextContext256820 = 951091465;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130936-Context-2569-2-0
        /// 打造60级白品防具的材料，由魔铁丝线与附魔绸缎编织而成，蕴含坚韧的魔力，能大幅增强护甲强度。
        /// </summary>
        public const int LGCommonTextContext256920 = 1624609117;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130937-Context-2570-2-0
        /// 邪魔水晶
        /// </summary>
        public const int LGCommonTextContext257020 = 1857302214;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130938-Context-2571-2-0
        /// 打造60级白品饰品的材料，产自魔铁矿脉深处的水晶，蕴含跃动的元素能量，能增强饰品的魔法共鸣。
        /// </summary>
        public const int LGCommonTextContext257120 = 1366211950;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130939-Context-2572-2-0
        /// 精金矿石
        /// </summary>
        public const int LGCommonTextContext257220 = 1288564174;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130940-Context-2573-2-0
        /// 打造60级绿品武器的材料，产自深层精金矿脉的稀有矿石，蕴含沉重的星界之力，对高等级魔物有克制效果。
        /// </summary>
        public const int LGCommonTextContext257320 = 57270613;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130941-Context-2574-2-0
        /// 精金绸缎
        /// </summary>
        public const int LGCommonTextContext257420 = 396351937;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130942-Context-2575-2-0
        /// 打造60级绿品防具的材料，由精金丝线编织的绸缎，蕴含厚重的守护能量，制成的护甲坚固而轻便。
        /// </summary>
        public const int LGCommonTextContext257520 = 1037274085;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130943-Context-2576-2-0
        /// 精金宝珠
        /// </summary>
        public const int LGCommonTextContext257620 = 1458092353;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130944-Context-2577-2-0
        /// 打造60级绿品饰品的材料，由精金打磨而成的宝珠，蕴含凝聚的星界能量，能大幅提升饰品的属性加成。
        /// </summary>
        public const int LGCommonTextContext257720 = 1377188965;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130945-Context-2578-2-0
        /// 钴蓝矿石
        /// </summary>
        public const int LGCommonTextContext257820 = 440549113;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130946-Context-2579-2-0
        /// 打造60级蓝品武器的材料，产自极北矿脉的钴蓝矿石，蕴含刺骨的寒霜能量，攻击时附带冰霜伤害。
        /// </summary>
        public const int LGCommonTextContext257920 = 602883669;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130947-Context-2580-2-0
        /// 钴蓝蛛丝
        /// </summary>
        public const int LGCommonTextContext258020 = 773312168;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130948-Context-2581-2-0
        /// 打造60级蓝品防具的材料，产自寒霜巨蛛的蛛丝，蕴含柔韧的寒冰能量，制成的护甲能抵御极寒侵蚀。
        /// </summary>
        public const int LGCommonTextContext258120 = 1239877852;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130949-Context-2582-2-0
        /// 钴蓝水晶
        /// </summary>
        public const int LGCommonTextContext258220 = 1095837992;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130950-Context-2583-2-0
        /// 打造60级蓝品饰品的材料，产自钴蓝矿脉深处的水晶，蕴含澄澈的寒霜能量，能净化佩戴者身上的诅咒。
        /// </summary>
        public const int LGCommonTextContext258320 = 1621484057;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130951-Context-2584-2-0
        /// 泰坦钢矿石
        /// </summary>
        public const int LGCommonTextContext258420 = 585274029;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130952-Context-2585-2-0
        /// 打造60级紫品武器的材料，产自上古泰坦遗迹的矿石，蕴含古老的泰坦之力，只有真正的强者才能熔炼。
        /// </summary>
        public const int LGCommonTextContext258520 = 1050070097;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130953-Context-2586-2-0
        /// 泰坦钢鳞片
        /// </summary>
        public const int LGCommonTextContext258620 = 11982221;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130954-Context-2587-2-0
        /// 打造60级紫品防具的材料，泰坦造物遗落的鳞片，蕴含不灭的泰坦能量，能抵御最猛烈的攻击。
        /// </summary>
        public const int LGCommonTextContext258720 = 1410507233;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130955-Context-2588-2-0
        /// 泰坦钢印记
        /// </summary>
        public const int LGCommonTextContext258820 = 1752354893;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130956-Context-2589-2-0
        /// 打造60级紫品饰品的材料，泰坦亲自铭刻的印记，蕴含秩序的泰坦之力，能让佩戴者获得守护祝福。
        /// </summary>
        public const int LGCommonTextContext258920 = 16977513;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130957-Context-2590-2-0
        /// 创世残刃
        /// </summary>
        public const int LGCommonTextContext259020 = 1221431722;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130958-Context-2591-2-0
        /// 打造60级橙品武器的材料，世界初开时破碎的刀刃残片，蕴含创世的原始能量，需要万神殿的认可才能熔铸。
        /// </summary>
        public const int LGCommonTextContext259120 = 968461858;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130959-Context-2592-2-0
        /// 世界树皮
        /// </summary>
        public const int LGCommonTextContext259220 = 190971370;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130960-Context-2593-2-0
        /// 打造60级橙品防具的材料，世界之树脱落的树皮，蕴含生生不息的自然能量，制成的护甲能缓慢自愈。
        /// </summary>
        public const int LGCommonTextContext259320 = 374853881;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130961-Context-2594-2-0
        /// 泰坦之眼
        /// </summary>
        public const int LGCommonTextContext259420 = 1334356725;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130962-Context-2595-2-0
        /// 打造60级橙品饰品的材料，泰坦留下的注视之眼，蕴含洞察一切的秩序能量，能让佩戴者看破虚妄。
        /// </summary>
        public const int LGCommonTextContext259520 = 1361665057;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130963-Context-2596-2-0
        /// 永恒结晶
        /// </summary>
        public const int LGCommonTextContext259620 = 495136469;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130964-Context-2597-2-0
        /// 打造60级橙品装备的通用材料，蕴含永恒能量的纯净结晶，产自时间尽头的秘境，是打造60级图纸装备的关键材料。
        /// </summary>
        public const int LGCommonTextContext259720 = 1954354777;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130965-Context-2598-2-0
        /// 武器徽记
        /// </summary>
        public const int LGCommonTextContext259820 = 1177324493;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130966-Context-2599-2-0
        /// 60级橙品武器专用强化材料。可用于 +1~+3，每级消耗递增。风暴海岸及之后的副本概率掉落。
        /// </summary>
        public const int LGCommonTextContext259920 = 982791441;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130967-Context-2600-2-0
        /// 中级武器徽记
        /// </summary>
        public const int LGCommonTextContext260020 = 2021246199;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130968-Context-2601-2-0
        /// 60级橙品武器专用强化材料。可用于 +4~+6，每级消耗递增。月影废墟及之后的副本概率掉落。
        /// </summary>
        public const int LGCommonTextContext260120 = 69612655;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130969-Context-2602-2-0
        /// 高级武器徽记
        /// </summary>
        public const int LGCommonTextContext260220 = 956380287;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130970-Context-2603-2-0
        /// 60级橙品武器专用强化材料。可用于 +7~+9，每级消耗递增。熔火裂谷及之后的副本概率掉落。
        /// </summary>
        public const int LGCommonTextContext260320 = 1100201622;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130971-Context-2604-2-0
        /// 防具徽记
        /// </summary>
        public const int LGCommonTextContext260420 = 794429110;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130972-Context-2605-2-0
        /// 60级橙品防具专用强化材料。可用于 +1~+3，每级消耗递增。风暴海岸及之后的副本概率掉落。
        /// </summary>
        public const int LGCommonTextContext260520 = 330151878;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130973-Context-2606-2-0
        /// 中级防具徽记
        /// </summary>
        public const int LGCommonTextContext260620 = 1292198678;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130974-Context-2607-2-0
        /// 60级橙品防具专用强化材料。可用于 +4~+6，每级消耗递增。月影废墟及之后的副本概率掉落。
        /// </summary>
        public const int LGCommonTextContext260720 = 747701526;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130975-Context-2608-2-0
        /// 高级防具徽记
        /// </summary>
        public const int LGCommonTextContext260820 = 1150138150;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130976-Context-2609-2-0
        /// 60级橙品防具专用强化材料。可用于 +7~+9，每级消耗递增。熔火裂谷及之后的副本概率掉落。
        /// </summary>
        public const int LGCommonTextContext260920 = 1048747142;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130977-Context-2610-2-0
        /// 饰品徽记
        /// </summary>
        public const int LGCommonTextContext261020 = 1017219797;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130978-Context-2611-2-0
        /// 60级橙品饰品专用强化材料。可用于 +1~+3，每级消耗递增。风暴海岸及之后的副本概率掉落。
        /// </summary>
        public const int LGCommonTextContext261120 = 1284804057;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130979-Context-2612-2-0
        /// 中级饰品徽记
        /// </summary>
        public const int LGCommonTextContext261220 = 608417421;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130980-Context-2613-2-0
        /// 60级橙品饰品专用强化材料。可用于 +4~+6，每级消耗递增。月影废墟及之后的副本概率掉落。
        /// </summary>
        public const int LGCommonTextContext261320 = 1871938054;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130981-Context-2614-2-0
        /// 高级饰品徽记
        /// </summary>
        public const int LGCommonTextContext261420 = 712264430;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130982-Context-2615-2-0
        /// 60级橙品饰品专用强化材料。可用于 +7~+9，每级消耗递增。熔火裂谷及之后的副本概率掉落。
        /// </summary>
        public const int LGCommonTextContext261520 = 515194318;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130983-Context-2616-2-0
        /// 强化石
        /// </summary>
        public const int LGCommonTextContext261620 = 733856006;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130984-Context-2617-2-0
        /// 60级橙品装备通用强化材料。可用于 +1~+3，每级消耗递增。风暴海岸及之后的副本概率掉落，在「强化副本」掉落概率大幅提升。
        /// </summary>
        public const int LGCommonTextContext261720 = 367579598;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130985-Context-2618-2-0
        /// 中级强化石
        /// </summary>
        public const int LGCommonTextContext261820 = 115808870;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130986-Context-2619-2-0
        /// 60级橙品装备通用强化材料。可用于 +4~+6，每级消耗递增。月影废墟及之后的副本概率掉落，在「强化副本」掉落概率大幅提升。
        /// </summary>
        public const int LGCommonTextContext261920 = 1488892774;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130987-Context-2620-2-0
        /// 高级强化石
        /// </summary>
        public const int LGCommonTextContext262020 = 432667271;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130988-Context-2621-2-0
        /// 60级橙品装备通用强化材料。可用于 +7~+9，每级消耗递增。熔火裂谷及之后的副本概率掉落，在「强化副本」掉落概率大幅提升。
        /// </summary>
        public const int LGCommonTextContext262120 = 322417575;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130989-Context-2622-2-0
        /// 副本随机券
        /// </summary>
        public const int LGCommonTextContext262220 = 936361647;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130990-Context-2623-2-0
        /// 在探索地图中的副本搜索中使用，用于刷新副本时消耗
        /// </summary>
        public const int LGCommonTextContext262320 = 1203023482;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130991-Context-2624-2-0
        /// 免费
        /// </summary>
        public const int LGCommonTextContext262420 = 885404458;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130992-Context-2625-2-0
        /// 已售罄
        /// </summary>
        public const int LGCommonTextContext262520 = 165821082;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130993-Context-2626-2-0
        /// 村庄{0}级解锁
        /// </summary>
        public const int LGCommonTextContext262620 = 922526018;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130994-Context-2627-2-0
        /// 每天剩余: {0}/{1}
        /// </summary>
        public const int LGCommonTextContext262720 = 1298107138;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130995-Context-2628-2-0
        /// 剩余: {0}
        /// </summary>
        public const int LGCommonTextContext262820 = 2046614834;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130996-Context-2629-2-0
        /// 免费刷新次数: {0}/{1}
        /// </summary>
        public const int LGCommonTextContext262920 = 280905218;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130998-Context-2631-2-0
        /// 免费刷新次数不足
        /// </summary>
        public const int LGCommonTextContext263120 = 1420310541;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92130999-Context-2632-2-0
        /// 商品已更新，请重新确认
        /// </summary>
        public const int LGCommonTextContext263220 = 1139165833;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131000-Context-2633-2-0
        /// 当前存在未领取的免费商品，确认要刷新商店吗？
        /// </summary>
        public const int LGCommonTextContext263320 = 1462738474;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131001-Context-2634-2-0
        /// 确认
        /// </summary>
        public const int LGCommonTextContext263420 = 1572818210;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131003-Context-2636-2-0
        /// 重置
        /// </summary>
        public const int LGCommonTextContext263620 = 151721314;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131005-Context-2638-2-0
        /// 交易日报
        /// </summary>
        public const int LGCommonTextContext263820 = 1171069346;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131006-Context-2639-2-0
        /// 今日收入
        /// </summary>
        public const int LGCommonTextContext263920 = 1363727938;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131007-Context-2640-2-0
        /// [{0}] 购买了&lt;color=#71d100&gt;{1}&lt;/color&gt;个&lt;color=#71d100&gt;{2}&lt;/color&gt;，支付&lt;color=#71d100&gt;{3}&lt;/color&gt;金币
        /// </summary>
        public const int LGCommonTextContext264020 = 618520023;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131008-Context-2641-2-0
        /// 货币不足
        /// </summary>
        public const int LGCommonTextContext264120 = 1129204783;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131009-Context-2642-2-0
        /// 下次补货 {0}
        /// </summary>
        public const int LGCommonTextContext264220 = 748452791;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131010-Context-2643-2-0
        /// 下次免费刷新 {0}
        /// </summary>
        public const int LGCommonTextContext264320 = 670015782;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131050-Context-2683-2-0
        /// 用于在藏品寻宝中搜寻藏品时消耗。
        /// </summary>
        public const int LGCommonTextContext268320 = 2065295102;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131051-Context-2684-2-0
        /// 藏品升星石
        /// </summary>
        public const int LGCommonTextContext268420 = 447808302;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131052-Context-2685-2-0
        /// 藏品升星必备材料，神秘的石头，通常在藏品遗迹的周围发现，其中蕴含的力量使藏品可以与圣骸碎片的力量链接
        /// </summary>
        public const int LGCommonTextContext268520 = 74290734;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131055-Context-2688-2-0
        /// 刷新卡
        /// </summary>
        public const int LGCommonTextContext268820 = 1830342862;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131056-Context-2689-2-0
        /// 用于领地中刷新资源
        /// </summary>
        public const int LGCommonTextContext268920 = 541622430;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131061-Context-2694-2-0
        /// 唤兽铃铛
        /// </summary>
        public const int LGCommonTextContext269420 = 414339674;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131062-Context-2695-2-0
        /// 用于捕捉宠物的道具
        /// </summary>
        public const int LGCommonTextContext269520 = 2127080266;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131065-Context-2698-2-0
        /// 羽毛笔
        /// </summary>
        public const int LGCommonTextContext269820 = 821694066;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131066-Context-2699-2-0
        /// 用于抄录专精书的道具
        /// </summary>
        public const int LGCommonTextContext269920 = 831269474;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131075-Context-2708-2-0
        /// 金币商店
        /// </summary>
        public const int LGCommonTextContext270820 = 1848293015;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131077-Context-2710-2-0
        /// 在金币商店中可用金币购买商品；
        /// 商品每天0会重置限购次数；
        /// 提升自身村庄等级，可解锁更多商品
        /// </summary>
        public const int LGCommonTextContext271020 = 633388248;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131078-Context-2711-2-0
        /// 集市
        /// </summary>
        public const int LGCommonTextContext271120 = 953954864;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131080-Context-2713-2-0
        /// 在集市中可用钻石购买商品，每次进行刷新会补充商品库存；
        /// 商品每天0/8/16点会进行自动刷新；
        /// 角色创建时起，主动刷新次数每隔24小时会补充一次，至多保留一次；
        /// </summary>
        public const int LGCommonTextContext271320 = 93722355;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200001-Context-2714-2-0
        /// 库存已满，请先整理装备
        /// </summary>
        public const int LGCommonTextContext271420 = 1633271957;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200002-Context-2715-2-0
        /// 装备已锁定，请先解锁
        /// </summary>
        public const int LGCommonTextContext271520 = 249190253;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200003-Context-2716-2-0
        /// 已达最高强化等级
        /// </summary>
        public const int LGCommonTextContext271620 = 2145953037;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200004-Context-2717-2-0
        /// 是否花费{2}钻石购买{0}×{1}？
        /// </summary>
        public const int LGCommonTextContext271720 = 1475810413;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200005-Context-2718-2-0
        /// 交易行上新，{0}正在拍卖中
        /// </summary>
        public const int LGCommonTextContext271820 = 175159653;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200006-Context-2719-2-0
        /// 打造说明
        /// </summary>
        public const int LGCommonTextContext271920 = 897981549;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200007-Context-2720-2-0
        /// 1、铁匠铺打造各职业武器，裁缝铺打造防具，炼金商店打造饰品；
        /// 2、升级建筑，可以解锁更好的打造配方；
        /// 3、配方打造需要的是一些比较常见的材料，只要材料足够可以无限打造；
        /// 4、图纸打造还额外需要一些稀有材料，而且能打造出具有更强属性的装备，但是图纸在打造的时候会被一同消耗，缺少图纸则无法进行打造；
        /// </summary>
        public const int LGCommonTextContext272020 = 1094274200;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-2110001-Context-2721-2-0
        /// 词缀效果
        /// [color=#E25254]◇[/color]攻击加成[color=#7B9E2C]+2%~8%[/color]
        /// </summary>
        public const int LGCommonTextContext272120 = 843325543;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-2110011-Context-2727-2-0
        /// 词缀效果
        /// [color=#E25254]◇[/color]护甲加成[color=#7B9E2C]+2%~8%[/color]
        /// </summary>
        public const int LGCommonTextContext272720 = 1153967866;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-2110021-Context-2729-2-0
        /// 词缀效果
        /// [color=#E25254]◇[/color]生命加成[color=#7B9E2C]+2%~8%[/color]
        /// </summary>
        public const int LGCommonTextContext272920 = 1772468169;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710301-Context-2753-2-0
        /// 紫晶大剑
        /// </summary>
        public const int LGCommonTextContext275320 = 1531398311;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-2110301-Context-2754-2-0
        /// 词缀效果
        /// [color=#E25254]◇[/color]攻击加成[color=#7B9E2C]+2%~8%[/color]
        /// [color=#E25254]◇[/color]随机属性词条
        /// </summary>
        public const int LGCommonTextContext275420 = 1551878380;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710302-Context-2755-2-0
        /// 紫晶匕首
        /// </summary>
        public const int LGCommonTextContext275520 = 1068280190;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710303-Context-2757-2-0
        /// 紫晶火枪
        /// </summary>
        public const int LGCommonTextContext275720 = 629360445;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710304-Context-2759-2-0
        /// 紫晶法杖
        /// </summary>
        public const int LGCommonTextContext275920 = 1660756424;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710305-Context-2761-2-0
        /// 紫晶魔导书
        /// </summary>
        public const int LGCommonTextContext276120 = 870983014;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710311-Context-2763-2-0
        /// 紫晶外衣
        /// </summary>
        public const int LGCommonTextContext276320 = 1346579683;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-2110311-Context-2764-2-0
        /// 词缀效果
        /// [color=#E25254]◇[/color]护甲加成[color=#7B9E2C]+2%~8%[/color]
        /// [color=#E25254]◇[/color]随机属性词条
        /// </summary>
        public const int LGCommonTextContext276420 = 1973512628;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-710321-Context-2765-2-0
        /// 紫晶戒指
        /// </summary>
        public const int LGCommonTextContext276520 = 616853596;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-2110321-Context-2766-2-0
        /// 词缀效果
        /// [color=#E25254]◇[/color]生命加成[color=#7B9E2C]+2%~8%[/color]
        /// [color=#E25254]◇[/color]随机属性词条
        /// </summary>
        public const int LGCommonTextContext276620 = 1285784999;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-810301-Context-2809-2-0
        /// 暮光大剑
        /// </summary>
        public const int LGCommonTextContext280920 = 1877617512;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-810302-Context-2811-2-0
        /// 暗影匕首
        /// </summary>
        public const int LGCommonTextContext281120 = 288622010;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-810303-Context-2813-2-0
        /// 夜枭火枪
        /// </summary>
        public const int LGCommonTextContext281320 = 756703009;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-810304-Context-2815-2-0
        /// 虚空法杖
        /// </summary>
        public const int LGCommonTextContext281520 = 1230739416;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-810305-Context-2817-2-0
        /// 禁忌魔导书
        /// </summary>
        public const int LGCommonTextContext281720 = 1353428259;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-810311-Context-2819-2-0
        /// 灵纹外衣
        /// </summary>
        public const int LGCommonTextContext281920 = 1869412978;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-810321-Context-2821-2-0
        /// 秘法戒指
        /// </summary>
        public const int LGCommonTextContext282120 = 1612551844;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-910301-Context-2865-2-0
        /// 噬魂大剑
        /// </summary>
        public const int LGCommonTextContext286520 = 362633081;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-910302-Context-2867-2-0
        /// 湮灭匕首
        /// </summary>
        public const int LGCommonTextContext286720 = 2051473172;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-910303-Context-2869-2-0
        /// 暗鸦火枪
        /// </summary>
        public const int LGCommonTextContext286920 = 708342423;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-910304-Context-2871-2-0
        /// 诅咒法杖
        /// </summary>
        public const int LGCommonTextContext287120 = 724953121;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-910305-Context-2873-2-0
        /// 灾厄魔导书
        /// </summary>
        public const int LGCommonTextContext287320 = 1668840238;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-910311-Context-2875-2-0
        /// 符文外衣
        /// </summary>
        public const int LGCommonTextContext287520 = 1938006827;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-910321-Context-2877-2-0
        /// 紫水晶戒指
        /// </summary>
        public const int LGCommonTextContext287720 = 1629500368;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-910401-Context-2879-2-0
        /// 灰烬使者大剑
        /// </summary>
        public const int LGCommonTextContext287920 = 596725947;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-2310401-Context-2880-2-0
        /// 词缀效果
        /// [color=#E25254]◇[/color]攻击加成[color=#7B9E2C]+2%~8%[/color]
        /// [color=#E25254]◇[/color]随机属性词条
        /// [color=#E25254]◇[/color]随机属性词条
        /// </summary>
        public const int LGCommonTextContext288020 = 1346768969;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-910402-Context-2881-2-0
        /// 埃辛诺斯匕首
        /// </summary>
        public const int LGCommonTextContext288120 = 542634595;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-910403-Context-2883-2-0
        /// 群星之怒火枪
        /// </summary>
        public const int LGCommonTextContext288320 = 1619619660;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-910404-Context-2885-2-0
        /// 埃提耶什法杖
        /// </summary>
        public const int LGCommonTextContext288520 = 576781033;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-910405-Context-2887-2-0
        /// 守护者魔导书
        /// </summary>
        public const int LGCommonTextContext288720 = 1438717838;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-910411-Context-2889-2-0
        /// 炎魔外衣
        /// </summary>
        public const int LGCommonTextContext288920 = 52588123;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-2310411-Context-2890-2-0
        /// 词缀效果
        /// [color=#E25254]◇[/color]护甲加成[color=#7B9E2C]+2%~8%[/color]
        /// [color=#E25254]◇[/color]随机属性词条
        /// [color=#E25254]◇[/color]随机属性词条
        /// </summary>
        public const int LGCommonTextContext289020 = 1906242411;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-910421-Context-2891-2-0
        /// 太阳之戒
        /// </summary>
        public const int LGCommonTextContext289120 = 1926328947;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-2310421-Context-2892-2-0
        /// 词缀效果
        /// [color=#E25254]◇[/color]生命加成[color=#7B9E2C]+2%~8%[/color]
        /// [color=#E25254]◇[/color]随机属性词条
        /// [color=#E25254]◇[/color]随机属性词条
        /// </summary>
        public const int LGCommonTextContext289220 = 1672779716;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010301-Context-2935-2-0
        /// 虚空大剑
        /// </summary>
        public const int LGCommonTextContext293520 = 971957003;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010302-Context-2937-2-0
        /// 影杀匕首
        /// </summary>
        public const int LGCommonTextContext293720 = 1142774726;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010303-Context-2939-2-0
        /// 暗月火枪
        /// </summary>
        public const int LGCommonTextContext293920 = 9092881;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010304-Context-2941-2-0
        /// 邪能法杖
        /// </summary>
        public const int LGCommonTextContext294120 = 1304179837;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010305-Context-2943-2-0
        /// 噬魂魔导书
        /// </summary>
        public const int LGCommonTextContext294320 = 985518022;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010311-Context-2945-2-0
        /// 魔化外衣
        /// </summary>
        public const int LGCommonTextContext294520 = 206594515;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010321-Context-2947-2-0
        /// 暗影戒指
        /// </summary>
        public const int LGCommonTextContext294720 = 1078231708;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010401-Context-2949-2-0
        /// 史诗大剑
        /// </summary>
        public const int LGCommonTextContext294920 = 1585980059;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010402-Context-2951-2-0
        /// 史诗匕首
        /// </summary>
        public const int LGCommonTextContext295120 = 1618891017;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010403-Context-2953-2-0
        /// 史诗火枪
        /// </summary>
        public const int LGCommonTextContext295320 = 1565455434;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010404-Context-2955-2-0
        /// 史诗橡木法杖
        /// </summary>
        public const int LGCommonTextContext295520 = 1248232911;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010405-Context-2957-2-0
        /// 史诗魔导书
        /// </summary>
        public const int LGCommonTextContext295720 = 1377719316;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010411-Context-2959-2-0
        /// 丝绸刺绣外衣
        /// </summary>
        public const int LGCommonTextContext295920 = 948521105;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1010421-Context-2961-2-0
        /// 黄金戒指
        /// </summary>
        public const int LGCommonTextContext296120 = 897026891;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1110301-Context-3005-2-0
        /// 大师大剑
        /// </summary>
        public const int LGCommonTextContext300520 = 1827131761;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1110302-Context-3007-2-0
        /// 大师匕首
        /// </summary>
        public const int LGCommonTextContext300720 = 1981790540;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1110303-Context-3009-2-0
        /// 大师火枪
        /// </summary>
        public const int LGCommonTextContext300920 = 1603124615;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1110304-Context-3011-2-0
        /// 大师紫木法杖
        /// </summary>
        public const int LGCommonTextContext301120 = 1879702297;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1110305-Context-3013-2-0
        /// 大师魔导书
        /// </summary>
        public const int LGCommonTextContext301320 = 1664257598;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1110311-Context-3015-2-0
        /// 魔法布外衣
        /// </summary>
        public const int LGCommonTextContext301520 = 806131363;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1110321-Context-3017-2-0
        /// 白金戒指
        /// </summary>
        public const int LGCommonTextContext301720 = 2056770636;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1110401-Context-3019-2-0
        /// 龙鳞大剑
        /// </summary>
        public const int LGCommonTextContext301920 = 2098675291;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1110402-Context-3021-2-0
        /// 龙牙匕首
        /// </summary>
        public const int LGCommonTextContext302120 = 1588717647;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1110403-Context-3023-2-0
        /// 巨龙火枪
        /// </summary>
        public const int LGCommonTextContext302320 = 253337136;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1110404-Context-3025-2-0
        /// 龙息法杖
        /// </summary>
        public const int LGCommonTextContext302520 = 1522382957;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1110405-Context-3027-2-0
        /// 龙魂魔导书
        /// </summary>
        public const int LGCommonTextContext302720 = 35297082;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1110411-Context-3029-2-0
        /// 龙鳞外衣
        /// </summary>
        public const int LGCommonTextContext302920 = 564079447;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1110421-Context-3031-2-0
        /// 龙晶戒指
        /// </summary>
        public const int LGCommonTextContext303120 = 1684011291;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1120301-Context-3075-2-0
        /// 神铸大剑
        /// </summary>
        public const int LGCommonTextContext307520 = 2120160897;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1120302-Context-3077-2-0
        /// 神铸匕首
        /// </summary>
        public const int LGCommonTextContext307720 = 310438140;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1120303-Context-3079-2-0
        /// 神铸火枪
        /// </summary>
        public const int LGCommonTextContext307920 = 1536080783;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1120304-Context-3081-2-0
        /// 神铸法杖
        /// </summary>
        public const int LGCommonTextContext308120 = 1124231643;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1120305-Context-3083-2-0
        /// 神铸魔导书
        /// </summary>
        public const int LGCommonTextContext308320 = 2130130196;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1120311-Context-3085-2-0
        /// 神铸外衣
        /// </summary>
        public const int LGCommonTextContext308520 = 1738671321;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1120321-Context-3087-2-0
        /// 神铸戒指
        /// </summary>
        public const int LGCommonTextContext308720 = 999872290;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1120401-Context-3089-2-0
        /// 创世大剑
        /// </summary>
        public const int LGCommonTextContext308920 = 1883494865;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1120402-Context-3091-2-0
        /// 创世匕首
        /// </summary>
        public const int LGCommonTextContext309120 = 1201778011;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1120403-Context-3093-2-0
        /// 创世火枪
        /// </summary>
        public const int LGCommonTextContext309320 = 1550071172;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1120404-Context-3095-2-0
        /// 创世法杖
        /// </summary>
        public const int LGCommonTextContext309520 = 1034828017;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1120405-Context-3097-2-0
        /// 创世魔导书
        /// </summary>
        public const int LGCommonTextContext309720 = 277275478;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1120411-Context-3099-2-0
        /// 创世外衣
        /// </summary>
        public const int LGCommonTextContext309920 = 717003139;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-1120421-Context-3101-2-0
        /// 创世戒指
        /// </summary>
        public const int LGCommonTextContext310120 = 345195984;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-3700010-Context-3103-2-0
        /// 税收
        /// </summary>
        public const int LGCommonTextContext310320 = 1277965008;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-3760011-Context-3105-2-0
        /// 副本获取
        /// </summary>
        public const int LGCommonTextContext310520 = 72183777;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-3760411-Context-3184-2-0
        /// 金币商店（中级村庄III解锁该商品）
        /// </summary>
        public const int LGCommonTextContext318420 = 2053333314;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-876055-Context-3212-2-0
        /// 穆拉丁的望远镜
        /// </summary>
        public const int LGCommonTextContext321220 = 745521675;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-3760581-Context-3220-2-0
        /// 金币商店（高级村庄III解锁该商品）
        /// </summary>
        public const int LGCommonTextContext322020 = 114136087;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-3760751-Context-3256-2-0
        /// 金币商店（高级村庄VII解锁该商品）
        /// </summary>
        public const int LGCommonTextContext325620 = 737362535;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-876077-Context-3257-2-0
        /// 坚韧的赤岩之颚
        /// </summary>
        public const int LGCommonTextContext325720 = 570996480;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-876078-Context-3259-2-0
        /// 覆羽蛇鳞
        /// </summary>
        public const int LGCommonTextContext325920 = 1069535305;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-876079-Context-3261-2-0
        /// 海巨人的脚灰
        /// </summary>
        public const int LGCommonTextContext326120 = 1277632131;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-3760971-Context-3298-2-0
        /// 金币商店（高级村庄IX解锁该商品）
        /// </summary>
        public const int LGCommonTextContext329820 = 495198109;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-3761101-Context-3319-2-0
        /// 金币商店（无畏要塞I解锁该商品）
        /// </summary>
        public const int LGCommonTextContext331920 = 903241919;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-3761111-Context-3322-2-0
        /// 金币商店（无畏要塞IX解锁该商品）
        /// </summary>
        public const int LGCommonTextContext332220 = 1675631886;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-3761121-Context-3325-2-0
        /// 金币商店（暴风之城VIII解锁该商品）
        /// </summary>
        public const int LGCommonTextContext332520 = 1782891698;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004100-Context-3326-2-0
        /// 攻击
        /// </summary>
        public const int LGCommonTextContext332620 = 1721258815;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104100-Context-3327-2-0
        /// 攻击越高，英雄造成伤害越高
        /// </summary>
        public const int LGCommonTextContext332720 = 2006237287;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004101-Context-3328-2-0
        /// 生命
        /// </summary>
        public const int LGCommonTextContext332820 = 945450652;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104101-Context-3329-2-0
        /// 英雄可承受伤害总值
        /// </summary>
        public const int LGCommonTextContext332920 = 1108084096;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004103-Context-3330-2-0
        /// 闪避率加成
        /// </summary>
        public const int LGCommonTextContext333020 = 183578867;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104103-Context-3331-2-0
        /// 提高闪避攻击的概率
        /// </summary>
        public const int LGCommonTextContext333120 = 997597759;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004104-Context-3332-2-0
        /// 命中率加成
        /// </summary>
        public const int LGCommonTextContext333220 = 1806709710;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104104-Context-3333-2-0
        /// 提高攻击命中的概率
        /// </summary>
        public const int LGCommonTextContext333320 = 592925810;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004106-Context-3334-2-0
        /// 嘲讽率
        /// </summary>
        public const int LGCommonTextContext333420 = 658289630;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104106-Context-3335-2-0
        /// 嘲讽率越高，敌方普攻越容易选中自身
        /// </summary>
        public const int LGCommonTextContext333520 = 1408014726;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004107-Context-3336-2-0
        /// 护甲
        /// </summary>
        public const int LGCommonTextContext333620 = 304117257;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104107-Context-3337-2-0
        /// 降低英雄受到的伤害
        /// </summary>
        public const int LGCommonTextContext333720 = 340379565;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004111-Context-3338-2-0
        /// 暴击伤害加成
        /// </summary>
        public const int LGCommonTextContext333820 = 1632345178;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104111-Context-3339-2-0
        /// 造成暴击时，伤害提升比例
        /// </summary>
        public const int LGCommonTextContext333920 = 1258930026;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004112-Context-3340-2-0
        /// 攻击加成
        /// </summary>
        public const int LGCommonTextContext334020 = 739706070;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104112-Context-3341-2-0
        /// 攻击值提升比例
        /// </summary>
        public const int LGCommonTextContext334120 = 449396582;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004113-Context-3342-2-0
        /// 生命加成
        /// </summary>
        public const int LGCommonTextContext334220 = 428556353;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104113-Context-3343-2-0
        /// 生命值提升比例
        /// </summary>
        public const int LGCommonTextContext334320 = 398440421;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004114-Context-3344-2-0
        /// 护甲加成
        /// </summary>
        public const int LGCommonTextContext334420 = 1364657924;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104114-Context-3345-2-0
        /// 护甲值提升比例
        /// </summary>
        public const int LGCommonTextContext334520 = 2107054360;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004116-Context-3346-2-0
        /// 抗暴率加成
        /// </summary>
        public const int LGCommonTextContext334620 = 413084976;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104116-Context-3347-2-0
        /// 降低自身受到暴击的概率
        /// </summary>
        public const int LGCommonTextContext334720 = 739125040;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004117-Context-3348-2-0
        /// 暴击伤害减免
        /// </summary>
        public const int LGCommonTextContext334820 = 1278819863;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104117-Context-3349-2-0
        /// 受到暴击时，伤害降低比例
        /// </summary>
        public const int LGCommonTextContext334920 = 144583227;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004118-Context-3350-2-0
        /// 反击率
        /// </summary>
        public const int LGCommonTextContext335020 = 1033529217;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104118-Context-3351-2-0
        /// 受到攻击后自身进行反击的概率
        /// </summary>
        public const int LGCommonTextContext335120 = 891424145;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004119-Context-3352-2-0
        /// 反击抵抗
        /// </summary>
        public const int LGCommonTextContext335220 = 56817226;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104119-Context-3353-2-0
        /// 造成伤害时，降低对方触发反击的概率
        /// </summary>
        public const int LGCommonTextContext335320 = 914204806;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004120-Context-3354-2-0
        /// 反击伤害加成
        /// </summary>
        public const int LGCommonTextContext335420 = 116675560;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104120-Context-3355-2-0
        /// 造成反击时伤害提升比例
        /// </summary>
        public const int LGCommonTextContext335520 = 1755414888;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004121-Context-3356-2-0
        /// 反击伤害减免
        /// </summary>
        public const int LGCommonTextContext335620 = 1125490935;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104121-Context-3357-2-0
        /// 受到反击时伤害降低比例
        /// </summary>
        public const int LGCommonTextContext335720 = 949612259;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004122-Context-3358-2-0
        /// 连击率
        /// </summary>
        public const int LGCommonTextContext335820 = 625105190;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104122-Context-3359-2-0
        /// 造成攻击后额外进行普攻的概率
        /// 无法连续触发连击
        /// </summary>
        public const int LGCommonTextContext335920 = 512650298;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004123-Context-3360-2-0
        /// 连击抵抗
        /// </summary>
        public const int LGCommonTextContext336020 = 1942705740;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104123-Context-3361-2-0
        /// 受到伤害时，降低对方触发连击的概率
        /// </summary>
        public const int LGCommonTextContext336120 = 737416636;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004124-Context-3362-2-0
        /// 连击伤害加成
        /// </summary>
        public const int LGCommonTextContext336220 = 1986135989;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104124-Context-3363-2-0
        /// 造成连击时伤害提升比例
        /// </summary>
        public const int LGCommonTextContext336320 = 90852965;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004125-Context-3364-2-0
        /// 连击伤害减免
        /// </summary>
        public const int LGCommonTextContext336420 = 2105737686;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104125-Context-3365-2-0
        /// 受到连击时伤害降低比例
        /// </summary>
        public const int LGCommonTextContext336520 = 998438650;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004126-Context-3366-2-0
        /// 吸血率
        /// </summary>
        public const int LGCommonTextContext336620 = 1144157339;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104126-Context-3367-2-0
        /// 造成伤害后自身恢复伤害值血量的比例
        /// </summary>
        public const int LGCommonTextContext336720 = 1090734879;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004127-Context-3368-2-0
        /// 吸血减免
        /// </summary>
        public const int LGCommonTextContext336820 = 1241306512;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104127-Context-3369-2-0
        /// 降低自身受到伤害后对方吸血量的比例
        /// </summary>
        public const int LGCommonTextContext336920 = 1125725736;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004129-Context-3370-2-0
        /// 最终伤害加成
        /// </summary>
        public const int LGCommonTextContext337020 = 1675797939;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104129-Context-3371-2-0
        /// 造成伤害时最终伤害提升比例
        /// </summary>
        public const int LGCommonTextContext337120 = 1686558347;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004130-Context-3372-2-0
        /// 技能伤害加成
        /// </summary>
        public const int LGCommonTextContext337220 = 300334691;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104130-Context-3373-2-0
        /// 造成技能伤害时伤害提升比例
        /// </summary>
        public const int LGCommonTextContext337320 = 197273927;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004131-Context-3374-2-0
        /// 技能伤害减免
        /// </summary>
        public const int LGCommonTextContext337420 = 1427127944;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104131-Context-3375-2-0
        /// 受到技能伤害时伤害降低比例
        /// </summary>
        public const int LGCommonTextContext337520 = 171239192;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004132-Context-3376-2-0
        /// 最终伤害减免
        /// </summary>
        public const int LGCommonTextContext337620 = 75073741;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104132-Context-3377-2-0
        /// 受到伤害时最终伤害降低比例
        /// </summary>
        public const int LGCommonTextContext337720 = 1476250245;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004133-Context-3378-2-0
        /// 普攻伤害加成
        /// </summary>
        public const int LGCommonTextContext337820 = 949729254;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104133-Context-3379-2-0
        /// 造成普攻伤害时伤害提升比例
        /// </summary>
        public const int LGCommonTextContext337920 = 418210026;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004134-Context-3380-2-0
        /// 普攻伤害减免
        /// </summary>
        public const int LGCommonTextContext338020 = 1570466582;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104134-Context-3381-2-0
        /// 受到普攻伤害时伤害降低比例
        /// </summary>
        public const int LGCommonTextContext338120 = 1292484730;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004136-Context-3382-2-0
        /// 恢复加成
        /// </summary>
        public const int LGCommonTextContext338220 = 1432119266;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104136-Context-3383-2-0
        /// 提升自身受到治疗时治疗量的比例
        /// </summary>
        public const int LGCommonTextContext338320 = 582659506;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004727-Context-3384-2-0
        /// 暴击值
        /// </summary>
        public const int LGCommonTextContext338420 = 122449316;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104727-Context-3385-2-0
        /// 每提升1点，提升造成暴击的概率
        /// </summary>
        public const int LGCommonTextContext338520 = 748623372;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004728-Context-3386-2-0
        /// 抗暴值
        /// </summary>
        public const int LGCommonTextContext338620 = 413607165;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104728-Context-3387-2-0
        /// 每提升1点，降低自身受到暴击的概率
        /// </summary>
        public const int LGCommonTextContext338720 = 223623637;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004729-Context-3388-2-0
        /// 命中值
        /// </summary>
        public const int LGCommonTextContext338820 = 1897768406;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104729-Context-3389-2-0
        /// 每提升1点，提升攻击命中的概率
        /// </summary>
        public const int LGCommonTextContext338920 = 1327813018;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004730-Context-3390-2-0
        /// 闪避值
        /// </summary>
        public const int LGCommonTextContext339020 = 1975551077;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104730-Context-3391-2-0
        /// 每提升1点，提升自身闪避攻击的概率
        /// </summary>
        public const int LGCommonTextContext339120 = 1216980641;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004731-Context-3392-2-0
        /// 暴击值加成
        /// </summary>
        public const int LGCommonTextContext339220 = 168249966;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104731-Context-3393-2-0
        /// 暴击值提升比例
        /// </summary>
        public const int LGCommonTextContext339320 = 1999799030;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004732-Context-3394-2-0
        /// 抗暴值加成
        /// </summary>
        public const int LGCommonTextContext339420 = 2041606923;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104732-Context-3395-2-0
        /// 抗暴值提升比例
        /// </summary>
        public const int LGCommonTextContext339520 = 659557659;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004737-Context-3396-2-0
        /// 速度加成
        /// </summary>
        public const int LGCommonTextContext339620 = 1213819260;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104737-Context-3397-2-0
        /// 速度值提升比例
        /// </summary>
        public const int LGCommonTextContext339720 = 1655245208;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004756-Context-3398-2-0
        /// 普攻破防
        /// </summary>
        public const int LGCommonTextContext339820 = 689630717;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104756-Context-3399-2-0
        /// 当自身普攻破防低于敌方普攻格挡时，降低自身普攻伤害
        /// 最低降至60%
        /// </summary>
        public const int LGCommonTextContext339920 = 33424741;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004757-Context-3400-2-0
        /// 普攻格挡
        /// </summary>
        public const int LGCommonTextContext340020 = 765875256;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104757-Context-3401-2-0
        /// 当自身普攻格挡高于敌方普攻破防时，降低敌方普攻伤害
        /// 最低降至60%
        /// </summary>
        public const int LGCommonTextContext340120 = 796402784;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004758-Context-3402-2-0
        /// 技能破防
        /// </summary>
        public const int LGCommonTextContext340220 = 1252233357;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104758-Context-3403-2-0
        /// 当自身技能破防低于敌方技能格挡时，降低自身技能伤害
        /// 最低降至60%
        /// </summary>
        public const int LGCommonTextContext340320 = 14768309;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004759-Context-3404-2-0
        /// 技能格挡
        /// </summary>
        public const int LGCommonTextContext340420 = 1294660702;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104759-Context-3405-2-0
        /// 当自身技能格挡高于敌方技能破防时，降低敌方技能伤害
        /// 最低降至60%
        /// </summary>
        public const int LGCommonTextContext340520 = 1380069658;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004790-Context-3406-2-0
        /// 持续伤害加成
        /// </summary>
        public const int LGCommonTextContext340620 = 272948733;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104790-Context-3407-2-0
        /// 对目标造成持续伤害时，伤害提升比例
        /// </summary>
        public const int LGCommonTextContext340720 = 1721737749;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4004791-Context-3408-2-0
        /// 持续伤害减免
        /// </summary>
        public const int LGCommonTextContext340820 = 804336166;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4104791-Context-3409-2-0
        /// 受到持续伤害时，伤害减免比例
        /// </summary>
        public const int LGCommonTextContext340920 = 979265850;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200010-Context-3410-2-0
        /// 强化
        /// </summary>
        public const int LGCommonTextContext341020 = 518361607;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200011-Context-3411-2-0
        /// 强化等级{0}解锁
        /// </summary>
        public const int LGCommonTextContext341120 = 130516261;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200012-Context-3412-2-0
        /// 满级
        /// </summary>
        public const int LGCommonTextContext341220 = 1203442251;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200013-Context-3413-2-0
        /// 装备已满级
        /// </summary>
        public const int LGCommonTextContext341320 = 1201688285;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200014-Context-3414-2-0
        /// 无装备可强化
        /// </summary>
        public const int LGCommonTextContext341420 = 421991823;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200015-Context-3415-2-0
        /// 强化功能未解锁
        /// </summary>
        public const int LGCommonTextContext341520 = 1052617901;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200017-Context-3417-2-0
        /// 装备属性
        /// </summary>
        public const int LGCommonTextContext341720 = 1761378181;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200018-Context-3418-2-0
        /// 无装备
        /// </summary>
        public const int LGCommonTextContext341820 = 152490055;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200019-Context-3419-2-0
        /// 橙色装备60级解锁强化
        /// </summary>
        public const int LGCommonTextContext341920 = 1516886949;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200020-Context-3420-2-0
        /// 强化材料
        /// </summary>
        public const int LGCommonTextContext342020 = 807824377;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200021-Context-3421-2-0
        /// 装备强化
        /// </summary>
        public const int LGCommonTextContext342120 = 1187488783;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200022-Context-3422-2-0
        /// 强化等级
        /// </summary>
        public const int LGCommonTextContext342220 = 16783565;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200030-Context-3424-2-0
        /// 待售装备
        /// </summary>
        public const int LGCommonTextContext342420 = 1585365342;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200031-Context-3425-2-0
        /// 暂无装备拍卖
        /// </summary>
        public const int LGCommonTextContext342520 = 432732512;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200032-Context-3426-2-0
        /// 剩余时间：{0}
        /// </summary>
        public const int LGCommonTextContext342620 = 2052415886;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200033-Context-3427-2-0
        /// 已过期
        /// </summary>
        public const int LGCommonTextContext342720 = 1838254772;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200034-Context-3428-2-0
        /// 解锁地区{0}后开放
        /// </summary>
        public const int LGCommonTextContext342820 = 1826052934;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200035-Context-3429-2-0
        /// 无特殊词条
        /// </summary>
        public const int LGCommonTextContext342920 = 582053112;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200039-Context-3433-2-0
        /// 已过装备购买时效，无法购买
        /// </summary>
        public const int LGCommonTextContext343320 = 566738279;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200040-Context-3434-2-0
        /// 锁定
        /// </summary>
        public const int LGCommonTextContext343420 = 1149707778;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200041-Context-3435-2-0
        /// 解锁
        /// </summary>
        public const int LGCommonTextContext343520 = 1538579732;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200042-Context-3436-2-0
        /// 分解
        /// </summary>
        public const int LGCommonTextContext343620 = 1386290306;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200043-Context-3437-2-0
        /// 批量分解
        /// </summary>
        public const int LGCommonTextContext343720 = 1477064728;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200044-Context-3438-2-0
        /// 库存：{0}/{1}
        /// </summary>
        public const int LGCommonTextContext343820 = 1079482042;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200045-Context-3439-2-0
        /// 简略
        /// </summary>
        public const int LGCommonTextContext343920 = 159735068;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200046-Context-3440-2-0
        /// 详细
        /// </summary>
        public const int LGCommonTextContext344020 = 714678079;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200047-Context-3441-2-0
        /// 推荐
        /// </summary>
        public const int LGCommonTextContext344120 = 1519084637;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200048-Context-3442-2-0
        /// 图纸
        /// </summary>
        public const int LGCommonTextContext344220 = 798467655;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200049-Context-3443-2-0
        /// 全部
        /// </summary>
        public const int LGCommonTextContext344320 = 827503257;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200050-Context-3444-2-0
        /// 购买缺少的材料
        /// </summary>
        public const int LGCommonTextContext344420 = 45583174;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200051-Context-3445-2-0
        /// 合计：{0}钻石
        /// </summary>
        public const int LGCommonTextContext344520 = 1381199192;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200053-Context-3447-2-0
        /// 武器
        /// </summary>
        public const int LGCommonTextContext344720 = 1198923084;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200054-Context-3448-2-0
        /// 戒指
        /// </summary>
        public const int LGCommonTextContext344820 = 2098662630;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200056-Context-3450-2-0
        /// 优质
        /// </summary>
        public const int LGCommonTextContext345020 = 450707701;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200057-Context-3451-2-0
        /// 稀有
        /// </summary>
        public const int LGCommonTextContext345120 = 1254260523;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200058-Context-3452-2-0
        /// 史诗
        /// </summary>
        public const int LGCommonTextContext345220 = 684030285;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200059-Context-3453-2-0
        /// 传说
        /// </summary>
        public const int LGCommonTextContext345320 = 144532815;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200080-Context-3454-2-0
        /// 装备打造中
        /// </summary>
        public const int LGCommonTextContext345420 = 2052097888;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200081-Context-3455-2-0
        /// 打造成功
        /// </summary>
        public const int LGCommonTextContext345520 = 1803287858;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200082-Context-3456-2-0
        /// 点击下方空白区域关闭界面
        /// </summary>
        public const int LGCommonTextContext345620 = 1028609312;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200100-Context-3457-2-0
        /// 装备交易
        /// </summary>
        public const int LGCommonTextContext345720 = 1744135156;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200101-Context-3458-2-0
        /// 没有可供更换的装备
        /// </summary>
        public const int LGCommonTextContext345820 = 359852732;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200102-Context-3459-2-0
        /// 前往打造
        /// </summary>
        public const int LGCommonTextContext345920 = 1537597852;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200104-Context-3461-2-0
        /// 未选择
        /// </summary>
        public const int LGCommonTextContext346120 = 2121746005;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200105-Context-3462-2-0
        /// 词条详情
        /// </summary>
        public const int LGCommonTextContext346220 = 1935101909;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200106-Context-3463-2-0
        /// 正在取货
        /// </summary>
        public const int LGCommonTextContext346320 = 507882269;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200107-Context-3464-2-0
        /// 英雄职业
        /// </summary>
        public const int LGCommonTextContext346420 = 957887613;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200108-Context-3465-2-0
        /// 盾战: 使用大剑作为武器
        /// </summary>
        public const int LGCommonTextContext346520 = 2102727789;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200109-Context-3466-2-0
        /// 盗贼: 使用匕首作为武器
        /// </summary>
        public const int LGCommonTextContext346620 = 1768371037;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200110-Context-3467-2-0
        /// 猎人: 使用弓箭作为武器
        /// </summary>
        public const int LGCommonTextContext346720 = 1768285896;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200111-Context-3468-2-0
        /// 法师: 使用法杖作为武器
        /// </summary>
        public const int LGCommonTextContext346820 = 663177032;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200112-Context-3469-2-0
        /// 牧师: 使用魔导书作为武器
        /// </summary>
        public const int LGCommonTextContext346920 = 225144544;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200113-Context-3470-2-0
        /// 交易
        /// </summary>
        public const int LGCommonTextContext347020 = 1924421795;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200114-Context-3471-2-0
        /// 职业不符
        /// </summary>
        public const int LGCommonTextContext347120 = 1610774047;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200115-Context-3472-2-0
        /// 需要补货
        /// </summary>
        public const int LGCommonTextContext347220 = 1992210283;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200116-Context-3473-2-0
        /// 英雄正在集结，无法交易
        /// </summary>
        public const int LGCommonTextContext347320 = 207500023;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200117-Context-3474-2-0
        /// 战力:{0}
        /// </summary>
        public const int LGCommonTextContext347420 = 1227270051;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200118-Context-3475-2-0
        /// 财产:{0}
        /// </summary>
        public const int LGCommonTextContext347520 = 1614443831;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200119-Context-3476-2-0
        /// 随机词条
        /// </summary>
        public const int LGCommonTextContext347620 = 528273627;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16068003-Context-3478-2-0
        /// 医院算是撑起来了，可药柜空得像被洗劫过。没有药草，连最粗糙的治疗药水都调不出来。
        /// </summary>
        public const int LGCommonTextContext347820 = 1193582574;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16070003-Context-3480-2-0
        /// 我恢复得差不多了。让我去村外找药草，医院不能就这么断药。
        /// </summary>
        public const int LGCommonTextContext348020 = 2090075344;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16076003-Context-3482-2-0
        /// 旅店总算能开火了。带来美味小鱼，我就能炸出热乎的鱼排。
        /// </summary>
        public const int LGCommonTextContext348220 = 1442493252;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16076005-Context-3484-2-0
        /// 英雄们出门探索会耗尽力气，吃饱了才走得远。等旅店生意做起来，我还能准备更贵、更顶饱的新菜。
        /// </summary>
        public const int LGCommonTextContext348420 = 1860596756;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-10609403-Context-3486-2-0
        /// 我们的村庄升级之后，可以去招募更多的英雄了，
        /// </summary>
        public const int LGCommonTextContext348620 = 719690574;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16096003-Context-3488-2-0
        /// 来了两个高手，这次我们一定能打赢！
        /// </summary>
        public const int LGCommonTextContext348820 = 963564992;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000001-Context-3489-2-0
        /// 第{0}章({1}/{2})
        /// </summary>
        public const int LGCommonTextContext348920 = 521549432;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000002-Context-3490-2-0
        /// 第{0}章
        /// </summary>
        public const int LGCommonTextContext349020 = 1596393389;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000004-Context-3492-2-0
        /// 领取
        /// </summary>
        public const int LGCommonTextContext349220 = 1403494853;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000005-Context-3493-2-0
        /// 已完成
        /// </summary>
        public const int LGCommonTextContext349320 = 656766503;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000006-Context-3494-2-0
        /// 完成上一章后解锁
        /// </summary>
        public const int LGCommonTextContext349420 = 793878221;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000007-Context-3495-2-0
        /// 章节任务
        /// </summary>
        public const int LGCommonTextContext349520 = 639717403;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18162254-Context-3496-2-0
        /// 铁壁格伦碎片
        /// </summary>
        public const int LGCommonTextContext349620 = 1771422419;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18162255-Context-3497-2-0
        /// 集齐30个碎片可招募铁壁格伦,招募后碎片可用于提升英雄星级
        /// </summary>
        public const int LGCommonTextContext349720 = 1797723325;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18240083-Context-3499-2-0
        /// 决斗凭证，用于挑战用
        /// </summary>
        public const int LGCommonTextContext349920 = 1706348553;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18240085-Context-3501-2-0
        /// 竞技代币，可在竞技商店中购买道具
        /// </summary>
        public const int LGCommonTextContext350120 = 1914789489;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18240086-Context-3502-2-0
        /// 天工凿
        /// </summary>
        public const int LGCommonTextContext350220 = 154617279;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18240087-Context-3503-2-0
        /// 用于强化圣印时消耗，强化等级会自动继承在圣印部位上，不会随更换圣印丢失
        /// </summary>
        public const int LGCommonTextContext350320 = 492941165;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18252048-Context-3504-2-0
        /// 邪能核心
        /// </summary>
        public const int LGCommonTextContext350420 = 1770367488;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18252049-Context-3505-2-0
        /// 打造20级紫品图纸装备的通用材料，深渊魔物凝聚的邪能核心，散发着浓郁的黑暗能量，需击败深渊魔物才能获取。
        /// </summary>
        public const int LGCommonTextContext350520 = 247391614;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18480007-Context-3507-2-0
        /// 可以消耗能量引起藏品共鸣，提升藏品属性
        /// </summary>
        public const int LGCommonTextContext350720 = 1570079523;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18520603-Context-3508-2-0
        /// 图纸：用于打造20级紫品的盾战武器，暮光萦绕的华贵长剑。
        /// </summary>
        public const int LGCommonTextContext350820 = 2130821421;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18520623-Context-3509-2-0
        /// 图纸：用于打造20级紫品的防具，灵纹缠绕的护身战衣。
        /// </summary>
        public const int LGCommonTextContext350920 = 450571204;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18520643-Context-3510-2-0
        /// 图纸：用于打造20级紫品的饰品，秘法萦绕的玄妙指环。
        /// </summary>
        public const int LGCommonTextContext351020 = 1575004236;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18720823-Context-3511-2-0
        /// 图纸：用于打造30级橙品的防具，熔岩凝铸的魔神战衣。
        /// </summary>
        public const int LGCommonTextContext351120 = 1050868553;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-19320204-Context-3512-2-0
        /// 盾战圣印
        /// </summary>
        public const int LGCommonTextContext351220 = 1474867474;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-19340204-Context-3513-2-0
        /// 盗贼圣印
        /// </summary>
        public const int LGCommonTextContext351320 = 796566271;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-19360204-Context-3514-2-0
        /// 法师圣印
        /// </summary>
        public const int LGCommonTextContext351420 = 1285291236;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000008-Context-3515-2-0
        /// 最高星级和星级属性
        /// </summary>
        public const int LGCommonTextContext351520 = 255147715;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16078003-Context-3517-2-0
        /// 针线还能用，手艺也还在。带来兽皮和蛛丝，我能缝出披风、护带和轻甲。英雄想走得更远，就得先穿得更结实。
        /// </summary>
        public const int LGCommonTextContext351720 = 2094371031;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16080003-Context-3519-2-0
        /// 宝石碎了一地，可光还没灭。带来晶石和矿石，我能炼出戒指、项链和护符。别笑这些小玩意儿，它们能让英雄多活一场战斗。
        /// </summary>
        public const int LGCommonTextContext351920 = 143373966;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-17000001-Context-3520-2-0
        /// 成功解锁
        /// </summary>
        public const int LGCommonTextContext352020 = 1474870725;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-17000002-Context-3521-2-0
        /// 点击任意位置关闭
        /// </summary>
        public const int LGCommonTextContext352120 = 983902713;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-17001014-Context-3525-2-0
        /// 材料副本
        /// </summary>
        public const int LGCommonTextContext352520 = 886645815;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131081-Context-3528-2-0
        /// 通关{0}产出提升
        /// </summary>
        public const int LGCommonTextContext352820 = 390918587;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131082-Context-3529-2-0
        /// 产出速度已达上限
        /// </summary>
        public const int LGCommonTextContext352920 = 1354524963;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131083-Context-3530-2-0
        /// 1. 所有英雄在地图活动中均会消耗活力获得各种随机材料奖励
        /// 2. 英雄会在商店出售获得的材料,玩家可花费金币进行购买
        /// 3. 跟着主线进度的推进,挂机奖励的金币效率会不断提升
        /// 4.玩家离线时挂机奖励的金币也在累计,上限是16小时
        /// 
        /// </summary>
        public const int LGCommonTextContext353020 = 1141836228;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-92131087-Context-3534-2-0
        /// 1.所有英雄在地图活动中均会消耗活力
        /// 获得各种随机材料奖励
        /// 2.英雄会在商店出售获得的材料,
        /// 玩家可花费金币进行购买
        /// 3.跟着主线进度的推进,
        /// 挂机奖励的金币效率会不断提升
        /// 4.玩家离线时挂机奖励的金币也在累计,
        /// 上限是16小时
        /// 
        /// </summary>
        public const int LGCommonTextContext353420 = 1694371764;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-17001043-Context-3535-2-0
        /// 首充入口
        /// </summary>
        public const int LGCommonTextContext353520 = 1151860202;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000010-Context-3536-2-0
        /// 第{0}天
        /// </summary>
        public const int LGCommonTextContext353620 = 1332835743;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000012-Context-3538-2-0
        /// {0}阶
        /// </summary>
        public const int LGCommonTextContext353820 = 1645029611;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000014-Context-3540-2-0
        /// 附加属性
        /// </summary>
        public const int LGCommonTextContext354020 = 208328510;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000016-Context-3542-2-0
        /// 法师攻击
        /// </summary>
        public const int LGCommonTextContext354220 = 182932538;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000017-Context-3543-2-0
        /// 法师护甲
        /// </summary>
        public const int LGCommonTextContext354320 = 2055475540;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000018-Context-3544-2-0
        /// 法师生命
        /// </summary>
        public const int LGCommonTextContext354420 = 1467060054;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18240042-Context-3545-2-0
        /// 传说万能碎片
        /// </summary>
        public const int LGCommonTextContext354520 = 110722506;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18240043-Context-3546-2-0
        /// 传说英雄升星时，可使用传说万能碎片替代英雄碎片
        /// </summary>
        public const int LGCommonTextContext354620 = 1418679570;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18218004-Context-3547-2-0
        /// 宠物饲料
        /// </summary>
        public const int LGCommonTextContext354720 = 610937023;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18218005-Context-3548-2-0
        /// 宠物升级所需的道具
        /// </summary>
        public const int LGCommonTextContext354820 = 445004735;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18210012-Context-3549-2-0
        /// 6星传说宠物蛋
        /// </summary>
        public const int LGCommonTextContext354920 = 527886884;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18210013-Context-3550-2-0
        /// 6星宠物蛋，使用后可获得星级必定为6星的随机传说品质宠物
        /// </summary>
        public const int LGCommonTextContext355020 = 2087931211;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000019-Context-3551-2-0
        /// 品阶:
        /// </summary>
        public const int LGCommonTextContext355120 = 624681313;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-17001019-Context-3553-2-0
        /// 日常任务
        /// </summary>
        public const int LGCommonTextContext355320 = 1825565475;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000201-Context-3554-2-0
        /// 下次刷新:{0}
        /// </summary>
        public const int LGCommonTextContext355420 = 1815648135;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000202-Context-3555-2-0
        /// 活跃积分
        /// </summary>
        public const int LGCommonTextContext355520 = 756816255;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000203-Context-3556-2-0
        /// 用于领取日常任务宝箱奖励，完成日常任务可获得
        /// </summary>
        public const int LGCommonTextContext355620 = 56412015;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-17001018-Context-3557-2-0
        /// 七日签到
        /// </summary>
        public const int LGCommonTextContext355720 = 1610232934;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000302-Context-3559-2-0
        /// 明日可领取
        /// </summary>
        public const int LGCommonTextContext355920 = 1060867486;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18000303-Context-3560-2-0
        /// 奖励已全部领取
        /// </summary>
        public const int LGCommonTextContext356020 = 2024152935;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400001-Context-3562-2-0
        /// 活动规则
        /// </summary>
        public const int LGCommonTextContext356220 = 1873878700;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400002-Context-3563-2-0
        /// 1. 活动前5天，每天会解锁3种类型的任务；
        /// 2. 活动期间完成每条任务即可获得积分奖励和道具奖励；
        /// 3. 累计积分可领取积分进度奖励，充值金额达到后可额外解锁每档积分进度奖励中的传说级英雄碎片；
        /// 4. 活动结束后，未领取的奖励将通过邮件发送。
        /// </summary>
        public const int LGCommonTextContext356320 = 302129504;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400003-Context-3564-2-0
        /// 充值可获得更多的奖励
        /// </summary>
        public const int LGCommonTextContext356420 = 562644956;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400004-Context-3565-2-0
        /// 每日登录
        /// </summary>
        public const int LGCommonTextContext356520 = 1379753392;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400005-Context-3566-2-0
        /// 圣印之塔
        /// </summary>
        public const int LGCommonTextContext356620 = 713443964;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400006-Context-3567-2-0
        /// 资源采集
        /// </summary>
        public const int LGCommonTextContext356720 = 197661928;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400008-Context-3569-2-0
        /// 领地等级
        /// </summary>
        public const int LGCommonTextContext356920 = 1979754280;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400009-Context-3570-2-0
        /// 竞技场
        /// </summary>
        public const int LGCommonTextContext357020 = 887756447;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400010-Context-3571-2-0
        /// 藏品等级
        /// </summary>
        public const int LGCommonTextContext357120 = 580173982;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400011-Context-3572-2-0
        /// 藏品品质
        /// </summary>
        public const int LGCommonTextContext357220 = 377482334;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400012-Context-3573-2-0
        /// 圣印替换
        /// </summary>
        public const int LGCommonTextContext357320 = 1540190902;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400013-Context-3574-2-0
        /// 资源抢夺
        /// </summary>
        public const int LGCommonTextContext357420 = 2123577598;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400015-Context-3576-2-0
        /// 英雄升星
        /// </summary>
        public const int LGCommonTextContext357620 = 1881138862;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400016-Context-3577-2-0
        /// 英雄装备
        /// </summary>
        public const int LGCommonTextContext357720 = 1408994790;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400017-Context-3578-2-0
        /// 集结通关
        /// </summary>
        public const int LGCommonTextContext357820 = 661110414;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400018-Context-3579-2-0
        /// 佣兵升级
        /// </summary>
        public const int LGCommonTextContext357920 = 1532816958;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400019-Context-3580-2-0
        /// 活动
        /// </summary>
        public const int LGCommonTextContext358020 = 1394260019;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400020-Context-3581-2-0
        /// 完成任务可获得
        /// </summary>
        public const int LGCommonTextContext358120 = 1232356616;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400021-Context-3582-2-0
        /// 天数
        /// </summary>
        public const int LGCommonTextContext358220 = 1996287444;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400022-Context-3583-2-0
        /// 本日可获取积分
        /// </summary>
        public const int LGCommonTextContext358320 = 2033635296;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400024-Context-3585-2-0
        /// 活动第{0}日即可解锁当前任务
        /// </summary>
        public const int LGCommonTextContext358520 = 1544516688;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400025-Context-3586-2-0
        /// 已领取
        /// </summary>
        public const int LGCommonTextContext358620 = 697348932;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400028-Context-3589-2-0
        /// 任务目标尚未达成！
        /// </summary>
        public const int LGCommonTextContext358920 = 1008521144;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400029-Context-3590-2-0
        /// 积分奖励
        /// </summary>
        public const int LGCommonTextContext359020 = 1509995111;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400030-Context-3591-2-0
        /// 充值可获得更多的奖励（已充：&lt;color=#ff2b2b&gt;{0}元&lt;/color&gt;）
        /// </summary>
        public const int LGCommonTextContext359120 = 1307970250;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400031-Context-3592-2-0
        /// 充值{0}元
        /// </summary>
        public const int LGCommonTextContext359220 = 396780706;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400032-Context-3593-2-0
        /// 积分{0}可领取 ({1}/{0})
        /// </summary>
        public const int LGCommonTextContext359320 = 1362980098;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400033-Context-3594-2-0
        /// 活动已过期
        /// </summary>
        public const int LGCommonTextContext359420 = 1090094698;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400034-Context-3595-2-0
        /// 成长试炼
        /// </summary>
        public const int LGCommonTextContext359520 = 1498363706;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400040-Context-3596-2-0
        /// 史诗万能碎片
        /// </summary>
        public const int LGCommonTextContext359620 = 1074267318;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400041-Context-3597-2-0
        /// 史诗英雄升星时，可使用史诗万能碎片替代英雄碎片
        /// </summary>
        public const int LGCommonTextContext359720 = 741784240;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400042-Context-3598-2-0
        /// 佣兵经验
        /// </summary>
        public const int LGCommonTextContext359820 = 1400662;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400043-Context-3599-2-0
        /// 用于提升佣兵等级的道具，可在秘境中获取
        /// </summary>
        public const int LGCommonTextContext359920 = 1878691972;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400044-Context-3600-2-0
        /// 成长试炼积分
        /// </summary>
        public const int LGCommonTextContext360020 = 1505782228;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400045-Context-3601-2-0
        /// 累计成长试炼积分可领取活动进度宝箱奖励
        /// </summary>
        public const int LGCommonTextContext360120 = 1437547906;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400048-Context-3604-2-0
        /// 木材
        /// </summary>
        public const int LGCommonTextContext360420 = 907454132;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400049-Context-3605-2-0
        /// 升级领地的核心资源，领地采集获取
        /// </summary>
        public const int LGCommonTextContext360520 = 2080492578;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400050-Context-3606-2-0
        /// 圣光骑士碎片
        /// </summary>
        public const int LGCommonTextContext360620 = 1723299741;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400051-Context-3607-2-0
        /// 集齐10个碎片可招募圣光骑士,招募后碎片可用于提升英雄星级
        /// </summary>
        public const int LGCommonTextContext360720 = 1825103819;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400052-Context-3608-2-0
        /// 强袭牧师碎片
        /// </summary>
        public const int LGCommonTextContext360820 = 1873251789;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18400053-Context-3609-2-0
        /// 集齐10个碎片可招募强袭牧师,招募后碎片可用于提升英雄星级
        /// </summary>
        public const int LGCommonTextContext360920 = 1094393647;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200120-Context-3613-2-0
        /// 材料不足
        /// </summary>
        public const int LGCommonTextContext361320 = 69030376;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200121-Context-3614-2-0
        /// 英雄正在休息，稍后会自动前往
        /// </summary>
        public const int LGCommonTextContext361420 = 1138702692;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-4200122-Context-3615-2-0
        /// 英雄正在治疗，稍后会自动前往
        /// </summary>
        public const int LGCommonTextContext361520 = 1300820000;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500002-Context-3617-2-0
        /// 试炼
        /// </summary>
        public const int LGCommonTextContext361720 = 1745281617;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500003-Context-3618-2-0
        /// 完成章节任务15-1
        /// </summary>
        public const int LGCommonTextContext361820 = 1175270613;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500004-Context-3619-2-0
        /// 未上榜
        /// </summary>
        public const int LGCommonTextContext361920 = 97564617;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500005-Context-3620-2-0
        /// 我的排名: {0}
        /// </summary>
        public const int LGCommonTextContext362020 = 338084456;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500006-Context-3621-2-0
        /// 排名:{0}名   {1}
        /// </summary>
        public const int LGCommonTextContext362120 = 502205228;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500007-Context-3622-2-0
        /// 胜利+{0}
        /// </summary>
        public const int LGCommonTextContext362220 = 217058072;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500008-Context-3623-2-0
        /// 机器人无法查看
        /// </summary>
        public const int LGCommonTextContext362320 = 1100327116;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500009-Context-3624-2-0
        /// 挑战次数不足
        /// </summary>
        public const int LGCommonTextContext362420 = 1449131984;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500010-Context-3625-2-0
        /// 次数已满
        /// </summary>
        public const int LGCommonTextContext362520 = 268644613;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500011-Context-3626-2-0
        /// 是否消耗{0}{1}购买决斗凭证
        /// </summary>
        public const int LGCommonTextContext362620 = 1105025809;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500012-Context-3627-2-0
        /// 剩余次数: {0}
        /// </summary>
        public const int LGCommonTextContext362720 = 270614357;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500013-Context-3628-2-0
        /// 操作失败，请检查余额、次数或刷新后重试
        /// </summary>
        public const int LGCommonTextContext362820 = 951072017;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500014-Context-3629-2-0
        /// 竞技场结算时间,不能进行战斗
        /// </summary>
        public const int LGCommonTextContext362920 = 68966349;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500015-Context-3630-2-0
        /// 今日购买次数已达上限
        /// </summary>
        public const int LGCommonTextContext363020 = 2027074030;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500016-Context-3631-2-0
        /// 请选择英雄
        /// </summary>
        public const int LGCommonTextContext363120 = 1054415622;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500017-Context-3632-2-0
        /// 挑战成功
        /// </summary>
        public const int LGCommonTextContext363220 = 2072739190;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500018-Context-3633-2-0
        /// 挑战失败
        /// </summary>
        public const int LGCommonTextContext363320 = 1810135070;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500019-Context-3634-2-0
        /// 历史排名提升 {0} +{1}
        /// </summary>
        public const int LGCommonTextContext363420 = 1506288510;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500020-Context-3635-2-0
        /// 每日奖励将在{0}后发放
        /// 每日结算前十分钟无法进行挑战
        /// </summary>
        public const int LGCommonTextContext363520 = 348565781;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500021-Context-3636-2-0
        /// 排名奖励将在{0}后发放
        /// 每日结算前十分钟无法进行挑战
        /// </summary>
        public const int LGCommonTextContext363620 = 1860064889;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500022-Context-3637-2-0
        /// 第{0}~{1}名
        /// </summary>
        public const int LGCommonTextContext363720 = 10249821;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500023-Context-3638-2-0
        /// 剩余兑换: {0}
        /// </summary>
        public const int LGCommonTextContext363820 = 973866033;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500024-Context-3639-2-0
        /// 我
        /// </summary>
        public const int LGCommonTextContext363920 = 185514149;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500025-Context-3640-2-0
        /// 敬请期待
        /// </summary>
        public const int LGCommonTextContext364020 = 1039028680;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500026-Context-3641-2-0
        /// {0}回合
        /// </summary>
        public const int LGCommonTextContext364120 = 135624972;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500027-Context-3642-2-0
        /// 战报播放失败，请重新进入
        /// </summary>
        public const int LGCommonTextContext364220 = 993567720;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500030-Context-3645-2-0
        /// 更稀有的共鸣石，藏品共鸣等级达到一定阶段后，引起共鸣需要此类共鸣石
        /// </summary>
        public const int LGCommonTextContext364520 = 1360326601;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500031-Context-3646-2-0
        /// 道具不足
        /// </summary>
        public const int LGCommonTextContext364620 = 448136309;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500033-Context-3648-2-0
        /// 竞技场数据已更新，请重新确认
        /// </summary>
        public const int LGCommonTextContext364820 = 1217938109;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-18500034-Context-3649-2-0
        /// 请先完成当前战斗结算
        /// </summary>
        public const int LGCommonTextContext364920 = 946662761;
        /// <summary>
        /// LG-CommonTextConfig-CommonText-16098003-Context-3651-2-0
        /// 我们终于抵达西部旷野。这里聚集着来自各地的强大村落，商路与战旗遍布荒原。想在这片土地立足，光靠勇气远远不够。
        /// </summary>
        public const int LGCommonTextContext365120 = 440550274;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1250101-Description-3-7-0
        /// 随机对一名敌人造成攻击*&lt;color=#206100&gt;100%&lt;/color&gt;的伤害，自身每拥有一层&lt;color=#206100&gt; &lt;a href=Buff_9&gt;坚固&lt;/a&gt; &lt;/color&gt;，该技能伤害提高&lt;color=#206100&gt;8%&lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription370 = 538348819;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1250102-Description-4-7-0
        /// 每次受到伤害时，有&lt;color=#206100&gt;15%&lt;/color&gt;概率为自身添加1层3回合&lt;color=#206100&gt; &lt;a href=Buff_9&gt;坚固&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription470 = 1989614591;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1250103-Description-5-7-0
        /// 进入战斗后，护甲提升&lt;color=#206100&gt;10%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription570 = 1236488575;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1250202-Description-6-7-0
        /// 概率提升至&lt;color=#206100&gt;25%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription670 = 1468747292;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1250201-Description-7-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;110%&lt;/color&gt;，技能伤害提高至&lt;color=#206100&gt;10%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription770 = 1521858394;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1250203-Description-8-7-0
        /// 护甲提升至&lt;color=#206100&gt;15%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription870 = 551960601;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1250301-Description-10-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;120%&lt;/color&gt;，技能伤害提高至&lt;color=#206100&gt;12%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription1070 = 1805917375;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1250303-Description-11-7-0
        /// 护甲提升至&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription1170 = 1110200142;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1250401-Description-12-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;133%&lt;/color&gt;，技能伤害提高至&lt;color=#206100&gt;15%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription1270 = 780528506;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1260101-Description-13-7-0
        /// 随机对一名敌人造成攻击*&lt;color=#206100&gt;110%&lt;/color&gt;的伤害，自身血量每低于最大生命值10%，该技能伤害提高&lt;color=#206100&gt;8%&lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription1370 = 81660419;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1260102-Description-14-7-0
        /// 当自身血量低于50%时，吸血率提升&lt;color=#206100&gt;18%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription1470 = 1650873413;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1260202-Description-16-7-0
        /// 吸血率提升至&lt;color=#206100&gt;22%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription1670 = 672336556;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1260201-Description-17-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;124%&lt;/color&gt;，技能伤害提高至&lt;color=#206100&gt;9%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription1770 = 1867722260;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1260302-Description-19-7-0
        /// 吸血率提升至&lt;color=#206100&gt;28%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription1970 = 78539564;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1260301-Description-20-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;140%&lt;/color&gt;，技能伤害提高至&lt;color=#206100&gt;10%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription2070 = 1737578919;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1260401-Description-22-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;158%&lt;/color&gt;，技能伤害提高至&lt;color=#206100&gt;12%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription2270 = 2041249058;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1270101-Description-23-7-0
        /// 1回合内自身嘲讽率提升&lt;color=#206100&gt;33%&lt;/color&gt;，反击率提升&lt;color=#206100&gt;22%&lt;/color&gt;，并立即进行1次普攻，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription2370 = 533603353;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1270102-Description-24-7-0
        /// 每进行2次反击，自身回复攻击*&lt;color=#206100&gt;80%&lt;/color&gt;生命值
        /// </summary>
        public const int LGHeroAbilityDescription2470 = 562000091;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1270202-Description-26-7-0
        /// 回复攻击*&lt;color=#206100&gt;90%&lt;/color&gt;生命值
        /// </summary>
        public const int LGHeroAbilityDescription2670 = 862750706;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1270201-Description-27-7-0
        /// 嘲讽率提升至&lt;color=#206100&gt;37%&lt;/color&gt;，反击率提升至&lt;color=#206100&gt;25%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription2770 = 23339846;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1270302-Description-29-7-0
        /// 回复攻击*&lt;color=#206100&gt;105%&lt;/color&gt;生命值
        /// </summary>
        public const int LGHeroAbilityDescription2970 = 1741897238;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1270301-Description-30-7-0
        /// 嘲讽率提升至&lt;color=#206100&gt;42%&lt;/color&gt;，反击率提升至&lt;color=#206100&gt;28%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription3070 = 421020367;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1270401-Description-32-7-0
        /// 嘲讽率提升至&lt;color=#206100&gt;48%&lt;/color&gt;，反击率提升至&lt;color=#206100&gt;35%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription3270 = 1837065522;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1280101-Description-33-7-0
        /// 随机对一名敌人造成攻击*&lt;color=#206100&gt;120%&lt;/color&gt;的伤害，并对敌人附加1层2回合&lt;color=#206100&gt; &lt;a href=Buff_3&gt;破甲&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription3370 = 1425987663;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1280102-Description-34-7-0
        /// 在受到持有&lt;color=#206100&gt; &lt;a href=Buff_3&gt;破甲&lt;/a&gt; &lt;/color&gt;的敌人造成的伤害时，伤害减免提升&lt;color=#206100&gt;15%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription3470 = 116694417;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1280202-Description-36-7-0
        /// 伤害减免提升至&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription3670 = 691293104;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1280201-Description-37-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;138%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription3770 = 231803904;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1280302-Description-39-7-0
        /// 伤害减免提升至&lt;color=#206100&gt;25%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription3970 = 1021262832;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1280301-Description-40-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;160%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription4070 = 846002847;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1280401-Description-42-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;185%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription4270 = 836221666;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1290101-Description-43-7-0
        /// 本回合连击率提升&lt;color=#206100&gt;25%&lt;/color&gt;，并立即进行一次普攻，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription4370 = 1344520217;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1290102-Description-44-7-0
        /// 每造成一次连击伤害时，提升自身连击率&lt;color=#206100&gt;5%&lt;/color&gt;，持续2回合，可叠加3层
        /// </summary>
        public const int LGHeroAbilityDescription4470 = 500668307;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1290103-Description-45-7-0
        /// 进入战斗后，攻击力提升&lt;color=#206100&gt;10%&lt;/color&gt;，速度提升8%
        /// </summary>
        public const int LGHeroAbilityDescription4570 = 1085823613;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1290202-Description-46-7-0
        /// 连击率提升至&lt;color=#206100&gt;8%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription4670 = 2145957298;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1290201-Description-47-7-0
        /// 连击率提升至&lt;color=#206100&gt;30%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription4770 = 1846294398;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1290203-Description-48-7-0
        /// 攻击力提升至&lt;color=#206100&gt;15%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription4870 = 1257368897;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1290302-Description-49-7-0
        /// 连击率提升至&lt;color=#206100&gt;12%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription4970 = 1043986446;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1290301-Description-50-7-0
        /// 连击率提升至&lt;color=#206100&gt;35%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription5070 = 1876588671;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1290303-Description-51-7-0
        /// 攻击力提升至&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription5170 = 1546864126;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1290401-Description-52-7-0
        /// 连击率提升至&lt;color=#206100&gt;40%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription5270 = 1351233674;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1300101-Description-53-7-0
        /// 对随机一名敌方造成攻击*&lt;color=#206100&gt;175%&lt;/color&gt;伤害并施加1层2回合&lt;color=#206100&gt; &lt;a href=Buff_13&gt;标记&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription5370 = 140825670;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1300102-Description-54-7-0
        /// 对&lt;color=#206100&gt; &lt;a href=Buff_13&gt;标记&lt;/a&gt; &lt;/color&gt;敌人造成直接伤害时，自身攻击提升&lt;color=#206100&gt;12%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription5470 = 1893974464;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1300202-Description-56-7-0
        /// 攻击提升至&lt;color=#206100&gt;16%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription5670 = 1101200069;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1300201-Description-57-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;200%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription5770 = 1576068017;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1300302-Description-59-7-0
        /// 攻击提升至&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription5970 = 1025184541;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1300301-Description-60-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;225%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription6070 = 800033866;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1300401-Description-62-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;250%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription6270 = 1507379323;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1310101-Description-63-7-0
        /// 对敌方血量百分比最低目标造成攻击*&lt;color=#206100&gt;175%&lt;/color&gt;伤害,冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription6370 = 1403377364;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1310102-Description-64-7-0
        /// 对满血目标造成直接伤害时，伤害提升&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription6470 = 1696200766;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1310202-Description-66-7-0
        /// 伤害提升至&lt;color=#206100&gt;25%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription6670 = 2129733531;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1310302-Description-69-7-0
        /// 伤害提升至&lt;color=#206100&gt;30%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription6970 = 1631827863;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1320101-Description-73-7-0
        /// 对敌方血量百分比最低的目标造成2次攻击*&lt;color=#206100&gt;95%&lt;/color&gt;伤害，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription7370 = 642573174;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1320102-Description-74-7-0
        /// 若击杀敌人，则有35%概率立即获得1层&lt;color=#206100&gt; &lt;a href=Buff_14&gt;涌动&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription7470 = 1678800440;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1320202-Description-76-7-0
        /// 概率提升至&lt;color=#206100&gt;40%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription7670 = 131959861;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1320201-Description-77-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;110%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription7770 = 191860105;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1320302-Description-79-7-0
        /// 概率提升至&lt;color=#206100&gt;50%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription7970 = 1225923957;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1320301-Description-80-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;125%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription8070 = 375860462;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1320401-Description-82-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;145%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription8270 = 701096687;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1330101-Description-83-7-0
        /// 对随机一名目标造成攻击*&lt;color=#206100&gt;160%&lt;/color&gt;伤害，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription8370 = 1988471152;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1330102-Description-84-7-0
        /// 自身血量低于50%时，伤害提升&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription8470 = 1296483034;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1330103-Description-85-7-0
        /// 进入战斗后，攻击力提升&lt;color=#206100&gt;8%&lt;/color&gt;，暴击伤害提升&lt;color=#206100&gt;15%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription8570 = 562995088;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1330201-Description-87-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;175%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription8770 = 657411135;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1330203-Description-88-7-0
        /// 攻击提升至&lt;color=#206100&gt;12%&lt;/color&gt;，暴击伤害提升至&lt;color=#206100&gt;30%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription8870 = 264658696;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1330302-Description-89-7-0
        /// 伤害提升至&lt;color=#206100&gt;35%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription8970 = 1165400219;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1330301-Description-90-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;195%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription9070 = 2083812334;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1330303-Description-91-7-0
        /// 攻击提升至&lt;color=#206100&gt;15%&lt;/color&gt;，暴击伤害提升至&lt;color=#206100&gt;50%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription9170 = 617736187;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1330401-Description-92-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;215%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription9270 = 683704103;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1340101-Description-93-7-0
        /// 对随机一个目标连续造成3次攻击*&lt;color=#206100&gt;60%&lt;/color&gt;伤害，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription9370 = 1130442582;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1340102-Description-94-7-0
        /// 每造成3次伤害，有&lt;color=#206100&gt;30%&lt;/color&gt;概率获得1层3回合&lt;color=#206100&gt; &lt;a href=Buff_7&gt;会心&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription9470 = 358829376;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1340202-Description-96-7-0
        /// 概率提升至&lt;color=#206100&gt;35%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription9670 = 142063205;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1340201-Description-97-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;65%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription9770 = 1097209985;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1340302-Description-99-7-0
        /// 概率提升至&lt;color=#206100&gt;40%&lt;/color&gt;，触发次数降低至&lt;color=#206100&gt;2&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription9970 = 2086518861;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1340301-Description-100-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;75%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription10070 = 2043119925;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1340401-Description-102-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;85%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription10270 = 1289065894;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1350101-Description-103-7-0
        /// 对随机一名目标造成攻击*&lt;color=#206100&gt;175%&lt;/color&gt;伤害，且该次伤害暴击率提升50%，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription10370 = 590576269;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1350102-Description-104-7-0
        /// 对目标造成暴击伤害时，有&lt;color=#206100&gt;25%&lt;/color&gt;概率施加1层3回合&lt;color=#206100&gt; &lt;a href=Buff_3&gt;破甲&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription10470 = 807948313;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1360101-Description-113-7-0
        /// 对一名随机敌人造成攻击*&lt;color=#206100&gt;190%&lt;/color&gt;伤害并施加1层2回合&lt;color=#206100&gt; &lt;a href=Buff_13&gt;标记&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription11370 = 1330066581;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1360102-Description-114-7-0
        /// 对&lt;color=#206100&gt; &lt;a href=Buff_13&gt;标记&lt;/a&gt; &lt;/color&gt;敌人造成暴击时，暴击伤害提升&lt;color=#206100&gt;25%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription11470 = 1558980753;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1360202-Description-116-7-0
        /// 暴击伤害提升至&lt;color=#206100&gt;35%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription11670 = 1321234998;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1360201-Description-117-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;220%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription11770 = 1875020704;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1360302-Description-119-7-0
        /// 暴击伤害提升至&lt;color=#206100&gt;50%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription11970 = 953530976;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1360301-Description-120-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;255%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription12070 = 1590306177;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1360401-Description-122-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;290%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription12270 = 593754326;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1370101-Description-123-7-0
        /// 随机选取2名敌人，造成1次攻击*&lt;color=#206100&gt;85%&lt;/color&gt;伤害。且有&lt;color=#206100&gt;25%&lt;/color&gt;概率对目标添加一层&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription12370 = 280355229;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1370102-Description-124-7-0
        /// 对持有&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;敌人造成直接伤害时，伤害提升&lt;color=#206100&gt;12%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription12470 = 1063832029;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1370103-Description-125-7-0
        /// 进入战斗后，攻击力提升&lt;color=#206100&gt;12%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription12570 = 995923289;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1370202-Description-126-7-0
        /// 伤害提升至&lt;color=#206100&gt;16%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription12670 = 969357390;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1370201-Description-127-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;95%&lt;/color&gt;，概率提升至&lt;color=#206100&gt;30%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription12770 = 483866524;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1370301-Description-130-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;105%&lt;/color&gt;，概率提升至&lt;color=#206100&gt;35%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription13070 = 1303719091;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1370303-Description-131-7-0
        /// 攻击提升至&lt;color=#206100&gt;25%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription13170 = 1121676370;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1370401-Description-132-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;115%&lt;/color&gt;，概率提升至&lt;color=#206100&gt;40%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription13270 = 2077400680;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1380101-Description-133-7-0
        /// 随机选取敌方至多3个目标造成1次攻击*&lt;color=#206100&gt;65%&lt;/color&gt;伤害，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription13370 = 1336580981;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1380102-Description-134-7-0
        /// 每累计造成3次直接伤害，自身有&lt;color=#206100&gt;30%&lt;/color&gt;概率获得1层3回合&lt;color=#206100&gt; &lt;a href=Buff_6&gt;鼓舞&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription13470 = 72053661;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1380202-Description-136-7-0
        /// 概率提升至&lt;color=#206100&gt;36%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription13670 = 13788726;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1380201-Description-137-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;72%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription13770 = 971391948;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1380302-Description-139-7-0
        /// 概率提升至&lt;color=#206100&gt;45%&lt;/color&gt;，触发次数降低至&lt;color=#206100&gt;2&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription13970 = 552903732;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1380301-Description-140-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;82%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription14070 = 1855621853;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1380401-Description-142-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;95%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription14270 = 972517534;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1390101-Description-143-7-0
        /// 随机选取3名敌方造成攻击*&lt;color=#206100&gt;90%&lt;/color&gt;伤害。若此次攻击时自身持有5层&lt;color=#206100&gt; &lt;a href=Buff_12&gt;充能&lt;/a&gt; &lt;/color&gt;，则清空&lt;color=#206100&gt; &lt;a href=Buff_12&gt;充能&lt;/a&gt; &lt;/color&gt;，且攻击附带有15%概率施加&lt;color=#206100&gt; &lt;a href=Buff_4&gt;冻结&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription14370 = 369017285;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1390102-Description-144-7-0
        /// 战斗开始时，自身获得3层&lt;color=#206100&gt; &lt;a href=Buff_12&gt;充能&lt;/a&gt; &lt;/color&gt;。每次受到伤害时，有&lt;color=#206100&gt;30%&lt;/color&gt;概率获得1层&lt;color=#206100&gt; &lt;a href=Buff_12&gt;充能&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription14470 = 961475169;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1390201-Description-147-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;105%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription14770 = 1771987008;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1390302-Description-149-7-0
        /// 战斗开始额外获得1层&lt;color=#206100&gt; &lt;a href=Buff_12&gt;充能&lt;/a&gt; &lt;/color&gt;，概率提升至&lt;color=#206100&gt;45%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription14970 = 518503044;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1390301-Description-150-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;118%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription15070 = 6543547;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1390401-Description-152-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;132%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription15270 = 7683268;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1400101-Description-153-7-0
        /// 选取敌方全体并造成攻击*&lt;color=#206100&gt;45%&lt;/color&gt;伤害，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription15370 = 1346118352;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1400102-Description-154-7-0
        /// 对目标造成普攻伤害时，有&lt;color=#206100&gt;30%&lt;/color&gt;概率施加1层3回合&lt;color=#206100&gt; &lt;a href=Buff_3&gt;破甲&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription15470 = 368949588;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1400201-Description-157-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;50%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription15770 = 1546025573;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1400301-Description-160-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;60%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription16070 = 1384389632;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1400401-Description-162-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;70%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription16270 = 190028835;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1410101-Description-163-7-0
        /// 选取友方1名生命值百分比最低的单位为目标，回复攻击*&lt;color=#206100&gt;100%&lt;/color&gt;的生命值,冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription16370 = 2108868076;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1410102-Description-164-7-0
        /// 治疗友方后，目标下一次造成直接伤害提升&lt;color=#206100&gt;15%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription16470 = 955768892;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1410103-Description-165-7-0
        /// 进入战斗后，治疗加成提升&lt;color=#206100&gt;10%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription16570 = 1303410768;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1410202-Description-166-7-0
        /// 伤害提升至&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription16670 = 1185732243;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1410201-Description-167-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;110%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription16770 = 736683613;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1410203-Description-168-7-0
        /// 治疗加成提升至&lt;color=#206100&gt;15%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription16870 = 44652758;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1410301-Description-170-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;120%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription17070 = 1642046926;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1410303-Description-171-7-0
        /// 治疗加成提升至&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription17170 = 327249671;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1410401-Description-172-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;130%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription17270 = 826164537;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1420101-Description-173-7-0
        /// 选取友方1名生命值百分比最低的单位为目标，回复攻击*&lt;color=#206100&gt;110%&lt;/color&gt;的生命值，并附带1层&lt;color=#206100&gt;1&lt;/color&gt;回合&lt;color=#206100&gt; &lt;a href=Buff_11&gt;自愈&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription17370 = 1444102880;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1420102-Description-174-7-0
        /// 释放技能后有&lt;color=#206100&gt;25%&lt;/color&gt;概率对自身也施加1层1回合&lt;color=#206100&gt; &lt;a href=Buff_11&gt;自愈&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription17470 = 1671564016;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1420201-Description-177-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;125%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_11&gt;自愈&lt;/a&gt; &lt;/color&gt;提升至&lt;color=#206100&gt;2&lt;/color&gt;回合&lt;color=#206100&gt;
        /// </summary>
        public const int LGHeroAbilityDescription17770 = 840618529;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1420302-Description-179-7-0
        /// 概率提升至&lt;color=#206100&gt;45%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_11&gt;自愈&lt;/a&gt; &lt;/color&gt;提升至&lt;color=#206100&gt;2&lt;/color&gt;回合&lt;color=#206100&gt;
        /// </summary>
        public const int LGHeroAbilityDescription17970 = 868999841;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1420301-Description-180-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;140%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription18070 = 1380021724;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1420401-Description-182-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;160%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_11&gt;自愈&lt;/a&gt; &lt;/color&gt;提升至&lt;color=#206100&gt;3&lt;/color&gt;回合&lt;color=#206100&gt;
        /// </summary>
        public const int LGHeroAbilityDescription18270 = 270186275;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1430101-Description-183-7-0
        /// 选取友方2名生命值百分比最低的单位为目标，回复攻击*&lt;color=#206100&gt;75%&lt;/color&gt;的生命值，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription18370 = 885777140;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1430102-Description-184-7-0
        /// 治疗友方后，接下来1回合内友方吸血率提升&lt;color=#206100&gt;12%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription18470 = 23497120;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1430202-Description-186-7-0
        /// 吸血率提升至&lt;color=#206100&gt;18%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription18670 = 164276971;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1430201-Description-187-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;85%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription18770 = 694639665;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1430302-Description-189-7-0
        /// 效果提升至&lt;color=#206100&gt;2&lt;/color&gt;回合，吸血率提升至&lt;color=#206100&gt;25%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription18970 = 995073285;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1430301-Description-190-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;95%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription19070 = 1305890294;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1430401-Description-192-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;105%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription19270 = 206717677;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1440101-Description-193-7-0
        /// 选取友方1名生命值百分比最低的单位为目标，回复攻击*&lt;color=#206100&gt;120%&lt;/color&gt;的生命值。并为其提供持续3回合攻击*&lt;color=#206100&gt;80%&lt;/color&gt;的&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription19370 = 604237240;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1440102-Description-194-7-0
        /// 治疗友方时，有&lt;color=#206100&gt;30%&lt;/color&gt;概率为其添加1层3回合&lt;color=#206100&gt; &lt;a href=Buff_6&gt;鼓舞&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription19470 = 1920068860;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1440201-Description-197-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;135%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;90%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription19770 = 1968347933;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1440301-Description-200-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;150%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;105%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription20070 = 1894107243;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1440401-Description-202-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;165%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;125%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription20270 = 2042183500;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1450101-Description-203-7-0
        /// 为自身添加攻击*&lt;color=#206100&gt;220%&lt;/color&gt;的&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;，持续2回合。并立即进行1次普攻
        /// </summary>
        public const int LGHeroAbilityDescription20370 = 1943937899;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1450102-Description-204-7-0
        /// 当自身存在护盾时，护甲提升&lt;color=#206100&gt;40&lt;/color&gt;%
        /// </summary>
        public const int LGHeroAbilityDescription20470 = 2085552855;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1450202-Description-206-7-0
        /// 护甲提升至&lt;color=#206100&gt;55&lt;/color&gt;%
        /// </summary>
        public const int LGHeroAbilityDescription20670 = 1265357172;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1450201-Description-207-7-0
        /// &lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;280%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription20770 = 115783538;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1450302-Description-209-7-0
        /// 护甲提升至&lt;color=#206100&gt;70&lt;/color&gt;%
        /// </summary>
        public const int LGHeroAbilityDescription20970 = 700052414;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1450301-Description-210-7-0
        /// &lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;380%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription21070 = 1656578713;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1450401-Description-212-7-0
        /// &lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;500%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription21270 = 1727529154;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1460101-Description-213-7-0
        /// 随机对3名目标造成2次攻击*&lt;color=#206100&gt;55%&lt;/color&gt;伤害，每次造成伤害时，有&lt;color=#206100&gt;20%&lt;/color&gt;概率施加1回合&lt;color=#206100&gt; &lt;a href=Buff_4&gt;冻结&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription21370 = 1026929471;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1460102-Description-214-7-0
        /// 造成直接伤害时，有&lt;color=#206100&gt;48%&lt;/color&gt;概率对目标施加1层2回合&lt;color=#206100&gt; &lt;a href=Buff_3&gt;破甲&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription21470 = 1531270075;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1460202-Description-216-7-0
        /// 概率提升至&lt;color=#206100&gt;56%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription21670 = 2074769904;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1460201-Description-217-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;70%&lt;/color&gt;，概率提升至&lt;color=#206100&gt;28%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription21770 = 112580518;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1460302-Description-219-7-0
        /// 概率提升至&lt;color=#206100&gt;65%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription21970 = 26677174;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1460301-Description-220-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;90%&lt;/color&gt;，概率提升至&lt;color=#206100&gt;35%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription22070 = 1365955671;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1460401-Description-222-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;120%&lt;/color&gt;，概率提升至&lt;color=#206100&gt;45%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription22270 = 211978036;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1470101-Description-223-7-0
        /// 随机选取1名敌方目标，对其造成攻击*&lt;color=#206100&gt;240%&lt;/color&gt;伤害，若触发暴击则额外提升&lt;color=#206100&gt;50%&lt;/color&gt;暴击伤害，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription22370 = 1916652355;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1470102-Description-224-7-0
        /// 造成暴击时，每有1名友方存活，最终伤害提升&lt;color=#206100&gt;2.5%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription22470 = 1145364299;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1470202-Description-226-7-0
        /// 最终伤害提升至&lt;color=#206100&gt;3.5%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription22670 = 1965009900;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1470201-Description-227-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;300%&lt;/color&gt;，暴击伤害提升至&lt;color=#206100&gt;75%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription22770 = 421579206;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1470302-Description-229-7-0
        /// 最终伤害提升至&lt;color=#206100&gt;5%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription22970 = 654359026;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1470301-Description-230-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;390%&lt;/color&gt;，暴击伤害提升至&lt;color=#206100&gt;100%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription23070 = 1001740129;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1470401-Description-232-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;500%&lt;/color&gt;，暴击伤害提升至&lt;color=#206100&gt;125%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription23270 = 791105270;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1480101-Description-233-7-0
        /// 选取友方3名生命值百分比最低的单位为目标，回复攻击力&lt;color=#206100&gt;70%&lt;/color&gt;的生命值，并为其添加1层2回合&lt;color=#206100&gt; &lt;a href=Buff_7&gt;会心&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription23370 = 145808087;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1480102-Description-234-7-0
        /// 释放技能时，有&lt;color=#206100&gt;30%&lt;/color&gt;概率额外对目标添加1层2回合&lt;color=#206100&gt; &lt;a href=Buff_7&gt;会心&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription23470 = 2086335623;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1480201-Description-237-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;75%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription23770 = 2142931506;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1480302-Description-239-7-0
        /// 概率提升至&lt;color=#206100&gt;55%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription23970 = 913503434;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1480301-Description-240-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;82%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_7&gt;会心&lt;/a&gt; &lt;/color&gt;提升至&lt;color=#206100&gt;2&lt;/color&gt;层
        /// </summary>
        public const int LGHeroAbilityDescription24070 = 496934299;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1480401-Description-242-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;90%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_7&gt;会心&lt;/a&gt; &lt;/color&gt;提升至&lt;color=#206100&gt;3&lt;/color&gt;回合
        /// </summary>
        public const int LGHeroAbilityDescription24270 = 589697764;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1490101-Description-243-7-0
        /// 随机选取1名敌方目标，对其造成3次攻击*&lt;color=#206100&gt;75%&lt;/color&gt;伤害
        /// </summary>
        public const int LGHeroAbilityDescription24370 = 581700835;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1490102-Description-244-7-0
        /// 造成直接伤害时，有&lt;color=#206100&gt;40%&lt;/color&gt;概率为自身添加1层2回合&lt;color=#206100&gt; &lt;a href=Buff_6&gt;鼓舞&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription24470 = 382570215;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1490301-Description-250-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;120%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription25070 = 900181665;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1490401-Description-252-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;150%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription25270 = 1886896730;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1500101-Description-253-7-0
        /// 选取友方2名生命值百分比最低的单位为目标，为其附加&lt;color=#206100&gt;2&lt;/color&gt;回合&lt;color=#206100&gt; &lt;a href=Buff_8&gt;生机&lt;/a&gt; &lt;/color&gt;并治愈攻击*&lt;color=#206100&gt;64%&lt;/color&gt;生命值，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription25370 = 587057056;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1500102-Description-254-7-0
        /// 持有&lt;color=#206100&gt; &lt;a href=Buff_8&gt;生机&lt;/a&gt; &lt;/color&gt;的友方造成直接伤害时，额外附加其攻击*&lt;color=#206100&gt;20%&lt;/color&gt;的伤害
        /// </summary>
        public const int LGHeroAbilityDescription25470 = 1838151332;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1500202-Description-256-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;25%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription25670 = 316247215;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1500201-Description-257-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;72%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription25770 = 1359181221;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1500302-Description-259-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;35%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription25970 = 767575869;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1500301-Description-260-7-0
        /// &lt;color=#206100&gt; &lt;a href=Buff_8&gt;生机&lt;/a&gt; &lt;/color&gt;提升至&lt;color=#206100&gt;2&lt;/color&gt;回合，回复提升至攻击*&lt;color=#206100&gt;80%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription26070 = 1097547352;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1500401-Description-262-7-0
        /// &lt;color=#206100&gt; &lt;a href=Buff_8&gt;生机&lt;/a&gt; &lt;/color&gt;提升至&lt;color=#206100&gt;3&lt;/color&gt;回合，回复提升至攻击*&lt;color=#206100&gt;88%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription26270 = 1943200571;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1510101-Description-263-7-0
        /// 对全体敌人造成攻击力&lt;color=#206100&gt;65%&lt;/color&gt;伤害并减少目标1回合内暴击伤害减免&lt;color=#206100&gt;25%&lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription26370 = 1935631636;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1510102-Description-264-7-0
        /// 死亡时复活，血量回复至最大生命值&lt;color=#206100&gt;40%&lt;/color&gt;，每场战斗生效1次
        /// </summary>
        public const int LGHeroAbilityDescription26470 = 363057556;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1510202-Description-266-7-0
        /// 回复提升至最大生命值&lt;color=#206100&gt;55%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription26670 = 1966708331;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1510201-Description-267-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;85%&lt;/color&gt;，减益提升至&lt;color=#206100&gt;2&lt;/color&gt;回合，效果提升至&lt;color=#206100&gt;35%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription26770 = 865824645;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1510302-Description-269-7-0
        /// 回复提升至最大生命值&lt;color=#206100&gt;75%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription26970 = 357366457;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1510301-Description-270-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;110%&lt;/color&gt;，效果提升至&lt;color=#206100&gt;45%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription27070 = 1423987102;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1510401-Description-272-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;140%&lt;/color&gt;，减益提升至&lt;color=#206100&gt;3&lt;/color&gt;回合，效果提升至&lt;color=#206100&gt;55%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription27270 = 261760169;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1520101-Description-273-7-0
        /// 对至多3名生命值百分比最低的目标，根据选取目标数量，造成攻击*&lt;color=#206100&gt;180%/130%/80%&lt;/color&gt;伤害，本次伤害暴击率提升&lt;color=#206100&gt;15%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription27370 = 337250040;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1520102-Description-274-7-0
        /// 每次造成伤害时，若未触发暴击，则自身获得1层2回合&lt;color=#206100&gt; &lt;a href=Buff_7&gt;会心&lt;/a&gt; &lt;/color&gt;。每有1层会心，攻击提升&lt;color=#206100&gt;15%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription27470 = 1314152600;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1520201-Description-277-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;225%/165%/100%&lt;/color&gt;，暴击率提升至&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription27770 = 1124427193;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1520203-Description-278-7-0
        /// 攻击提升至&lt;color=#206100&gt;15%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription27870 = 1501260478;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1520301-Description-280-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;280%/205%/125%&lt;/color&gt;，暴击率提升至&lt;color=#206100&gt;30%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription28070 = 1179078188;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1520401-Description-282-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;350%/255%/155%&lt;/color&gt;，暴击率提升至&lt;color=#206100&gt;50%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription28270 = 751129619;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1530101-Description-283-7-0
        /// 随机选取1名敌方为目标，造成1次攻击*&lt;color=#206100&gt;100%&lt;/color&gt;伤害并弹射3次。每造成1次伤害获得1层2回合&lt;color=#206100&gt; &lt;a href=Buff_7&gt;会心&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription28370 = 1689202308;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1530102-Description-284-7-0
        /// 技能伤害额外降低目标&lt;color=#206100&gt;40%&lt;/color&gt;恢复加成，持续2回合
        /// </summary>
        public const int LGHeroAbilityDescription28470 = 2063949104;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1530202-Description-286-7-0
        /// 减益效果提升至&lt;color=#206100&gt;50%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription28670 = 1484867659;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1530201-Description-287-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;130%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription28770 = 1743527889;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1530302-Description-289-7-0
        /// 减益效果提升至&lt;color=#206100&gt;65%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription28970 = 192099101;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1530301-Description-290-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;170%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription29070 = 265726606;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1540101-Description-293-7-0
        /// 随机选取3名敌人造成2次攻击*&lt;color=#206100&gt;30%&lt;/color&gt;伤害，每次伤害对敌方添加1层&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription29370 = 1200569496;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1540102-Description-294-7-0
        /// 对敌人造成普攻伤害时，若目标已有&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;，则有&lt;color=#206100&gt;20%&lt;/color&gt;概率立即结算一次&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;效果
        /// </summary>
        public const int LGHeroAbilityDescription29470 = 123742268;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1540201-Description-297-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;40%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription29770 = 1217552941;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1550101-Description-303-7-0
        /// 随机选取1名敌人，对其造成攻击*&lt;color=#206100&gt;210%&lt;/color&gt;的伤害，并将该伤害的&lt;color=#206100&gt;50%&lt;/color&gt;转化为自身持续2回合&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription30370 = 1294664529;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1550102-Description-304-7-0
        /// 当自身存在&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;时，提升自身&lt;color=#206100&gt;15%&lt;/color&gt;攻击加成
        /// </summary>
        public const int LGHeroAbilityDescription30470 = 1212040317;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1550202-Description-306-7-0
        /// 攻击加成提升至&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription30670 = 2109598730;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1550201-Description-307-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;250%&lt;/color&gt;，转化率提升至&lt;color=#206100&gt;60%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription30770 = 596090812;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1550302-Description-309-7-0
        /// 攻击加成提升至&lt;color=#206100&gt;28%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription30970 = 873386064;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1550301-Description-310-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;300%&lt;/color&gt;，转化率提升至&lt;color=#206100&gt;75%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription31070 = 436827927;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1550401-Description-312-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;360%&lt;/color&gt;，转化率提升至&lt;color=#206100&gt;90%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至&lt;color=#206100&gt;3&lt;/color&gt;回合
        /// </summary>
        public const int LGHeroAbilityDescription31270 = 1676594552;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1560101-Description-313-7-0
        /// 选取至多3名友方，回复攻击*&lt;color=#206100&gt;70%&lt;/color&gt;生命值，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription31370 = 1356772641;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1560102-Description-314-7-0
        /// 释放技能时，有&lt;color=#206100&gt;30%&lt;/color&gt;概率为目标施加1层2回合&lt;color=#206100&gt; &lt;a href=Buff_6&gt;鼓舞&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription31470 = 386145261;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1560302-Description-319-7-0
        /// 概率提升至&lt;color=#206100&gt;50%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_6&gt;鼓舞&lt;/a&gt; &lt;/color&gt;提升至&lt;color=#206100&gt;3&lt;/color&gt;回合
        /// </summary>
        public const int LGHeroAbilityDescription31970 = 1282072820;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1560301-Description-320-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;80%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription32070 = 2120869709;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1560401-Description-322-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;90%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription32270 = 1766620290;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1570101-Description-323-7-0
        /// 随机获得一种灵力附体，并随机对一名敌人造成攻击*&lt;color=#206100&gt;160%&lt;/color&gt;伤害，并随机切换至一种灵体，冷却3回合
        /// 【大地之灵】：&lt;color=#206100&gt;10%&lt;/color&gt;概率使伤害目标眩晕，【风暴之灵】：闪避率提升&lt;color=#206100&gt;15%&lt;/color&gt;，【火焰之灵】：普攻附加&lt;color=#206100&gt;1&lt;/color&gt;层&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription32370 = 1485023281;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1570102-Description-324-7-0
        /// 自身每经过2回合，有15%概率对随机1名敌人施加1层&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription32470 = 1931251249;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1570202-Description-326-7-0
        /// 触发回合降低至&lt;color=#206100&gt;1&lt;/color&gt;，概率提升至&lt;color=#206100&gt;18%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription32670 = 651673386;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1570201-Description-327-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;210%&lt;/color&gt;，【大地之灵】：概率提升至&lt;color=#206100&gt;12%&lt;/color&gt;，【风暴之灵】：闪避率提升至&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription32770 = 403700976;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1570301-Description-330-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;270%&lt;/color&gt;，【大地之灵】：概率提升至&lt;color=#206100&gt;16%&lt;/color&gt;，【风暴之灵】：闪避率提升至&lt;color=#206100&gt;25%&lt;/color&gt;，【火焰之灵】：&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;提升至&lt;color=#206100&gt;2&lt;/color&gt;层
        /// </summary>
        public const int LGHeroAbilityDescription33070 = 868548119;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1570401-Description-332-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;350%&lt;/color&gt;，【大地之灵】：概率提升至&lt;color=#206100&gt;20%&lt;/color&gt;，【风暴之灵】：闪避率提升至&lt;color=#206100&gt;30%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription33270 = 179342892;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1580101-Description-333-7-0
        /// 对敌方生命值最低的敌人造成2段攻击*&lt;color=#206100&gt;130%&lt;/color&gt;的伤害并附加2层&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription33370 = 192703929;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1580102-Description-334-7-0
        /// 吸血率提升&lt;color=#206100&gt;5%&lt;/color&gt;，对持有&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;目标造成伤害时，额外提升自身&lt;color=#206100&gt;10%&lt;/color&gt;吸血率
        /// </summary>
        public const int LGHeroAbilityDescription33470 = 1448484097;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1580202-Description-336-7-0
        /// 吸血率提升至&lt;color=#206100&gt;10%&lt;/color&gt;，额外效果提升至&lt;color=#206100&gt;15%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription33670 = 855420610;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1580302-Description-339-7-0
        /// 吸血率提升至&lt;color=#206100&gt;15%&lt;/color&gt;，额外效果提升至&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription33970 = 1903167584;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1580401-Description-342-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;285%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription34270 = 1743402618;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1590101-Description-343-7-0
        /// 对生命值最低的敌人施加2层3回合&lt;color=#206100&gt; &lt;a href=Buff_10&gt;中毒&lt;/a&gt; &lt;/color&gt;后造成攻击*&lt;color=#206100&gt;180%&lt;/color&gt;伤害并引爆&lt;color=#206100&gt; &lt;a href=Buff_10&gt;中毒&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription34370 = 2031505929;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1590102-Description-344-7-0
        /// 造成直接伤害时，有&lt;color=#206100&gt;20%&lt;/color&gt;概率对目标施加1层3回合&lt;color=#206100&gt; &lt;a href=Buff_10&gt;中毒&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription34470 = 1413315477;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1590202-Description-346-7-0
        /// 概率提升至&lt;color=#206100&gt;30%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription34670 = 153370626;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1590201-Description-347-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;235%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription34770 = 1539632564;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1590301-Description-350-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;305%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription35070 = 668053679;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1590401-Description-352-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;395%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription35270 = 435069512;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1600101-Description-353-7-0
        /// 连续5次对随机敌人造成攻击*&lt;color=#206100&gt;45%&lt;/color&gt;伤害，每段伤害有&lt;color=#206100&gt;20%&lt;/color&gt;概率对目标施加1层&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription35370 = 383668972;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1600102-Description-354-7-0
        /// 普攻伤害提升&lt;color=#206100&gt;10%&lt;/color&gt;，普攻对持有&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;的敌人额外造成&lt;color=#206100&gt;15%&lt;/color&gt;伤害
        /// </summary>
        public const int LGHeroAbilityDescription35470 = 454115520;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1600202-Description-356-7-0
        /// 普攻伤害提升至&lt;color=#206100&gt;15%&lt;/color&gt;，额外伤害提升至&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription35670 = 1661263299;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1600201-Description-357-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;60%&lt;/color&gt;，概率提升至&lt;color=#206100&gt;25%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription35770 = 1441214001;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1600302-Description-359-7-0
        /// 普攻伤害提升至&lt;color=#206100&gt;25%&lt;/color&gt;，额外伤害提升至&lt;color=#206100&gt;28%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription35970 = 649998073;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1600301-Description-360-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;75%&lt;/color&gt;，概率提升至&lt;color=#206100&gt;30%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription36070 = 155303564;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1600401-Description-362-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;100%&lt;/color&gt;，概率提升至&lt;color=#206100&gt;40%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription36270 = 1345296015;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1610101-Description-363-7-0
        /// 对至多3名友方治疗攻击*&lt;color=#206100&gt;70%&lt;/color&gt;点生命，并使目标接下来&lt;color=#206100&gt;1&lt;/color&gt;次直接攻击对目标添加1层3回合&lt;color=#206100&gt; &lt;a href=Buff_10&gt;中毒&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription36370 = 934189696;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1610102-Description-364-7-0
        /// 普攻有&lt;color=#206100&gt;45%&lt;/color&gt;概率对目标施加1层3回合&lt;color=#206100&gt; &lt;a href=Buff_10&gt;中毒&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription36470 = 103002992;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1610301-Description-370-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;90%&lt;/color&gt;，生效次数提升为&lt;color=#206100&gt;2&lt;/color&gt;次
        /// </summary>
        public const int LGHeroAbilityDescription37070 = 487362690;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1610401-Description-372-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;100%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription37270 = 1751874621;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1620101-Description-373-7-0
        /// 对全体敌人造成3段攻击*&lt;color=#206100&gt;30%&lt;/color&gt;点伤害，并恢复自身最大生命值*&lt;color=#206100&gt;8%&lt;/color&gt;生命值，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription37370 = 1464780876;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1620102-Description-374-7-0
        /// 每造成&lt;color=#206100&gt;3&lt;/color&gt;次伤害，有&lt;color=#206100&gt;40%&lt;/color&gt;概率为自身施加1层持续2回合&lt;color=#206100&gt; &lt;a href=Buff_9&gt;坚固&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription37470 = 190180156;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1620201-Description-377-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;38%&lt;/color&gt;，回复提升至最大生命值*&lt;color=#206100&gt;12%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription37770 = 837704685;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1620302-Description-379-7-0
        /// 触发条件降低为&lt;color=#206100&gt;2&lt;/color&gt;次，概率提升至&lt;color=#206100&gt;65%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription37970 = 80928789;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1620301-Description-380-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;45%&lt;/color&gt;，回复提升至最大生命值*&lt;color=#206100&gt;16%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription38070 = 1835617792;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1620401-Description-382-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;55%&lt;/color&gt;，回复提升至最大生命值*&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription38270 = 901627623;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1630101-Description-383-7-0
        /// 对至多3名敌人造成1次攻击*&lt;color=#206100&gt;85%&lt;/color&gt;点伤害，并附带自身&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;*&lt;color=#206100&gt;25%&lt;/color&gt;点伤害，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription38370 = 186642608;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1630102-Description-384-7-0
        /// 自身回合开始时，若没有&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;，则获得攻击*&lt;color=#206100&gt;30%&lt;/color&gt;点持续2回合的&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription38470 = 147976124;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1630103-Description-385-7-0
        /// 攻击提升至&lt;color=#206100&gt;12%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription38570 = 829103596;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1630202-Description-386-7-0
        /// &lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;50%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription38670 = 549978351;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1630201-Description-387-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;110%&lt;/color&gt;，额外伤害提升至&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;*&lt;color=#206100&gt;40%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription38770 = 1277010669;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1630302-Description-389-7-0
        /// &lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;75%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription38970 = 2057840985;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1630301-Description-390-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;140%&lt;/color&gt;，额外伤害提升至&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;*&lt;color=#206100&gt;55%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription39070 = 1244424306;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1630401-Description-392-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;180%&lt;/color&gt;，额外伤害提升至&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;*&lt;color=#206100&gt;75%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription39270 = 2108715321;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1640101-Description-393-7-0
        /// 对至多3名友方治疗攻击*&lt;color=#206100&gt;80%&lt;/color&gt;点生命，并使目标接下来1次受到的伤害减少&lt;color=#206100&gt;20%&lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription39370 = 386749732;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1640102-Description-394-7-0
        /// 自身存活时，提升友方的暴击伤害减免&lt;color=#206100&gt;15%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription39470 = 1560151256;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1640202-Description-396-7-0
        /// 暴伤减免提升至&lt;color=#206100&gt;25%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription39670 = 1124348907;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1640201-Description-397-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;95%&lt;/color&gt;，减伤提升至&lt;color=#206100&gt;25%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription39770 = 1981979641;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1640302-Description-399-7-0
        /// 暴伤减免提升至&lt;color=#206100&gt;45%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription39970 = 224221017;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1640301-Description-400-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;108%&lt;/color&gt;，减伤提升至&lt;color=#206100&gt;30%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription40070 = 1768913931;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1640401-Description-402-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;122%&lt;/color&gt;，减伤提升至&lt;color=#206100&gt;40%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription40270 = 1093952612;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1650101-Description-403-7-0
        /// 对敌方生命值最低的敌人造成1段攻击*&lt;color=#206100&gt;225%&lt;/color&gt;的伤害，并将伤害值的25%转化为持续3回合&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription40370 = 1030334339;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1650102-Description-404-7-0
        /// &lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;存在时，自身获得&lt;color=#206100&gt;20%&lt;/color&gt;技能伤害减免
        /// </summary>
        public const int LGHeroAbilityDescription40470 = 1702169303;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1650202-Description-406-7-0
        /// 技能伤害减免提升至&lt;color=#206100&gt;30%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription40670 = 1177467180;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1650201-Description-407-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;280%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription40770 = 399812402;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1650302-Description-409-7-0
        /// 技能伤害减免提升至&lt;color=#206100&gt;45%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription40970 = 168138638;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1650301-Description-410-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;350%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription41070 = 1835986945;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1650401-Description-412-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;435%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription41270 = 2072986274;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1660101-Description-413-7-0
        /// 对随机一名敌人造成3段攻击*&lt;color=#206100&gt;60%&lt;/color&gt;伤害，并获得1层持续2回合&lt;color=#206100&gt; &lt;a href=Buff_6&gt;鼓舞&lt;/a&gt; &lt;/color&gt;。若击杀敌人，则额外获得攻击*&lt;color=#206100&gt;140%&lt;/color&gt;点持续3回合&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription41370 = 218634687;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1660102-Description-414-7-0
        /// 当自身获得&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;时，&lt;color=#206100&gt;25%&lt;/color&gt;概率额外获得1层持续2回合&lt;color=#206100&gt; &lt;a href=Buff_6&gt;鼓舞&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription41470 = 204229203;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1660201-Description-417-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;80%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;160%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription41770 = 1624858494;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1660301-Description-420-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;100%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;200%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription42070 = 662331879;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1660401-Description-422-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;130%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;250%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription42270 = 1034320924;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1670101-Description-423-7-0
        /// 对至多3名友方治疗攻击*&lt;color=#206100&gt;48%&lt;/color&gt;点生命，并为目标添加攻击*&lt;color=#206100&gt;40%&lt;/color&gt;点持续2回合&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription42370 = 396111659;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1670102-Description-424-7-0
        /// 自身存活时，友方全体获得&lt;color=#206100&gt;15%&lt;/color&gt;恢复加成
        /// </summary>
        public const int LGHeroAbilityDescription42470 = 270655387;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1670202-Description-426-7-0
        /// 恢复加成提升至&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription42670 = 1674847092;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1670201-Description-427-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;54%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;55%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription42770 = 556132214;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1670302-Description-429-7-0
        /// 恢复加成提升至&lt;color=#206100&gt;28%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription42970 = 346097330;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1670301-Description-430-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;58%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;70%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription43070 = 868703801;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1670401-Description-432-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;64%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;95%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription43270 = 1401863910;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1680101-Description-433-7-0
        /// 对随机一名敌人造成攻击*&lt;color=#206100&gt;160%&lt;/color&gt;伤害并附带1层3回合&lt;color=#206100&gt; &lt;a href=Buff_10&gt;中毒&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription43370 = 765781271;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1680102-Description-434-7-0
        /// 提升&lt;color=#206100&gt;10%&lt;/color&gt;伤害减免，并且受伤时有&lt;color=#206100&gt;48%&lt;/color&gt;概率对伤害来源目标施加1层3回合&lt;color=#206100&gt; &lt;a href=Buff_10&gt;中毒&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription43470 = 713280303;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1680202-Description-436-7-0
        /// 效果提升至&lt;color=#206100&gt;15%&lt;/color&gt;，概率提升至&lt;color=#206100&gt;56%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription43670 = 606089096;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1680302-Description-439-7-0
        /// 效果提升至&lt;color=#206100&gt;25%&lt;/color&gt;，概率提升至&lt;color=#206100&gt;65%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription43970 = 1193795570;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1680301-Description-440-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;270%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription44070 = 1075777131;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1690101-Description-443-7-0
        /// 对至多3名敌人造成1次攻击*&lt;color=#206100&gt;88%&lt;/color&gt;点伤害，并附带1层3回合&lt;color=#206100&gt; &lt;a href=Buff_10&gt;中毒&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription44370 = 1907597435;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1690102-Description-444-7-0
        /// 对&lt;color=#206100&gt; &lt;a href=Buff_10&gt;中毒&lt;/a&gt; &lt;/color&gt;敌人造成伤害时，提升&lt;color=#206100&gt;15%&lt;/color&gt;最终伤害加成，并有&lt;color=#206100&gt;15%&lt;/color&gt;概率再次施加1层3回合&lt;color=#206100&gt; &lt;a href=Buff_10&gt;中毒&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription44470 = 1922578807;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1690202-Description-446-7-0
        /// 增伤提升至&lt;color=#206100&gt;25%&lt;/color&gt;，概率提升至&lt;color=#206100&gt;25%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription44670 = 330683172;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1690201-Description-447-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;112%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription44770 = 1104409586;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1690302-Description-449-7-0
        /// 增伤提升至&lt;color=#206100&gt;40%&lt;/color&gt;，概率提升至&lt;color=#206100&gt;40%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription44970 = 361843622;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1690401-Description-452-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;180%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription45270 = 33713226;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1700101-Description-453-7-0
        /// 对随机一名敌人造成攻击*&lt;color=#206100&gt;145%&lt;/color&gt;伤害并引爆目标身上的&lt;color=#206100&gt; &lt;a href=Buff_10&gt;中毒&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription45370 = 447694196;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1700102-Description-454-7-0
        /// 每造成&lt;color=#206100&gt;4&lt;/color&gt;次伤害，则对伤害目标施加1层3回合&lt;color=#206100&gt; &lt;a href=Buff_10&gt;中毒&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription45470 = 1126896728;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1700202-Description-456-7-0
        /// 触发条件降低为&lt;color=#206100&gt;3&lt;/color&gt;次
        /// </summary>
        public const int LGHeroAbilityDescription45670 = 1556363675;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1700201-Description-457-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;190%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription45770 = 415435737;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1700302-Description-459-7-0
        /// 触发条件降低为&lt;color=#206100&gt;2&lt;/color&gt;次
        /// </summary>
        public const int LGHeroAbilityDescription45970 = 217632873;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1700301-Description-460-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;245%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription46070 = 407637260;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1700401-Description-462-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;325%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription46270 = 894090415;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1710101-Description-463-7-0
        /// 对敌方生命值最低的敌人造成3段攻击*&lt;color=#206100&gt;85%&lt;/color&gt;的伤害，每次命中后自身获得1层&lt;color=#206100&gt; &lt;a href=Buff_7&gt;会心&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription46370 = 221401936;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1710102-Description-464-7-0
        /// 对生命值低于75%的目标造成伤害时，暴击伤害提升&lt;color=#206100&gt;40%&lt;/color&gt;，命中后自身获得1层&lt;color=#206100&gt; &lt;a href=Buff_7&gt;会心&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription46470 = 150804240;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1710202-Description-466-7-0
        /// 暴击伤害提升至&lt;color=#206100&gt;60%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription46670 = 785974831;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1710302-Description-469-7-0
        /// 暴击伤害提升至&lt;color=#206100&gt;80%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription46970 = 1692276733;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1720101-Description-473-7-0
        /// 对随机一名敌人造成2次攻击力&lt;color=#206100&gt;95%&lt;/color&gt;伤害，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription47370 = 176419756;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1720102-Description-474-7-0
        /// 每造成2次伤害，自身回复攻击力&lt;color=#206100&gt;90%&lt;/color&gt;生命值
        /// </summary>
        public const int LGHeroAbilityDescription47470 = 831069964;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1730101-Description-483-7-0
        /// 本回合获得&lt;color=#206100&gt;15%&lt;/color&gt;吸血，并立即进行一次普攻
        /// </summary>
        public const int LGHeroAbilityDescription48370 = 933490232;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1730102-Description-484-7-0
        /// 自身回合结束时，有&lt;color=#206100&gt;35%&lt;/color&gt;概率获得2回合攻击力&lt;color=#206100&gt;15%&lt;/color&gt;的&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription48470 = 2027973620;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1730202-Description-486-7-0
        /// 概率提升至&lt;color=#206100&gt;40%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription48670 = 166595303;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1730201-Description-487-7-0
        /// 吸血提升至&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription48770 = 1253139669;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1730302-Description-489-7-0
        /// 概率提升至&lt;color=#206100&gt;50%&lt;/color&gt;，&lt;color=#206100&gt; &lt;a href=Buff_2&gt;护盾&lt;/a&gt; &lt;/color&gt;提升至攻击*&lt;color=#206100&gt;25%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription48970 = 821197529;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1730301-Description-490-7-0
        /// 吸血提升至&lt;color=#206100&gt;25%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription49070 = 800019106;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1730401-Description-492-7-0
        /// 吸血提升至&lt;color=#206100&gt;35%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription49270 = 627971145;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1740101-Description-493-7-0
        /// 对随机3名敌人造成攻击力&lt;color=#206100&gt;45%&lt;/color&gt;伤害，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription49370 = 395191084;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1740102-Description-494-7-0
        /// 每造成&lt;color=#206100&gt;4&lt;/color&gt;次伤害，使自身下次普攻对目标施加&lt;color=#206100&gt;1&lt;/color&gt;层&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription49470 = 388358672;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1740302-Description-499-7-0
        /// 触发条件降低为&lt;color=#206100&gt;2&lt;/color&gt;次，效果提升为&lt;color=#206100&gt;2&lt;/color&gt;层
        /// </summary>
        public const int LGHeroAbilityDescription49970 = 2122289865;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1750102-Description-504-7-0
        /// 造成技能伤害时，降低目标2回合&lt;color=#206100&gt;5%&lt;/color&gt;速度
        /// </summary>
        public const int LGHeroAbilityDescription50470 = 1296829113;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1750202-Description-506-7-0
        /// 减益提升至&lt;color=#206100&gt;7.5%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription50670 = 2034011342;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1750302-Description-509-7-0
        /// 减益提升至&lt;color=#206100&gt;10%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription50970 = 1552409012;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1760101-Description-513-7-0
        /// 治疗生命百分比最低的一名友方攻击力&lt;color=#206100&gt;120%&lt;/color&gt;生命值，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription51370 = 677286549;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1760102-Description-514-7-0
        /// 治疗友方后，使其接下来1次受到伤害时，最终伤害减免提升&lt;color=#206100&gt;15%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription51470 = 1394419009;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1760202-Description-516-7-0
        /// 最终伤害减免提升至&lt;color=#206100&gt;20%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription51670 = 1659743830;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1760302-Description-519-7-0
        /// 最终伤害减免提升至&lt;color=#206100&gt;30%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription51970 = 1086118992;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1760301-Description-520-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;145%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription52070 = 1851996401;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1760401-Description-522-7-0
        /// 回复提升至攻击*&lt;color=#206100&gt;160%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription52270 = 972900950;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1770101-Description-523-7-0
        /// 治疗至多3名生命百分比最低的友方攻击力&lt;color=#206100&gt;65%&lt;/color&gt;生命值，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription52370 = 1595069901;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1770102-Description-524-7-0
        /// 治疗友方后，目标下一次造成伤害提升&lt;color=#206100&gt;10%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription52470 = 1311831629;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1770202-Description-526-7-0
        /// 伤害提升至&lt;color=#206100&gt;15%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription52670 = 295076158;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1780101-Description-533-7-0
        /// 对随机一名敌人造成攻击力&lt;color=#206100&gt;100%&lt;/color&gt;伤害并施加1层3回合&lt;color=#206100&gt; &lt;a href=Buff_10&gt;中毒&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription53370 = 1956216709;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1780102-Description-534-7-0
        /// 对&lt;color=#206100&gt; &lt;a href=Buff_10&gt;中毒&lt;/a&gt; &lt;/color&gt;目标造成伤害时，提升自身&lt;color=#206100&gt;35%&lt;/color&gt;暴击伤害
        /// </summary>
        public const int LGHeroAbilityDescription53470 = 1884999085;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1780202-Description-536-7-0
        /// 暴击伤害提升至&lt;color=#206100&gt;40%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription53670 = 201213862;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1780201-Description-537-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;115%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription53770 = 1058591068;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1790101-Description-543-7-0
        /// 对随机一名敌人造成攻击力&lt;color=#206100&gt;100%&lt;/color&gt;伤害并施加1层&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription54370 = 492570165;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1790102-Description-544-7-0
        /// 对&lt;color=#206100&gt; &lt;a href=Buff_1&gt;灼烧&lt;/a&gt; &lt;/color&gt;目标造成伤害时，提升自身&lt;color=#206100&gt;15%&lt;/color&gt;攻击力
        /// </summary>
        public const int LGHeroAbilityDescription54470 = 601605697;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1800101-Description-553-7-0
        /// 对敌方生命值最低的敌人造成2段攻击力&lt;color=#206100&gt;90%&lt;/color&gt;伤害，冷却3回合
        /// </summary>
        public const int LGHeroAbilityDescription55370 = 1601561608;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1800102-Description-554-7-0
        /// 每造成1次伤害，提升自身&lt;color=#206100&gt;2.5%&lt;/color&gt;攻击，至多叠加5层
        /// </summary>
        public const int LGHeroAbilityDescription55470 = 282538620;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1800202-Description-556-7-0
        /// 攻击提升至&lt;color=#206100&gt;3.5%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription55670 = 1661906855;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1800302-Description-559-7-0
        /// 攻击提升至&lt;color=#206100&gt;5%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription55970 = 344377677;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1800401-Description-562-7-0
        /// 伤害提升至攻击*&lt;color=#206100&gt;140%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription56270 = 1746975051;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1810102-Description-564-7-0
        /// 对血量低于&lt;color=#206100&gt;30%&lt;/color&gt;目标造成伤害时，提升自身25%暴击率
        /// </summary>
        public const int LGHeroAbilityDescription56470 = 1210994868;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1810202-Description-566-7-0
        /// 触发条件提升至&lt;color=#206100&gt;40%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription56670 = 1508329963;
        /// <summary>
        /// LG-HeroAbilityConfig-HeroAbility-1810302-Description-569-7-0
        /// 触发条件提升至&lt;color=#206100&gt;50%&lt;/color&gt;
        /// </summary>
        public const int LGHeroAbilityDescription56970 = 1486483313;
        /// <summary>
        /// LG-HeroStatConfig-HeroStat-8-Name-6-4-0
        /// 速度
        /// </summary>
        public const int LGHeroStatName640 = 1908291540;
        /// <summary>
        /// LG-HeroStatConfig-HeroStat-8-Description-6-5-0
        /// 影响战斗中出手先后顺序
        /// </summary>
        public const int LGHeroStatDescription650 = 687018178;
        /// <summary>
        /// LG-HeroStatConfig-HeroStat-3-Name-7-4-0
        /// 勇气
        /// </summary>
        public const int LGHeroStatName740 = 1754742352;
        /// <summary>
        /// LG-HeroStatConfig-HeroStat-3-Description-7-5-0
        /// 【仅集结战斗生效】
        /// 战斗中士气为0时，英雄逃跑
        /// </summary>
        public const int LGHeroStatDescription750 = 275250516;
        /// <summary>
        /// LG-HeroStatConfig-HeroStat-10031-Name-23-4-0
        /// 命中值加成
        /// </summary>
        public const int LGHeroStatName2340 = 539617642;
        /// <summary>
        /// LG-HeroStatConfig-HeroStat-10031-Description-23-5-0
        /// 命中值提升比例
        /// </summary>
        public const int LGHeroStatDescription2350 = 2064959672;
        /// <summary>
        /// LG-HeroStatConfig-HeroStat-10032-Name-24-4-0
        /// 闪避值加成
        /// </summary>
        public const int LGHeroStatName2440 = 767793874;
        /// <summary>
        /// LG-HeroStatConfig-HeroStat-10032-Description-24-5-0
        /// 闪避值提升比例
        /// </summary>
        public const int LGHeroStatDescription2450 = 433879278;
        /// <summary>
        /// LG-HeroStatConfig-HeroStat-10002-Name-25-4-0
        /// 暴击率加成
        /// </summary>
        public const int LGHeroStatName2540 = 899468382;
        /// <summary>
        /// LG-HeroStatConfig-HeroStat-10002-Description-25-5-0
        /// 提高攻击造成暴击的概率
        /// </summary>
        public const int LGHeroStatDescription2550 = 983991236;
        /// <summary>
        /// LG-HeroStatConfig-HeroStat-10019-Name-41-4-0
        /// 治疗加成
        /// </summary>
        public const int LGHeroStatName4140 = 1690681596;
        /// <summary>
        /// LG-HeroStatConfig-HeroStat-10019-Description-41-5-0
        /// 提升自身施放治疗时治疗量的比例
        /// </summary>
        public const int LGHeroStatDescription4150 = 795584618;
        /// <summary>
        /// LG-HeroDescriptionLinkConfig-HeroDescriptionLink-1-Description-3-2-0
        /// 回合开始时，受到施加者添加时攻击*30%伤害，最多叠加8层
        /// 每回合减少1层，每层伤害来源独立计算
        /// </summary>
        public const int LGHeroDescriptionLinkDescription320 = 435414393;
        /// <summary>
        /// LG-HeroDescriptionLinkConfig-HeroDescriptionLink-2-Description-4-2-0
        /// 每层使目标受到伤害增加5%，最多叠加5层
        /// 中毒被引爆时，造成攻击*70%*层数的额外伤害
        /// </summary>
        public const int LGHeroDescriptionLinkDescription420 = 232833085;
        /// <summary>
        /// LG-HeroDescriptionLinkConfig-HeroDescriptionLink-3-Description-5-2-0
        /// 回合开始时，恢复自身5%最大生命值，无法叠加
        /// </summary>
        public const int LGHeroDescriptionLinkDescription520 = 1732885637;
        /// <summary>
        /// LG-HeroDescriptionLinkConfig-HeroDescriptionLink-4-Description-6-2-0
        /// 特定技能根据自身充能层数，附带额外效果，最多叠加5层
        /// </summary>
        public const int LGHeroDescriptionLinkDescription620 = 1969333233;
        /// <summary>
        /// LG-HeroDescriptionLinkConfig-HeroDescriptionLink-5-Description-7-2-0
        /// 特定技能对标记目标拥有额外效果，无法叠加
        /// </summary>
        public const int LGHeroDescriptionLinkDescription720 = 1779707249;
        /// <summary>
        /// LG-HeroDescriptionLinkConfig-HeroDescriptionLink-6-Description-8-2-0
        /// 回合结束后再次进行1回合，每回合减少1层
        /// 无法叠加与连续触发
        /// </summary>
        public const int LGHeroDescriptionLinkDescription820 = 1390325037;
        /// <summary>
        /// LG-HeroDescriptionLinkConfig-HeroDescriptionLink-7-Description-9-2-0
        /// 抵挡对应伤害，额外受到100%持续伤害
        /// 护盾最高不超过80%最大生命值
        /// </summary>
        public const int LGHeroDescriptionLinkDescription920 = 781917141;
        /// <summary>
        /// LG-HeroDescriptionLinkConfig-HeroDescriptionLink-8-Description-10-2-0
        /// 降低10%护甲，最多叠加5层
        /// </summary>
        public const int LGHeroDescriptionLinkDescription1020 = 1245001788;
        /// <summary>
        /// LG-HeroDescriptionLinkConfig-HeroDescriptionLink-9-Description-11-2-0
        /// 持有者不可行动，回合结束后移除，无法叠加
        /// </summary>
        public const int LGHeroDescriptionLinkDescription1120 = 1824445286;
        /// <summary>
        /// LG-HeroDescriptionLinkConfig-HeroDescriptionLink-10-Description-12-2-0
        /// 提升10%攻击，最多叠加5层
        /// </summary>
        public const int LGHeroDescriptionLinkDescription1220 = 79913555;
        /// <summary>
        /// LG-HeroDescriptionLinkConfig-HeroDescriptionLink-11-Description-13-2-0
        /// 提升10%暴击率，最多叠加5层，触发暴击后移除
        /// </summary>
        public const int LGHeroDescriptionLinkDescription1320 = 1366999829;
        /// <summary>
        /// LG-HeroDescriptionLinkConfig-HeroDescriptionLink-12-Description-14-2-0
        /// 每攻击2次，回复75%攻击的生命值，无法叠加
        /// </summary>
        public const int LGHeroDescriptionLinkDescription1420 = 1457800823;
        /// <summary>
        /// LG-HeroDescriptionLinkConfig-HeroDescriptionLink-13-Description-15-2-0
        /// 护甲提升10%，最多叠加5层
        /// </summary>
        public const int LGHeroDescriptionLinkDescription1520 = 934680749;
        /// <summary>
        /// LG-SceneConfig-Scene-10001-Name-3-2-0
        /// 登录
        /// </summary>
        public const int LGSceneName320 = 930479215;
        /// <summary>
        /// LG-SceneConfig-Scene-10002-Name-4-2-0
        /// 家园
        /// </summary>
        public const int LGSceneName420 = 341408041;
        /// <summary>
        /// LG-TaskConfig-Task-10001-Name-3-2-0
        /// 登陆
        /// </summary>
        public const int LGTaskName320 = 596929255;
        /// <summary>
        /// LG-TaskConfig-Task-10001-Description-3-3-0
        /// 登陆1次
        /// </summary>
        public const int LGTaskDescription330 = 691747469;
        /// <summary>
        /// LG-TaskConfig-Task-10002-Name-4-2-0
        /// 建造旅店
        /// </summary>
        public const int LGTaskName420 = 2072927009;
        /// <summary>
        /// LG-TaskConfig-Task-10003-Name-5-2-0
        /// 生产10份炸鱼
        /// </summary>
        public const int LGTaskName520 = 1875094555;
        /// <summary>
        /// LG-TaskConfig-Task-10004-Name-6-2-0
        /// 建造医院
        /// </summary>
        public const int LGTaskName620 = 1205919873;
        /// <summary>
        /// LG-TaskConfig-Task-10005-Name-7-2-0
        /// 生产10瓶初级治疗药水
        /// </summary>
        public const int LGTaskName720 = 793125871;
        /// <summary>
        /// LG-TaskConfig-Task-10006-Name-8-2-0
        /// 派遣英雄艾文森林
        /// </summary>
        public const int LGTaskName820 = 373104753;
        /// <summary>
        /// LG-TaskConfig-Task-10006-Description-8-3-0
        /// 派遣英雄去艾文森林练级
        /// </summary>
        public const int LGTaskDescription830 = 1085666905;
        /// <summary>
        /// LG-TaskConfig-Task-10007-Name-9-2-0
        /// 英雄升到2级
        /// </summary>
        public const int LGTaskName920 = 1879497659;
        /// <summary>
        /// LG-TaskConfig-Task-10007-Description-9-3-0
        /// 拥有一个2级英雄
        /// </summary>
        public const int LGTaskDescription930 = 1678756209;
        /// <summary>
        /// LG-TaskConfig-Task-10008-Name-10-2-0
        /// 上阵四个英雄
        /// </summary>
        public const int LGTaskName1020 = 629030276;
        /// <summary>
        /// LG-TaskConfig-Task-10009-Name-11-2-0
        /// 通关地下城1-1
        /// </summary>
        public const int LGTaskName1120 = 1517615300;
        /// <summary>
        /// LG-TaskConfig-Task-10010-Name-12-2-0
        /// 建造铁匠铺
        /// </summary>
        public const int LGTaskName1220 = 112235031;
        /// <summary>
        /// LG-TaskConfig-Task-10011-Name-13-2-0
        /// 打造武器
        /// </summary>
        public const int LGTaskName1320 = 1724452103;
        /// <summary>
        /// LG-TaskConfig-Task-10011-Description-13-3-0
        /// 打造武器1次
        /// </summary>
        public const int LGTaskDescription1330 = 2113607117;
        /// <summary>
        /// LG-TaskConfig-Task-10012-Name-14-2-0
        /// 通关地下城1-2
        /// </summary>
        public const int LGTaskName1420 = 1431851187;
        /// <summary>
        /// LG-TaskConfig-Task-10013-Name-15-2-0
        /// 招募英雄
        /// </summary>
        public const int LGTaskName1520 = 398310643;
        /// <summary>
        /// LG-TaskConfig-Task-10013-Description-15-3-0
        /// 抽取英雄1次
        /// </summary>
        public const int LGTaskDescription1530 = 1512200337;
        /// <summary>
        /// LG-TaskConfig-Task-10014-Name-16-2-0
        /// 上阵五个英雄
        /// </summary>
        public const int LGTaskName1620 = 1535064279;
        /// <summary>
        /// LG-TaskConfig-Task-10016-Name-18-2-0
        /// 旅店升到10级
        /// </summary>
        public const int LGTaskName1820 = 1225786347;
        /// <summary>
        /// LG-TaskConfig-Task-10017-Name-19-2-0
        /// 接取订单任务
        /// </summary>
        public const int LGTaskName1920 = 388797339;
        /// <summary>
        /// LG-TaskConfig-Task-10017-Description-19-3-0
        /// 接取订单任务1次
        /// </summary>
        public const int LGTaskDescription1930 = 1066808681;
        /// <summary>
        /// LG-TaskConfig-Task-10018-Name-20-2-0
        /// 集结1
        /// </summary>
        public const int LGTaskName2020 = 1782048074;
        /// <summary>
        /// LG-TaskConfig-Task-10018-Description-20-3-0
        /// 集结去音山矿洞
        /// </summary>
        public const int LGTaskDescription2030 = 204697122;
        /// <summary>
        /// LG-TaskConfig-Task-10019-Name-21-2-0
        /// 领取订单任务奖励
        /// </summary>
        public const int LGTaskName2120 = 627950986;
        /// <summary>
        /// LG-TaskConfig-Task-10019-Description-21-3-0
        /// 领取一次订单任务奖励
        /// </summary>
        public const int LGTaskDescription2130 = 147725208;
        /// <summary>
        /// LG-TaskConfig-Task-10020-Name-22-2-0
        /// 上阵六个英雄
        /// </summary>
        public const int LGTaskName2220 = 711580739;
        /// <summary>
        /// LG-TaskConfig-Task-10022-Name-24-2-0
        /// 解锁裁缝铺
        /// </summary>
        public const int LGTaskName2420 = 1497295211;
        /// <summary>
        /// LG-TaskConfig-Task-10023-Name-25-2-0
        /// 打造防具
        /// </summary>
        public const int LGTaskName2520 = 1353408883;
        /// <summary>
        /// LG-TaskConfig-Task-10024-Name-26-2-0
        /// 解锁炼金商店
        /// </summary>
        public const int LGTaskName2620 = 112328803;
        /// <summary>
        /// LG-TaskConfig-Task-10025-Name-27-2-0
        /// 打造饰品
        /// </summary>
        public const int LGTaskName2720 = 30903843;
        /// <summary>
        /// LG-TaskConfig-Task-10026-Name-28-2-0
        /// 医院升到10级
        /// </summary>
        public const int LGTaskName2820 = 1272180635;
        /// <summary>
        /// LG-TaskConfig-Task-10027-Name-29-2-0
        /// 通关地下城1-4
        /// </summary>
        public const int LGTaskName2920 = 1904801411;
        /// <summary>
        /// LG-TaskConfig-Task-10029-Name-31-2-0
        /// 公会等级升到2级
        /// </summary>
        public const int LGTaskName3120 = 1354380496;
        /// <summary>
        /// LG-TaskConfig-Task-10030-Name-32-2-0
        /// 旅店升到20级
        /// </summary>
        public const int LGTaskName3220 = 1660374871;
        /// <summary>
        /// LG-TaskConfig-Task-10032-Name-34-2-0
        /// 医院升到20级
        /// </summary>
        public const int LGTaskName3420 = 1099237251;
        /// <summary>
        /// LG-TaskConfig-Task-10034-Name-36-2-0
        /// 升级铁匠铺到2级
        /// </summary>
        public const int LGTaskName3620 = 980970759;
        /// <summary>
        /// LG-TaskConfig-Task-10035-Name-37-2-0
        /// 打造绿色武器
        /// </summary>
        public const int LGTaskName3720 = 750443499;
        /// <summary>
        /// LG-TaskConfig-Task-10036-Name-38-2-0
        /// 升级裁缝铺到2级
        /// </summary>
        public const int LGTaskName3820 = 1619097163;
        /// <summary>
        /// LG-TaskConfig-Task-10037-Name-39-2-0
        /// 打造绿色防具
        /// </summary>
        public const int LGTaskName3920 = 231819135;
        /// <summary>
        /// LG-TaskConfig-Task-10037-Description-39-3-0
        /// 打造绿色防具1次
        /// </summary>
        public const int LGTaskDescription3930 = 299976569;
        /// <summary>
        /// LG-TaskConfig-Task-10038-Name-40-2-0
        /// 升级炼金商店到2级
        /// </summary>
        public const int LGTaskName4020 = 1783565854;
        /// <summary>
        /// LG-TaskConfig-Task-10039-Name-41-2-0
        /// 打造绿色饰品
        /// </summary>
        public const int LGTaskName4120 = 1318063970;
        /// <summary>
        /// LG-TaskConfig-Task-10039-Description-41-3-0
        /// 打造绿色饰品1次
        /// </summary>
        public const int LGTaskDescription4130 = 2054256324;
        /// <summary>
        /// LG-TaskConfig-Task-10040-Name-42-2-0
        /// 灵魂圣所升到2级
        /// </summary>
        public const int LGTaskName4220 = 1510980587;
        /// <summary>
        /// LG-TaskConfig-Task-10041-Name-43-2-0
        /// 5名英雄升到15级
        /// </summary>
        public const int LGTaskName4320 = 1570933511;
        /// <summary>
        /// LG-TaskConfig-Task-10041-Description-43-3-0
        /// 拥有5个15级英雄
        /// </summary>
        public const int LGTaskDescription4330 = 1607745799;
        /// <summary>
        /// LG-TaskConfig-Task-10042-Name-44-2-0
        /// 通关地下城1-10
        /// </summary>
        public const int LGTaskName4420 = 1232627619;
        /// <summary>
        /// LG-TaskConfig-Task-10043-Description-45-3-0
        /// 招募英雄5次
        /// </summary>
        public const int LGTaskDescription4530 = 19569283;
        /// <summary>
        /// LG-TaskConfig-Task-10044-Name-46-2-0
        /// 派遣英雄去第二张地图
        /// </summary>
        public const int LGTaskName4620 = 33377219;
        /// <summary>
        /// LG-TaskConfig-Task-10044-Description-46-3-0
        /// 派遣英雄去西部荒原探索
        /// </summary>
        public const int LGTaskDescription4630 = 1442893625;
        /// <summary>
        /// LG-TaskConfig-Task-10045-Name-47-2-0
        /// 公会等级升到3级
        /// </summary>
        public const int LGTaskName4720 = 472041447;
        /// <summary>
        /// LG-TaskConfig-Task-10046-Name-48-2-0
        /// 旅店升到30级
        /// </summary>
        public const int LGTaskName4820 = 861574235;
        /// <summary>
        /// LG-TaskConfig-Task-10047-Name-49-2-0
        /// 生产10份夜鳞鱼汤
        /// </summary>
        public const int LGTaskName4920 = 683905631;
        /// <summary>
        /// LG-TaskConfig-Task-10048-Name-50-2-0
        /// 医院升到30级
        /// </summary>
        public const int LGTaskName5020 = 1275202124;
        /// <summary>
        /// LG-TaskConfig-Task-10049-Name-51-2-0
        /// 生产10瓶次级治疗药水
        /// </summary>
        public const int LGTaskName5120 = 599265588;
        /// <summary>
        /// LG-TaskConfig-Task-10050-Name-52-2-0
        /// 升级铁匠铺到3级
        /// </summary>
        public const int LGTaskName5220 = 1545821287;
        /// <summary>
        /// LG-TaskConfig-Task-10051-Name-53-2-0
        /// 打造二阶武器
        /// </summary>
        public const int LGTaskName5320 = 1275094167;
        /// <summary>
        /// LG-TaskConfig-Task-10052-Name-54-2-0
        /// 升级裁缝铺到3级
        /// </summary>
        public const int LGTaskName5420 = 830071091;
        /// <summary>
        /// LG-TaskConfig-Task-10053-Name-55-2-0
        /// 打造二阶防具
        /// </summary>
        public const int LGTaskName5520 = 174520683;
        /// <summary>
        /// LG-TaskConfig-Task-10054-Name-56-2-0
        /// 领取一次挂机奖励
        /// </summary>
        public const int LGTaskName5620 = 1450664183;
        /// <summary>
        /// LG-TaskConfig-Task-10055-Name-57-2-0
        /// 升级炼金商店到3级
        /// </summary>
        public const int LGTaskName5720 = 739034055;
        /// <summary>
        /// LG-TaskConfig-Task-10056-Name-58-2-0
        /// 打造二阶饰品
        /// </summary>
        public const int LGTaskName5820 = 1043712859;
        /// <summary>
        /// LG-TaskConfig-Task-10057-Name-59-2-0
        /// 通关地下城2-5
        /// </summary>
        public const int LGTaskName5920 = 35954435;
        /// <summary>
        /// LG-TaskConfig-Task-10058-Name-60-2-0
        /// 灵魂圣所升到3级
        /// </summary>
        public const int LGTaskName6020 = 666375626;
        /// <summary>
        /// LG-TaskConfig-Task-10059-Name-61-2-0
        /// 集结2
        /// </summary>
        public const int LGTaskName6120 = 996426410;
        /// <summary>
        /// LG-TaskConfig-Task-10059-Description-61-3-0
        /// 集结去法戈地矿洞
        /// </summary>
        public const int LGTaskDescription6130 = 1649792296;
        /// <summary>
        /// LG-TaskConfig-Task-10060-Name-62-2-0
        /// 公会等级升到4级
        /// </summary>
        public const int LGTaskName6220 = 2120639595;
        /// <summary>
        /// LG-TaskConfig-Task-10061-Name-63-2-0
        /// 旅店升到40级
        /// </summary>
        public const int LGTaskName6320 = 727792683;
        /// <summary>
        /// LG-TaskConfig-Task-10063-Name-65-2-0
        /// 药店升到40级
        /// </summary>
        public const int LGTaskName6520 = 408387147;
        /// <summary>
        /// LG-TaskConfig-Task-10063-Description-65-3-0
        /// 医院升到40级
        /// </summary>
        public const int LGTaskDescription6530 = 1749708463;
        /// <summary>
        /// LG-TaskConfig-Task-10065-Name-67-2-0
        /// 升级铁匠铺到4级
        /// </summary>
        public const int LGTaskName6720 = 1751003;
        /// <summary>
        /// LG-TaskConfig-Task-10066-Name-68-2-0
        /// 打造二阶绿色武器
        /// </summary>
        public const int LGTaskName6820 = 1480197787;
        /// <summary>
        /// LG-TaskConfig-Task-10068-Name-70-2-0
        /// 升级裁缝铺到4级
        /// </summary>
        public const int LGTaskName7020 = 372969804;
        /// <summary>
        /// LG-TaskConfig-Task-10069-Name-71-2-0
        /// 打造二阶绿色防具
        /// </summary>
        public const int LGTaskName7120 = 306465240;
        /// <summary>
        /// LG-TaskConfig-Task-10072-Name-74-2-0
        /// 升级炼金商店到4级
        /// </summary>
        public const int LGTaskName7420 = 1822024275;
        /// <summary>
        /// LG-TaskConfig-Task-10073-Name-75-2-0
        /// 打造二阶绿色饰品
        /// </summary>
        public const int LGTaskName7520 = 582289551;
        /// <summary>
        /// LG-TaskConfig-Task-10074-Name-76-2-0
        /// 通关地下城2-10
        /// </summary>
        public const int LGTaskName7620 = 1169089527;
        /// <summary>
        /// LG-TaskConfig-Task-10078-Name-80-2-0
        /// 通关地下城2-15
        /// </summary>
        public const int LGTaskName8020 = 939387238;
        /// <summary>
        /// LG-TaskConfig-Task-10079-Name-81-2-0
        /// 公会等级升到5级
        /// </summary>
        public const int LGTaskName8120 = 296646578;
        /// <summary>
        /// LG-TaskConfig-Task-10081-Name-83-2-0
        /// 升级铁匠铺到5级
        /// </summary>
        public const int LGTaskName8320 = 596971751;
        /// <summary>
        /// LG-TaskConfig-Task-10082-Name-84-2-0
        /// 打造二阶蓝色武器
        /// </summary>
        public const int LGTaskName8420 = 160480851;
        /// <summary>
        /// LG-TaskConfig-Task-10084-Name-86-2-0
        /// 旅店升到50级
        /// </summary>
        public const int LGTaskName8620 = 1223154795;
        /// <summary>
        /// LG-TaskConfig-Task-10086-Name-88-2-0
        /// 药店升到50级
        /// </summary>
        public const int LGTaskName8820 = 1006414603;
        /// <summary>
        /// LG-TaskConfig-Task-10088-Name-90-2-0
        /// 升级裁缝铺到5级
        /// </summary>
        public const int LGTaskName9020 = 1736148580;
        /// <summary>
        /// LG-TaskConfig-Task-10089-Name-91-2-0
        /// 打造二阶蓝色防具
        /// </summary>
        public const int LGTaskName9120 = 1138418148;
        /// <summary>
        /// LG-TaskConfig-Task-10091-Name-93-2-0
        /// 升级炼金商店到5级
        /// </summary>
        public const int LGTaskName9320 = 9075847;
        /// <summary>
        /// LG-TaskConfig-Task-10092-Name-94-2-0
        /// 打造二阶蓝色饰品
        /// </summary>
        public const int LGTaskName9420 = 1149719443;
        /// <summary>
        /// LG-TaskConfig-Task-10097-Name-99-2-0
        /// 通关地下城2-30
        /// </summary>
        public const int LGTaskName9920 = 2115812251;
        /// <summary>
        /// LG-TaskConfig-Task-10097-Description-99-3-0
        /// 通关地下城2-20
        /// </summary>
        public const int LGTaskDescription9930 = 1833246505;
        /// <summary>
        /// LG-TaskConfig-Task-10099-Name-101-2-0
        /// 派遣英雄去第三张地图
        /// </summary>
        public const int LGTaskName10120 = 1058406565;
        /// <summary>
        /// LG-TaskConfig-Task-10099-Description-101-3-0
        /// 派遣英雄去贫瘠之地
        /// </summary>
        public const int LGTaskDescription10130 = 1270456141;
        /// <summary>
        /// LG-TaskConfig-Task-10100-Name-102-2-0
        /// 通关地下城3-4
        /// </summary>
        public const int LGTaskName10220 = 1568378375;
        /// <summary>
        /// LG-TaskConfig-Task-10101-Name-103-2-0
        /// 集结6
        /// </summary>
        public const int LGTaskName10320 = 148189801;
        /// <summary>
        /// LG-TaskConfig-Task-10101-Description-103-3-0
        /// 集结玉石矿洞1次
        /// </summary>
        public const int LGTaskDescription10330 = 1825642349;
        /// <summary>
        /// LG-TaskConfig-Task-10102-Name-104-2-0
        /// 公会等级升到6级
        /// </summary>
        public const int LGTaskName10420 = 157899051;
        /// <summary>
        /// LG-TaskConfig-Task-10103-Name-105-2-0
        /// 旅店升到60级
        /// </summary>
        public const int LGTaskName10520 = 1166829001;
        /// <summary>
        /// LG-TaskConfig-Task-10104-Name-106-2-0
        /// 生产10份腌制鲑鱼
        /// </summary>
        public const int LGTaskName10620 = 1192269007;
        /// <summary>
        /// LG-TaskConfig-Task-10105-Name-107-2-0
        /// 药店升到60级
        /// </summary>
        public const int LGTaskName10720 = 84846969;
        /// <summary>
        /// LG-TaskConfig-Task-10106-Name-108-2-0
        /// 生产10瓶治疗药水
        /// </summary>
        public const int LGTaskName10820 = 1198094315;
        /// <summary>
        /// LG-TaskConfig-Task-10107-Name-109-2-0
        /// 升级铁匠铺到6级
        /// </summary>
        public const int LGTaskName10920 = 66091625;
        /// <summary>
        /// LG-TaskConfig-Task-10108-Name-110-2-0
        /// 打造二阶紫色武器
        /// </summary>
        public const int LGTaskName11020 = 87509880;
        /// <summary>
        /// LG-TaskConfig-Task-10110-Name-112-2-0
        /// 升级裁缝铺到6级
        /// </summary>
        public const int LGTaskName11220 = 1497085569;
        /// <summary>
        /// LG-TaskConfig-Task-10111-Name-113-2-0
        /// 打造二阶紫色防具
        /// </summary>
        public const int LGTaskName11320 = 1515249795;
        /// <summary>
        /// LG-TaskConfig-Task-10113-Name-115-2-0
        /// 升级炼金商店到6级
        /// </summary>
        public const int LGTaskName11520 = 516025403;
        /// <summary>
        /// LG-TaskConfig-Task-10114-Name-116-2-0
        /// 打造二阶紫色饰品
        /// </summary>
        public const int LGTaskName11620 = 1818657737;
        /// <summary>
        /// LG-TaskConfig-Task-10115-Name-117-2-0
        /// 灵魂圣所升到5级
        /// </summary>
        public const int LGTaskName11720 = 880978059;
        /// <summary>
        /// LG-TaskConfig-Task-10116-Name-118-2-0
        /// 通关地下城3-12
        /// </summary>
        public const int LGTaskName11820 = 438758941;
        /// <summary>
        /// LG-TaskConfig-Task-10118-Name-120-2-0
        /// 通关地下城3-16
        /// </summary>
        public const int LGTaskName12020 = 306561676;
        /// <summary>
        /// LG-TaskConfig-Task-10120-Name-122-2-0
        /// 通关地下城3-20
        /// </summary>
        public const int LGTaskName12220 = 628307023;
        /// <summary>
        /// LG-TaskConfig-Task-10122-Name-124-2-0
        /// 通关地下城3-25
        /// </summary>
        public const int LGTaskName12420 = 1502052083;
        /// <summary>
        /// LG-TaskConfig-Task-10123-Name-125-2-0
        /// 通关地下城3-30
        /// </summary>
        public const int LGTaskName12520 = 2066301985;
        /// <summary>
        /// LG-TaskConfig-Task-10124-Name-126-2-0
        /// 通关地下城4-5
        /// </summary>
        public const int LGTaskName12620 = 1265926791;
        /// <summary>
        /// LG-TaskConfig-Task-10125-Name-127-2-0
        /// 通关地下城4-10
        /// </summary>
        public const int LGTaskName12720 = 164030577;
        /// <summary>
        /// LG-TaskConfig-Task-10126-Name-128-2-0
        /// 通关地下城4-15
        /// </summary>
        public const int LGTaskName12820 = 1025842227;
        /// <summary>
        /// LG-TaskConfig-Task-10127-Name-129-2-0
        /// 通关地下城4-20
        /// </summary>
        public const int LGTaskName12920 = 1655342993;
        /// <summary>
        /// LG-TaskConfig-Task-10128-Name-130-2-0
        /// 通关地下城4-25
        /// </summary>
        public const int LGTaskName13020 = 1881726864;
        /// <summary>
        /// LG-TaskConfig-Task-10129-Name-131-2-0
        /// 通关地下城4-30
        /// </summary>
        public const int LGTaskName13120 = 2053040746;
        /// <summary>
        /// LG-TaskConfig-Task-10130-Name-132-2-0
        /// 通关地下城5-5
        /// </summary>
        public const int LGTaskName13220 = 790885109;
        /// <summary>
        /// LG-TaskConfig-Task-10131-Name-133-2-0
        /// 通关地下城5-10
        /// </summary>
        public const int LGTaskName13320 = 5626055;
        /// <summary>
        /// LG-TaskConfig-Task-10132-Name-134-2-0
        /// 通关地下城5-15
        /// </summary>
        public const int LGTaskName13420 = 699177817;
        /// <summary>
        /// LG-TaskConfig-Task-10133-Name-135-2-0
        /// 通关地下城5-20
        /// </summary>
        public const int LGTaskName13520 = 1222917783;
        /// <summary>
        /// LG-TaskConfig-Task-10134-Name-136-2-0
        /// 通关地下城5-25
        /// </summary>
        public const int LGTaskName13620 = 1048996269;
        /// <summary>
        /// LG-TaskConfig-Task-10135-Name-137-2-0
        /// 通关地下城5-30
        /// </summary>
        public const int LGTaskName13720 = 2037458703;
        /// <summary>
        /// LG-TaskConfig-Task-40001-Name-138-2-0
        /// 藏品探索
        /// </summary>
        public const int LGTaskName13820 = 1336324659;
        /// <summary>
        /// LG-TaskConfig-Task-41001-Name-163-2-0
        /// 宠物捕捉
        /// </summary>
        public const int LGTaskName16320 = 875578312;
        /// <summary>
        /// LG-TaskConfig-Task-42001-Name-188-2-0
        /// 英雄招募中消耗钻石
        /// </summary>
        public const int LGTaskName18820 = 1431306934;
        /// <summary>
        /// LG-TaskConfig-Task-43001-Name-196-2-0
        /// 专精书抄录
        /// </summary>
        public const int LGTaskName19620 = 897850926;
        /// <summary>
        /// LG-TaskConfig-Task-43001-Description-196-3-0
        /// 专精书抄录1次
        /// </summary>
        public const int LGTaskDescription19630 = 2043792504;
        /// <summary>
        /// LG-TaskConfig-Task-43002-Description-197-3-0
        /// 专精书抄录2次
        /// </summary>
        public const int LGTaskDescription19730 = 1020237398;
        /// <summary>
        /// LG-TaskConfig-Task-43003-Description-198-3-0
        /// 专精书抄录3次
        /// </summary>
        public const int LGTaskDescription19830 = 708213488;
        /// <summary>
        /// LG-TaskConfig-Task-43004-Description-199-3-0
        /// 专精书抄录4次
        /// </summary>
        public const int LGTaskDescription19930 = 1237855746;
        /// <summary>
        /// LG-TaskConfig-Task-43005-Description-200-3-0
        /// 专精书抄录5次
        /// </summary>
        public const int LGTaskDescription20030 = 736646434;
        /// <summary>
        /// LG-TaskConfig-Task-43006-Description-201-3-0
        /// 专精书抄录6次
        /// </summary>
        public const int LGTaskDescription20130 = 1051555980;
        /// <summary>
        /// LG-TaskConfig-Task-43007-Description-202-3-0
        /// 专精书抄录7次
        /// </summary>
        public const int LGTaskDescription20230 = 1288891170;
        /// <summary>
        /// LG-TaskConfig-Task-43008-Description-203-3-0
        /// 专精书抄录8次
        /// </summary>
        public const int LGTaskDescription20330 = 390006152;
        /// <summary>
        /// LG-TaskConfig-Task-43009-Description-204-3-0
        /// 专精书抄录9次
        /// </summary>
        public const int LGTaskDescription20430 = 1132947442;
        /// <summary>
        /// LG-TaskConfig-Task-43010-Description-205-3-0
        /// 专精书抄录10次
        /// </summary>
        public const int LGTaskDescription20530 = 280826503;
        /// <summary>
        /// LG-TaskConfig-Task-43011-Description-206-3-0
        /// 专精书抄录11次
        /// </summary>
        public const int LGTaskDescription20630 = 1975834765;
        /// <summary>
        /// LG-TaskConfig-Task-43012-Description-207-3-0
        /// 专精书抄录12次
        /// </summary>
        public const int LGTaskDescription20730 = 2146871607;
        /// <summary>
        /// LG-TaskConfig-Task-43013-Description-208-3-0
        /// 专精书抄录13次
        /// </summary>
        public const int LGTaskDescription20830 = 1652438577;
        /// <summary>
        /// LG-TaskConfig-Task-43014-Description-209-3-0
        /// 专精书抄录14次
        /// </summary>
        public const int LGTaskDescription20930 = 573112567;
        /// <summary>
        /// LG-TaskConfig-Task-43015-Description-210-3-0
        /// 专精书抄录15次
        /// </summary>
        public const int LGTaskDescription21030 = 1774931550;
        /// <summary>
        /// LG-TaskConfig-Task-43016-Description-211-3-0
        /// 专精书抄录16次
        /// </summary>
        public const int LGTaskDescription21130 = 1899503536;
        /// <summary>
        /// LG-TaskConfig-Task-43017-Description-212-3-0
        /// 专精书抄录17次
        /// </summary>
        public const int LGTaskDescription21230 = 1196216874;
        /// <summary>
        /// LG-TaskConfig-Task-43018-Description-213-3-0
        /// 专精书抄录18次
        /// </summary>
        public const int LGTaskDescription21330 = 124550672;
        /// <summary>
        /// LG-TaskConfig-Task-43019-Description-214-3-0
        /// 专精书抄录19次
        /// </summary>
        public const int LGTaskDescription21430 = 562992054;
        /// <summary>
        /// LG-TaskConfig-Task-43020-Description-215-3-0
        /// 专精书抄录20次
        /// </summary>
        public const int LGTaskDescription21530 = 1708276685;
        /// <summary>
        /// LG-TaskConfig-Task-43021-Description-216-3-0
        /// 专精书抄录21次
        /// </summary>
        public const int LGTaskDescription21630 = 1818927635;
        /// <summary>
        /// LG-TaskConfig-Task-43022-Description-217-3-0
        /// 专精书抄录22次
        /// </summary>
        public const int LGTaskDescription21730 = 996294113;
        /// <summary>
        /// LG-TaskConfig-Task-43023-Description-218-3-0
        /// 专精书抄录23次
        /// </summary>
        public const int LGTaskDescription21830 = 399947883;
        /// <summary>
        /// LG-TaskConfig-Task-43024-Description-219-3-0
        /// 专精书抄录24次
        /// </summary>
        public const int LGTaskDescription21930 = 324725717;
        /// <summary>
        /// LG-TaskConfig-Task-43025-Description-220-3-0
        /// 专精书抄录25次
        /// </summary>
        public const int LGTaskDescription22030 = 1086352022;
        /// <summary>
        /// LG-TaskConfig-Task-20001-Name-221-2-0
        /// 酒馆达到1级
        /// </summary>
        public const int LGTaskName22120 = 2052342474;
        /// <summary>
        /// LG-TaskConfig-Task-20002-Name-222-2-0
        /// 酒馆达到2级
        /// </summary>
        public const int LGTaskName22220 = 32982896;
        /// <summary>
        /// LG-TaskConfig-Task-20003-Name-223-2-0
        /// 酒馆达到3级
        /// </summary>
        public const int LGTaskName22320 = 864233958;
        /// <summary>
        /// LG-TaskConfig-Task-20004-Name-224-2-0
        /// 酒馆达到4级
        /// </summary>
        public const int LGTaskName22420 = 123623856;
        /// <summary>
        /// LG-TaskConfig-Task-20005-Name-225-2-0
        /// 酒馆达到5级
        /// </summary>
        public const int LGTaskName22520 = 868905250;
        /// <summary>
        /// LG-TaskConfig-Task-50001-Name-231-2-0
        /// 采购物资
        /// </summary>
        public const int LGTaskName23120 = 956349188;
        /// <summary>
        /// LG-TaskConfig-Task-50001-Description-231-3-0
        /// 征战在即，前往采购充足物资，为战斗做好万全准备。
        /// </summary>
        public const int LGTaskDescription23130 = 1474668438;
        /// <summary>
        /// LG-TaskConfig-Task-50002-Name-232-2-0
        /// 英雄上阵
        /// </summary>
        public const int LGTaskName23220 = 1757114050;
        /// <summary>
        /// LG-TaskConfig-Task-50002-Description-232-3-0
        /// 村庄逐渐繁荣，可入驻更多英雄了。
        /// </summary>
        public const int LGTaskDescription23230 = 122001650;
        /// <summary>
        /// LG-TaskConfig-Task-50003-Name-233-2-0
        /// 3星挑战1
        /// </summary>
        public const int LGTaskName23320 = 1125448560;
        /// <summary>
        /// LG-TaskConfig-Task-50003-Description-233-3-0
        /// 霍尔山山脚最近魔物泛滥，村民不得安宁，你快去把这些怪物清理干净。
        /// </summary>
        public const int LGTaskDescription23330 = 656762538;
        /// <summary>
        /// LG-TaskConfig-Task-50004-Name-234-2-0
        /// 地下城1
        /// </summary>
        public const int LGTaskName23420 = 1313173914;
        /// <summary>
        /// LG-TaskConfig-Task-50004-Description-234-3-0
        /// 地下城前路已开，勇敢打通 1 至 5 层，证明你的基础实力。
        /// </summary>
        public const int LGTaskDescription23430 = 450406006;
        /// <summary>
        /// LG-TaskConfig-Task-50005-Name-235-2-0
        /// 3星挑战2
        /// </summary>
        public const int LGTaskName23520 = 448266276;
        /// <summary>
        /// LG-TaskConfig-Task-50005-Description-235-3-0
        /// 霍尔山中段不断有怪物出没，附近营地告急，你赶紧过去平定这场骚乱。
        /// </summary>
        public const int LGTaskDescription23530 = 856320222;
        /// <summary>
        /// LG-TaskConfig-Task-50006-Description-236-3-0
        /// 挑战继续，打通地下城 1 至 10 层，向着更高难度稳步前进。
        /// </summary>
        public const int LGTaskDescription23630 = 1135901682;
        /// <summary>
        /// LG-TaskConfig-Task-50007-Name-237-2-0
        /// 3星挑战3
        /// </summary>
        public const int LGTaskName23720 = 626392568;
        /// <summary>
        /// LG-TaskConfig-Task-50007-Description-237-3-0
        /// 霍尔山深处有凶兽在四处破坏，再不处理后果严重，你去把它们彻底制服。
        /// </summary>
        public const int LGTaskDescription23730 = 1438071386;
        /// <summary>
        /// LG-TaskConfig-Task-50008-Name-238-2-0
        /// 招兵买马
        /// </summary>
        public const int LGTaskName23820 = 1726262858;
        /// <summary>
        /// LG-TaskConfig-Task-50008-Description-238-3-0
        /// 营地人手紧缺，快去招募可靠勇士，壮大我们的探险队伍。
        /// </summary>
        public const int LGTaskDescription23830 = 740621534;
        /// <summary>
        /// LG-TaskConfig-Task-50009-Name-239-2-0
        /// 三星挑战1
        /// </summary>
        public const int LGTaskName23920 = 762992116;
        /// <summary>
        /// LG-TaskConfig-Task-50009-Description-239-3-0
        /// 致命矿井入口被畸变怪物占领了，矿工无法作业，你去肃清隐患打通道路。
        /// </summary>
        public const int LGTaskDescription23930 = 2074544022;
        /// <summary>
        /// LG-TaskConfig-Task-50010-Name-240-2-0
        /// 集结！
        /// </summary>
        public const int LGTaskName24020 = 293580738;
        /// <summary>
        /// LG-TaskConfig-Task-50010-Description-240-3-0
        /// 为应对危机，发起三次集结，召集同伴一同征战。
        /// </summary>
        public const int LGTaskDescription24030 = 130570780;
        /// <summary>
        /// LG-TaskConfig-Task-50011-Name-241-2-0
        /// 三星挑战2
        /// </summary>
        public const int LGTaskName24120 = 765029220;
        /// <summary>
        /// LG-TaskConfig-Task-50011-Description-241-3-0
        /// 致命矿井的坑道里怪物越来越多，已经影响通行，你去把它们全部清理掉。
        /// </summary>
        public const int LGTaskDescription24130 = 1857564020;
        /// <summary>
        /// LG-TaskConfig-Task-50013-Name-243-2-0
        /// 三星挑战3
        /// </summary>
        public const int LGTaskName24320 = 243070200;
        /// <summary>
        /// LG-TaskConfig-Task-50013-Description-243-3-0
        /// 致命矿井中层秩序混乱，怪物成群作乱，你快去平息祸乱，恢复这里的安全。
        /// </summary>
        public const int LGTaskDescription24330 = 941141684;
        /// <summary>
        /// LG-TaskConfig-Task-50015-Name-245-2-0
        /// 三星挑战4
        /// </summary>
        public const int LGTaskName24520 = 813964156;
        /// <summary>
        /// LG-TaskConfig-Task-50015-Description-245-3-0
        /// 致命矿井深处又黑又危险，不少冒险者失联，你去探查情况并破解危机。
        /// </summary>
        public const int LGTaskDescription24530 = 1471494108;
        /// <summary>
        /// LG-TaskConfig-Task-50016-Description-246-3-0
        /// 地下城危机加剧，全力通关 1 至 15 层，展现你真正的战力。
        /// </summary>
        public const int LGTaskDescription24630 = 1443163556;
        /// <summary>
        /// LG-TaskConfig-Task-50017-Name-247-2-0
        /// 三星挑战5
        /// </summary>
        public const int LGTaskName24720 = 1748152888;
        /// <summary>
        /// LG-TaskConfig-Task-50017-Description-247-3-0
        /// 致命矿井核心区域盘踞着强大魔物，是最大威胁，你去把它们全部清剿。
        /// </summary>
        public const int LGTaskDescription24730 = 1553839404;
        /// <summary>
        /// LG-TaskConfig-Task-50018-Name-248-2-0
        /// 地下城2
        /// </summary>
        public const int LGTaskName24820 = 1480627314;
        /// <summary>
        /// LG-TaskConfig-Task-50018-Description-248-3-0
        /// 突破层层险阻，将地下城 1 至 20 层全部打通，迈向新高度。
        /// </summary>
        public const int LGTaskDescription24830 = 426260572;
        /// <summary>
        /// LG-TaskConfig-Task-50019-Name-249-2-0
        /// 三星挑战6
        /// </summary>
        public const int LGTaskName24920 = 1730330196;
        /// <summary>
        /// LG-TaskConfig-Task-50019-Description-249-3-0
        /// 致命矿井底层被邪恶力量污染，诅咒不断扩散，你去找到源头并彻底终结。
        /// </summary>
        public const int LGTaskDescription24930 = 1285553380;
        /// <summary>
        /// LG-TaskConfig-Task-50021-Description-251-3-0
        /// 尖叫洞穴外层全是吵闹的尖叫怪，骚扰路人，你去把它们全部赶走。
        /// </summary>
        public const int LGTaskDescription25130 = 1712554654;
        /// <summary>
        /// LG-TaskConfig-Task-50023-Description-253-3-0
        /// 尖叫洞穴中层哀嚎声不断，妖物躁动不安，你过去镇压一下，恢复平静。
        /// </summary>
        public const int LGTaskDescription25330 = 45311602;
        /// <summary>
        /// LG-TaskConfig-Task-50025-Description-255-3-0
        /// 尖叫洞穴深处妖物横行，已经危害周边，你立刻过去把它们全部肃清。
        /// </summary>
        public const int LGTaskDescription25530 = 1439032950;
        /// <summary>
        /// LG-TaskConfig-Task-50027-Description-257-3-0
        /// 尖叫洞穴更深处藏着不为人知的危险，你进去探查一番，找出解决办法。
        /// </summary>
        public const int LGTaskDescription25730 = 1236258194;
        /// <summary>
        /// LG-TaskConfig-Task-50028-Description-258-3-0
        /// 地下城 25 层障碍重重，很多人止步于此，你用实力把它们全部打通。
        /// </summary>
        public const int LGTaskDescription25830 = 1674851202;
        /// <summary>
        /// LG-TaskConfig-Task-50029-Description-259-3-0
        /// 尖叫洞穴最深处出现了恐惧之源，力量很强，你勇敢前去把它击溃。
        /// </summary>
        public const int LGTaskDescription25930 = 201653582;
        /// <summary>
        /// LG-TaskConfig-Task-50030-Description-260-3-0
        /// 继续提升自己，把地下城 30 层全部通关，证明你是真正的勇者。
        /// </summary>
        public const int LGTaskDescription26030 = 894879244;
        /// <summary>
        /// LG-TaskConfig-Task-50031-Description-261-3-0
        /// 尖叫洞穴底层被可怕诅咒笼罩，再不阻止会扩散，你去把诅咒彻底终结。
        /// </summary>
        public const int LGTaskDescription26130 = 224556312;
        /// <summary>
        /// LG-TaskConfig-Task-50033-Description-263-3-0
        /// 霍尔山的怪物并没有完全消失，余孽又开始作乱，你再去一趟把它们清干净。
        /// </summary>
        public const int LGTaskDescription26330 = 1083733888;
        /// <summary>
        /// LG-TaskConfig-Task-50035-Description-265-3-0
        /// 霍尔山中段的乱源还没解决，怪物再次聚集，你再去平定纷争保护村民。
        /// </summary>
        public const int LGTaskDescription26530 = 960496152;
        /// <summary>
        /// LG-TaskConfig-Task-50037-Description-267-3-0
        /// 霍尔山深处的凶兽变得更强了，普通冒险者挡不住，你去把它们全部消灭。
        /// </summary>
        public const int LGTaskDescription26730 = 1913642224;
        /// <summary>
        /// LG-TaskConfig-Task-50039-Description-269-3-0
        /// 霍尔山腹地比之前更危险，里面藏着不少强敌，你深入进去把它们斩除。
        /// </summary>
        public const int LGTaskDescription26930 = 933109080;
        /// <summary>
        /// LG-TaskConfig-Task-50040-Description-270-3-0
        /// 你的实力已经明显提升，去挑战第二章地下城前五层，把它们顺利打通。
        /// </summary>
        public const int LGTaskDescription27030 = 952530710;
        /// <summary>
        /// LG-TaskConfig-Task-50041-Description-271-3-0
        /// 霍尔山深处有不少敌人巢穴，不断刷出怪物，你去把这些巢穴全部端掉。
        /// </summary>
        public const int LGTaskDescription27130 = 1719219070;
        /// <summary>
        /// LG-TaskConfig-Task-50042-Description-272-3-0
        /// 继续向前突破，把第二章地下城前十层全部打通，向着更高难度前进。
        /// </summary>
        public const int LGTaskDescription27230 = 536173826;
        /// <summary>
        /// LG-TaskConfig-Task-50043-Description-273-3-0
        /// 霍尔山最底层还有巨大威胁，一直没被解决，这次交给你去彻底终结。
        /// </summary>
        public const int LGTaskDescription27330 = 172951522;
        /// <summary>
        /// LG-TaskConfig-Task-50045-Description-275-3-0
        /// 中等难度的致命矿井里，怪物更强更凶，你去把这些畸变怪全部肃清。
        /// </summary>
        public const int LGTaskDescription27530 = 824313318;
        /// <summary>
        /// LG-TaskConfig-Task-50047-Description-277-3-0
        /// 中等矿井通道里骚乱再起，敌人数量大增，你去平定恢复矿区秩序。
        /// </summary>
        public const int LGTaskDescription27730 = 716630706;
        /// <summary>
        /// LG-TaskConfig-Task-50049-Description-279-3-0
        /// 中等矿井中层出现凶猛恶兽，矿工不敢靠近，你去镇压守护大家安全。
        /// </summary>
        public const int LGTaskDescription27930 = 1301591646;
        /// <summary>
        /// LG-TaskConfig-Task-50051-Description-281-3-0
        /// 中等矿井深处比以前更危险，暗藏很多陷阱和怪物，你去探查破解危机。
        /// </summary>
        public const int LGTaskDescription28130 = 855115516;
        /// <summary>
        /// LG-TaskConfig-Task-50052-Description-282-3-0
        /// 再接再厉不要停，把第二章地下城前 15 层全部打通，展现你的实力。
        /// </summary>
        public const int LGTaskDescription28230 = 1180506508;
        /// <summary>
        /// LG-TaskConfig-Task-50053-Description-283-3-0
        /// 中等矿井核心被很多强敌包围，你去把它们清掉，平定这里的混乱。
        /// </summary>
        public const int LGTaskDescription28330 = 812827508;
        /// <summary>
        /// LG-TaskConfig-Task-50054-Description-284-3-0
        /// 继续努力提升，把第二章地下城前 20 层全部打通，挑战更高的关卡。
        /// </summary>
        public const int LGTaskDescription28430 = 1371840932;
        /// <summary>
        /// LG-TaskConfig-Task-50055-Description-285-3-0
        /// 中等矿井底层的诅咒还没消失，一直在害人，你去把它彻底根除。
        /// </summary>
        public const int LGTaskDescription28530 = 217054212;
        /// <summary>
        /// LG-TaskConfig-Task-50057-Description-287-3-0
        /// 中等难度的尖叫洞穴怪啸不断，妖邪比以前更强，你去把它们赶走。
        /// </summary>
        public const int LGTaskDescription28730 = 159781996;
        /// <summary>
        /// LG-TaskConfig-Task-50059-Description-289-3-0
        /// 中等洞穴中层的恐惧力量在凝聚，再不处理会出事，你过去镇压稳住。
        /// </summary>
        public const int LGTaskDescription28930 = 653809116;
        /// <summary>
        /// LG-TaskConfig-Task-50061-Description-291-3-0
        /// 中等洞穴深处被妖邪占据，环境越来越差，你去清理还这里一片安宁。
        /// </summary>
        public const int LGTaskDescription29130 = 590935686;
        /// <summary>
        /// LG-TaskConfig-Task-50063-Description-293-3-0
        /// 中等洞穴秘境危险大幅提升，暗藏很多秘密，你深入探索找出破局关键。
        /// </summary>
        public const int LGTaskDescription29330 = 224818010;
        /// <summary>
        /// LG-TaskConfig-Task-50064-Description-294-3-0
        /// 继续往前推进，把第二章地下城 25 层全部打通，离终点更近一步。
        /// </summary>
        public const int LGTaskDescription29430 = 1287658178;
        /// <summary>
        /// LG-TaskConfig-Task-50065-Description-295-3-0
        /// 中等洞穴最深处出现类似心魔的怪物，专门干扰心智，你去把它打败。
        /// </summary>
        public const int LGTaskDescription29530 = 1598252030;
        /// <summary>
        /// LG-TaskConfig-Task-50066-Description-296-3-0
        /// 突破自己的极限，把第二章地下城 30 层全部打通，成为更强的冒险者。
        /// </summary>
        public const int LGTaskDescription29630 = 1889955446;
        /// <summary>
        /// LG-TaskConfig-Task-50067-Description-297-3-0
        /// 中等洞穴底层的诅咒还在扩散，很多人受影响，你去把诅咒彻底破除。
        /// </summary>
        public const int LGTaskDescription29730 = 2091435290;
        /// <summary>
        /// LG-TaskConfig-Task-50069-Description-299-3-0
        /// 困难难度的霍尔山魔物非常猖獗，普通队伍打不过，敢去清剿这些强敌吗。
        /// </summary>
        public const int LGTaskDescription29930 = 1129126198;
        /// <summary>
        /// LG-TaskConfig-Task-50071-Description-301-3-0
        /// 困难霍尔山一路都是危险和怪物，障碍重重，你披荆斩棘去平定祸乱。
        /// </summary>
        public const int LGTaskDescription30130 = 1021626853;
        /// <summary>
        /// LG-TaskConfig-Task-50073-Description-303-3-0
        /// 困难霍尔山最深处难关极多，怪物强度很高，你去攻克并制服那些凶顽。
        /// </summary>
        public const int LGTaskDescription30330 = 1462620461;
        /// <summary>
        /// LG-TaskConfig-Task-50075-Description-305-3-0
        /// 困难霍尔山里面就像一个魔窟，藏着祸首，你敢进去探查并把它斩杀吗。
        /// </summary>
        public const int LGTaskDescription30530 = 2089122397;
        /// <summary>
        /// LG-TaskConfig-Task-50076-Description-306-3-0
        /// 是时候真正展现实力了，去把第三章地下城前五层全部打通。
        /// </summary>
        public const int LGTaskDescription30630 = 207343797;
        /// <summary>
        /// LG-TaskConfig-Task-50077-Description-307-3-0
        /// 困难霍尔山的强敌全部出动了，拦路无数，你去横扫敌阵一往无前。
        /// </summary>
        public const int LGTaskDescription30730 = 14700389;
        /// <summary>
        /// LG-TaskConfig-Task-50078-Description-308-3-0
        /// 继续向前冲击，把第三章地下城前十层全部打通，不要停下脚步。
        /// </summary>
        public const int LGTaskDescription30830 = 17840893;
        /// <summary>
        /// LG-TaskConfig-Task-50079-Description-309-3-0
        /// 困难霍尔山的祸根一直在深处作怪，你去彻底征服，终结所有威胁。
        /// </summary>
        public const int LGTaskDescription30930 = 447076357;
        /// <summary>
        /// LG-TaskConfig-Task-50081-Description-311-3-0
        /// 困难难度的致命矿井真的很危险，怪物又多又强，你去血战一场荡平它们。
        /// </summary>
        public const int LGTaskDescription31130 = 1827100779;
        /// <summary>
        /// LG-TaskConfig-Task-50083-Description-313-3-0
        /// 困难矿井里到处都是怪物，几乎被包围，你杀出一条血路平定矿区。
        /// </summary>
        public const int LGTaskDescription31330 = 2096591815;
        /// <summary>
        /// LG-TaskConfig-Task-50085-Description-315-3-0
        /// 困难矿井里怪物成群结队，数量惊人，你去把它们全部扫平。
        /// </summary>
        public const int LGTaskDescription31530 = 294848051;
        /// <summary>
        /// LG-TaskConfig-Task-50087-Description-317-3-0
        /// 困难矿井最深处就是龙潭虎穴，一般人不敢进，你敢去斩杀强敌吗。
        /// </summary>
        public const int LGTaskDescription31730 = 1148749175;
        /// <summary>
        /// LG-TaskConfig-Task-50088-Description-318-3-0
        /// 不要停下脚步，把第三章地下城前 15 层全部打通，继续往上冲。
        /// </summary>
        public const int LGTaskDescription31830 = 1781723639;
        /// <summary>
        /// LG-TaskConfig-Task-50089-Description-319-3-0
        /// 困难矿井核心有强力怪物把守，很难突破，你去把它们全部剿灭。
        /// </summary>
        public const int LGTaskDescription31930 = 1107986923;
        /// <summary>
        /// LG-TaskConfig-Task-50090-Description-320-3-0
        /// 继续突破自我，把第三章地下城前 20 层全部打通，挑战更高难度。
        /// </summary>
        public const int LGTaskDescription32030 = 999891477;
        /// <summary>
        /// LG-TaskConfig-Task-50091-Description-321-3-0
        /// 困难矿井的祸患一直没根除，还在不断害人，你去彻底平定终结乱源。
        /// </summary>
        public const int LGTaskDescription32130 = 1707887465;
        /// <summary>
        /// LG-TaskConfig-Task-50093-Description-323-3-0
        /// 困难尖叫洞穴里群魔乱舞，力量极强，你去震慑住这些妖邪。
        /// </summary>
        public const int LGTaskDescription32330 = 1395086033;
        /// <summary>
        /// LG-TaskConfig-Task-50095-Description-325-3-0
        /// 困难洞穴里到处都是致命危险，不要退缩，只管往前冲，扫清所有阻碍。
        /// </summary>
        public const int LGTaskDescription32530 = 558684913;
        /// <summary>
        /// LG-TaskConfig-Task-50097-Description-327-3-0
        /// 困难洞穴深处妖邪遍地，危害极大，你全力清剿，守护这一片区域。
        /// </summary>
        public const int LGTaskDescription32730 = 967469497;
        /// <summary>
        /// LG-TaskConfig-Task-50099-Description-329-3-0
        /// 困难洞穴秘境里藏着很多玄机和谜题，你去探索并全部破解。
        /// </summary>
        public const int LGTaskDescription32930 = 1859112281;
        /// <summary>
        /// LG-TaskConfig-Task-50100-Description-330-3-0
        /// 再往前进一步，把第三章地下城 25 层全部打通，迈向更高峰。
        /// </summary>
        public const int LGTaskDescription33030 = 861898310;
        /// <summary>
        /// LG-TaskConfig-Task-50101-Description-331-3-0
        /// 困难洞穴最深处有超强怪物当道，你去打败它，在这里称雄。
        /// </summary>
        public const int LGTaskDescription33130 = 1901104302;
        /// <summary>
        /// LG-TaskConfig-Task-50102-Description-332-3-0
        /// 挑战自己的极限，把第三章地下城 30 层全部打通，成为一代强者。
        /// </summary>
        public const int LGTaskDescription33230 = 166930130;
        /// <summary>
        /// LG-TaskConfig-Task-50103-Description-333-3-0
        /// 困难洞穴底层出现了强大魔王，威胁极大，交给你去解决这个最终威胁。
        /// </summary>
        public const int LGTaskDescription33330 = 388860314;
        /// <summary>
        /// LG-TaskConfig-Task-50105-Description-335-3-0
        /// 噩梦难度的霍尔山简直就是绝境，进去九死一生，你敢进去死战清剿吗。
        /// </summary>
        public const int LGTaskDescription33530 = 1423482934;
        /// <summary>
        /// LG-TaskConfig-Task-50107-Description-337-3-0
        /// 在噩梦霍尔山里必须浴血奋战，敌人一波接一波，你奋勇破敌平定危机。
        /// </summary>
        public const int LGTaskDescription33730 = 58128634;
        /// <summary>
        /// LG-TaskConfig-Task-50109-Description-339-3-0
        /// 噩梦霍尔山底部就是死局，很多人折在这里，看你能否力挽狂澜破局。
        /// </summary>
        public const int LGTaskDescription33930 = 1447769390;
        /// <summary>
        /// LG-TaskConfig-Task-50111-Description-341-3-0
        /// 噩梦霍尔山的险境超乎想象，几乎逆天，你奋勇前行，把困局全部破除。
        /// </summary>
        public const int LGTaskDescription34130 = 686113832;
        /// <summary>
        /// LG-TaskConfig-Task-50112-Description-342-3-0
        /// 闯过这个难关，把第四章地下城前五层全部打通，开启噩梦征途。
        /// </summary>
        public const int LGTaskDescription34230 = 821252440;
        /// <summary>
        /// LG-TaskConfig-Task-50113-Description-343-3-0
        /// 在噩梦山里只能靠战斗平息一切，你把所有强敌横扫，稳住整个局面。
        /// </summary>
        public const int LGTaskDescription34330 = 1239773728;
        /// <summary>
        /// LG-TaskConfig-Task-50114-Description-344-3-0
        /// 继续往前不要回头，把第四章地下城前十层全部打通。
        /// </summary>
        public const int LGTaskDescription34430 = 342677672;
        /// <summary>
        /// LG-TaskConfig-Task-50115-Description-345-3-0
        /// 噩梦霍尔山的困局极难破解，一般人束手无策，看你能否完美破局。
        /// </summary>
        public const int LGTaskDescription34530 = 793108144;
        /// <summary>
        /// LG-TaskConfig-Task-50117-Description-347-3-0
        /// 噩梦致命矿井难度极高，九死一生，很多人有去无回，你敢去血战吗。
        /// </summary>
        public const int LGTaskDescription34730 = 1882547688;
        /// <summary>
        /// LG-TaskConfig-Task-50119-Description-349-3-0
        /// 噩梦矿井里战斗根本停不下来，敌人源源不断，看你能否坚持并破敌。
        /// </summary>
        public const int LGTaskDescription34930 = 501288664;
        /// <summary>
        /// LG-TaskConfig-Task-50121-Description-351-3-0
        /// 在噩梦矿井深处只能拼命厮杀，稍有不慎就失败，你要杀出生路破解危机。
        /// </summary>
        public const int LGTaskDescription35130 = 1665837850;
        /// <summary>
        /// LG-TaskConfig-Task-50123-Description-353-3-0
        /// 噩梦矿井深处已经像炼狱一样，环境恶劣怪物凶狠，你敢深入斩杀强敌吗。
        /// </summary>
        public const int LGTaskDescription35330 = 1310870310;
        /// <summary>
        /// LG-TaskConfig-Task-50124-Description-354-3-0
        /// 不要退缩害怕，把第四章地下城前 15 层全部打通，成为噩梦克星。
        /// </summary>
        public const int LGTaskDescription35430 = 1136605518;
        /// <summary>
        /// LG-TaskConfig-Task-50125-Description-355-3-0
        /// 噩梦炼狱里怪物横行无忌，没人敢管，你去把它们全部横扫彰显实力。
        /// </summary>
        public const int LGTaskDescription35530 = 1110563602;
        /// <summary>
        /// LG-TaskConfig-Task-50126-Description-356-3-0
        /// 继续勇敢前进，把第四章地下城前 20 层全部打通，无惧噩梦侵袭。
        /// </summary>
        public const int LGTaskDescription35630 = 1161068754;
        /// <summary>
        /// LG-TaskConfig-Task-50127-Description-357-3-0
        /// 噩梦矿井的关卡难度已经拉满，很少有人通关，看你能否完美过关。
        /// </summary>
        public const int LGTaskDescription35730 = 1675375878;
        /// <summary>
        /// LG-TaskConfig-Task-50129-Description-359-3-0
        /// 噩梦尖叫洞穴里到处都是恐惧气息，让人胆寒，你敢直面迎战破除吗。
        /// </summary>
        public const int LGTaskDescription35930 = 854056554;
        /// <summary>
        /// LG-TaskConfig-Task-50131-Description-361-3-0
        /// 噩梦洞穴里的恐惧力量越来越强，压制所有人，你去把它粉碎。
        /// </summary>
        public const int LGTaskDescription36130 = 688761984;
        /// <summary>
        /// LG-TaskConfig-Task-50133-Description-363-3-0
        /// 噩梦洞穴里的恐惧几乎主宰一切，你要直面它，掌控并破掉这个局面。
        /// </summary>
        public const int LGTaskDescription36330 = 2027596016;
        /// <summary>
        /// LG-TaskConfig-Task-50135-Description-365-3-0
        /// 噩梦洞穴已经完全变成炼狱，你进去探险，和里面的怪物一战到底。
        /// </summary>
        public const int LGTaskDescription36530 = 404794912;
        /// <summary>
        /// LG-TaskConfig-Task-50136-Description-366-3-0
        /// 再往前全力冲锋，把第四章地下城 25 层全部打通，成为噩梦征服者。
        /// </summary>
        public const int LGTaskDescription36630 = 1197812836;
        /// <summary>
        /// LG-TaskConfig-Task-50137-Description-367-3-0
        /// 噩梦洞穴最深处就是噩梦之巅，藏着最终恐惧，你去登顶并把它击溃。
        /// </summary>
        public const int LGTaskDescription36730 = 195110768;
        /// <summary>
        /// LG-TaskConfig-Task-50138-Description-368-3-0
        /// 挑战终极难度，把第四章地下城 30 层全部打通，成为噩梦终结者。
        /// </summary>
        public const int LGTaskDescription36830 = 882117924;
        /// <summary>
        /// LG-TaskConfig-Task-50139-Description-369-3-0
        /// 噩梦洞穴的恐惧之源已经完全苏醒，危害极大，由你前去终结消散阴霾。
        /// </summary>
        public const int LGTaskDescription36930 = 368220160;
        /// <summary>
        /// LG-TaskConfig-Task-50141-Description-371-3-0
        /// 地狱难度的霍尔山就是真正炼狱，怪物强到离谱，你敢直面并清剿强敌吗。
        /// </summary>
        public const int LGTaskDescription37130 = 368686646;
        /// <summary>
        /// LG-TaskConfig-Task-50143-Description-373-3-0
        /// 在炼狱一般的地狱山里展开争锋，敌人异常凶猛，你奋勇征战破局而出。
        /// </summary>
        public const int LGTaskDescription37330 = 1675350466;
        /// <summary>
        /// LG-TaskConfig-Task-50145-Description-375-3-0
        /// 地狱霍尔山底部险境丛生，怪物凶残至极，你要傲视群雄，把它们全部制服。
        /// </summary>
        public const int LGTaskDescription37530 = 1794696862;
        /// <summary>
        /// LG-TaskConfig-Task-50147-Description-377-3-0
        /// 地狱级的霍尔山征途步步惊心，危险无处不在，你奋勇征战去征服它。
        /// </summary>
        public const int LGTaskDescription37730 = 1625297410;
        /// <summary>
        /// LG-TaskConfig-Task-50148-Description-378-3-0
        /// 正式踏入地狱难度，把第五章地下城前五层全部打通，成为地狱行者。
        /// </summary>
        public const int LGTaskDescription37830 = 1069359198;
        /// <summary>
        /// LG-TaskConfig-Task-50149-Description-379-3-0
        /// 在地狱山里要成为真正主宰，所有强敌都不是对手，你去横扫称霸一方。
        /// </summary>
        public const int LGTaskDescription37930 = 294458902;
        /// <summary>
        /// LG-TaskConfig-Task-50150-Description-380-3-0
        /// 继续向前冲击，把第五章地下城前十层全部打通，成就地狱霸主。
        /// </summary>
        public const int LGTaskDescription38030 = 1481909160;
        /// <summary>
        /// LG-TaskConfig-Task-50151-Description-381-3-0
        /// 地狱霍尔山的威胁足以毁灭一切，由你前去完美制霸，彻底终结祸端。
        /// </summary>
        public const int LGTaskDescription38130 = 533599672;
        /// <summary>
        /// LG-TaskConfig-Task-50153-Description-383-3-0
        /// 地狱致命矿井就是炼狱现场，没人敢轻易开荒，你去血战扫清所有强敌。
        /// </summary>
        public const int LGTaskDescription38330 = 1885546536;
        /// <summary>
        /// LG-TaskConfig-Task-50155-Description-385-3-0
        /// 在地狱矿井里将要打一场前所未有的硬仗，全力破局平定混乱。
        /// </summary>
        public const int LGTaskDescription38530 = 294958144;
        /// <summary>
        /// LG-TaskConfig-Task-50157-Description-387-3-0
        /// 地狱矿井里全是炼狱级怪物，四处破坏，你去把它们全部扫平守护矿区。
        /// </summary>
        public const int LGTaskDescription38730 = 960257456;
        /// <summary>
        /// LG-TaskConfig-Task-50159-Description-389-3-0
        /// 地狱矿井已经深达九幽之地，阴森恐怖，你敢进去探索斩杀强敌吗。
        /// </summary>
        public const int LGTaskDescription38930 = 937680248;
        /// <summary>
        /// LG-TaskConfig-Task-50160-Description-390-3-0
        /// 勇往直前不要怕，把第五章地下城前 15 层全部打通，化身地狱先锋。
        /// </summary>
        public const int LGTaskDescription39030 = 1432982326;
        /// <summary>
        /// LG-TaskConfig-Task-50161-Description-391-3-0
        /// 在九幽之地里力争称雄，所有怪物都不是对手，横扫强敌彰显真正实力。
        /// </summary>
        public const int LGTaskDescription39130 = 1074078938;
        /// <summary>
        /// LG-TaskConfig-Task-50162-Description-392-3-0
        /// 继续突破极限，把第五章地下城前 20 层全部打通，成为地狱战神。
        /// </summary>
        public const int LGTaskDescription39230 = 154582586;
        /// <summary>
        /// LG-TaskConfig-Task-50163-Description-393-3-0
        /// 地狱矿井的祸患足以波及整片区域，由你前去彻底平定终结乱源。
        /// </summary>
        public const int LGTaskDescription39330 = 1410118694;
        /// <summary>
        /// LG-TaskConfig-Task-50165-Description-395-3-0
        /// 地狱尖叫洞穴已经沦为九幽之地，邪气冲天，你敢前去一探究竟吗。
        /// </summary>
        public const int LGTaskDescription39530 = 637352882;
        /// <summary>
        /// LG-TaskConfig-Task-50167-Description-397-3-0
        /// 地狱洞穴里九幽妖邪到处横行，无人敢挡，你去震慑稳住整个局面。
        /// </summary>
        public const int LGTaskDescription39730 = 2019627526;
        /// <summary>
        /// LG-TaskConfig-Task-50169-Description-399-3-0
        /// 地狱洞穴里怪物疯狂作乱，环境持续恶化，你去清理还这里安宁。
        /// </summary>
        public const int LGTaskDescription39930 = 164376010;
        /// <summary>
        /// LG-TaskConfig-Task-50171-Description-401-3-0
        /// 地狱洞穴已经到达炼狱顶端，藏着最终秘密，你去探索并一战到底。
        /// </summary>
        public const int LGTaskDescription40130 = 590855787;
        /// <summary>
        /// LG-TaskConfig-Task-50172-Description-402-3-0
        /// 冲击巅峰实力，把第五章地下城 25 层全部打通，登顶地狱至尊。
        /// </summary>
        public const int LGTaskDescription40230 = 1246422555;
        /// <summary>
        /// LG-TaskConfig-Task-50173-Description-403-3-0
        /// 在地狱洞穴深处登顶九幽，打败所有对手，成为这里最强的存在。
        /// </summary>
        public const int LGTaskDescription40330 = 881657387;
        /// <summary>
        /// LG-TaskConfig-Task-50174-Description-404-3-0
        /// 完成这场终极挑战，把第五章地下城 30 层全部打通，成就地狱传说。
        /// </summary>
        public const int LGTaskDescription40430 = 1353356203;
        /// <summary>
        /// LG-TaskConfig-Task-50175-Description-405-3-0
        /// 地狱洞穴底层祸乱滔天，邪恶力量快要失控，交给你前去终结还世间安稳。
        /// </summary>
        public const int LGTaskDescription40530 = 1468591587;
        /// <summary>
        /// LG-TaskConfig-Task-60001-Description-406-3-0
        /// 打水去交易行救火
        /// </summary>
        public const int LGTaskDescription40630 = 65146491;
        /// <summary>
        /// LG-TaskConfig-Task-60002-Description-407-3-0
        /// 打水去旅店和医院救火
        /// </summary>
        public const int LGTaskDescription40730 = 1682469041;
        /// <summary>
        /// LG-TaskConfig-Task-60003-Description-408-3-0
        /// 救出受困的英雄
        /// </summary>
        public const int LGTaskDescription40830 = 366074359;
        /// <summary>
        /// LG-TaskConfig-Task-60004-Description-409-3-0
        /// 招募石盾加伦
        /// </summary>
        public const int LGTaskDescription40930 = 542932433;
        /// <summary>
        /// LG-TaskConfig-Task-60101-Description-410-3-0
        /// 使用退伍金修复医院
        /// </summary>
        public const int LGTaskDescription41030 = 2112746739;
        /// <summary>
        /// LG-TaskConfig-Task-60104-Description-413-3-0
        /// 等待加伦疗伤
        /// </summary>
        public const int LGTaskDescription41330 = 699685601;
        /// <summary>
        /// LG-TaskConfig-Task-60105-Description-414-3-0
        /// 观察加伦前往探索
        /// </summary>
        public const int LGTaskDescription41430 = 1527529683;
        /// <summary>
        /// LG-TaskConfig-Task-60106-Description-415-3-0
        /// 与兄弟对话
        /// </summary>
        public const int LGTaskDescription41530 = 852494521;
        /// <summary>
        /// LG-TaskConfig-Task-60112-Description-416-3-0
        /// 去狮鹫管理员吹响哨子
        /// </summary>
        public const int LGTaskDescription41630 = 843811017;
        /// <summary>
        /// LG-TaskConfig-Task-60113-Description-417-3-0
        /// 招募影刃凯
        /// </summary>
        public const int LGTaskDescription41730 = 1257581405;
        /// <summary>
        /// LG-TaskConfig-Task-60114-Description-418-3-0
        /// 招募快枪托比
        /// </summary>
        public const int LGTaskDescription41830 = 1500251805;
        /// <summary>
        /// LG-TaskConfig-Task-60107-Description-419-3-0
        /// 为英雄们修复旅店
        /// </summary>
        public const int LGTaskDescription41930 = 121428230;
        /// <summary>
        /// LG-TaskConfig-Task-60108-Description-420-3-0
        /// 购买1个美味小鱼
        /// </summary>
        public const int LGTaskDescription42030 = 2141416387;
        /// <summary>
        /// LG-TaskConfig-Task-60109-Description-421-3-0
        /// 找旅店老板生产炸鱼
        /// </summary>
        public const int LGTaskDescription42130 = 1874141503;
        /// <summary>
        /// LG-TaskConfig-Task-60110-Description-422-3-0
        /// 等待他们享用炸鱼
        /// </summary>
        public const int LGTaskDescription42230 = 477403408;
        /// <summary>
        /// LG-TaskConfig-Task-60212-Description-424-3-0
        /// 领取医院收入
        /// </summary>
        public const int LGTaskDescription42430 = 452856721;
        /// <summary>
        /// LG-TaskConfig-Task-60218-Description-426-3-0
        /// 吹响狮鹫哨
        /// </summary>
        public const int LGTaskDescription42630 = 1399815577;
        /// <summary>
        /// LG-TaskConfig-Task-60219-Description-427-3-0
        /// 完成一次招募
        /// </summary>
        public const int LGTaskDescription42730 = 917102333;
        /// <summary>
        /// LG-TaskConfig-Task-60220-Description-428-3-0
        /// 集结霍尔山2.旧山道
        /// </summary>
        public const int LGTaskDescription42830 = 1942191804;
        /// <summary>
        /// LG-TaskConfig-Task-60321-Description-429-3-0
        /// 向兄弟了解村庄升级的事
        /// </summary>
        public const int LGTaskDescription42930 = 119605387;
        /// <summary>
        /// LG-TaskConfig-Task-60325-Description-430-3-0
        /// 使村庄等级达到临时营地II
        /// </summary>
        public const int LGTaskDescription43030 = 1780851261;
        /// <summary>
        /// LG-TaskConfig-Task-60327-Description-431-3-0
        /// 累计招募次数
        /// </summary>
        public const int LGTaskDescription43130 = 822323576;
        /// <summary>
        /// LG-TaskConfig-Task-60329-Description-432-3-0
        /// 通关霍尔山2.旧山道
        /// </summary>
        public const int LGTaskDescription43230 = 1426257547;
        /// <summary>
        /// LG-TaskConfig-Task-60432-Description-433-3-0
        /// 对话铁匠铺老板
        /// </summary>
        public const int LGTaskDescription43330 = 1164629745;
        /// <summary>
        /// LG-TaskConfig-Task-60330-Description-434-3-0
        /// 完成任意一次副本
        /// </summary>
        public const int LGTaskDescription43430 = 1724879615;
        /// <summary>
        /// LG-TaskConfig-Task-60431-Description-435-3-0
        /// 领取副本税金分红
        /// </summary>
        public const int LGTaskDescription43530 = 1141330158;
        /// <summary>
        /// LG-TaskConfig-Task-60434-Description-436-3-0
        /// 制造法杖并交易给蕾姆
        /// </summary>
        public const int LGTaskDescription43630 = 81686380;
        /// <summary>
        /// LG-TaskConfig-Task-60435-Description-437-3-0
        /// 制造火枪并交易给托比
        /// </summary>
        public const int LGTaskDescription43730 = 1373125836;
        /// <summary>
        /// LG-TaskConfig-Task-60540-Description-439-3-0
        /// 让6名英雄装备上武器
        /// </summary>
        public const int LGTaskDescription43930 = 939957525;
        /// <summary>
        /// LG-TaskConfig-Task-60543-Description-440-3-0
        /// 集结霍尔山3.碎石坡
        /// </summary>
        public const int LGTaskDescription44030 = 1097661464;
        /// <summary>
        /// LG-TaskConfig-Task-60651-Description-441-3-0
        /// 提升村庄等级到临时营地III
        /// </summary>
        public const int LGTaskDescription44130 = 624275309;
        /// <summary>
        /// LG-TaskConfig-Task-60644-Description-442-3-0
        /// 对话狮鹫管理员
        /// </summary>
        public const int LGTaskDescription44230 = 2118955106;
        /// <summary>
        /// LG-TaskConfig-Task-60754-Description-444-3-0
        /// 新上阵1名英雄
        /// </summary>
        public const int LGTaskDescription44430 = 1992554766;
        /// <summary>
        /// LG-TaskConfig-Task-60755-Description-445-3-0
        /// 让7名英雄装备上武器
        /// </summary>
        public const int LGTaskDescription44530 = 624301918;
        /// <summary>
        /// LG-TaskConfig-Task-60756-Description-446-3-0
        /// 通关霍尔山4.林间岔路
        /// </summary>
        public const int LGTaskDescription44630 = 1533571854;
        /// <summary>
        /// LG-TaskConfig-Task-60972-Description-447-3-0
        /// 提升村庄等级初级村庄
        /// </summary>
        public const int LGTaskDescription44730 = 2146502837;
        /// <summary>
        /// LG-TaskConfig-Task-60757-Description-448-3-0
        /// 提升探索等级到2级
        /// </summary>
        public const int LGTaskDescription44830 = 890515311;
        /// <summary>
        /// LG-TaskConfig-Task-60861-Description-450-3-0
        /// 首次制作10级绿品武器
        /// </summary>
        public const int LGTaskDescription45030 = 924719454;
        /// <summary>
        /// LG-TaskConfig-Task-60862-Description-451-3-0
        /// 出售刚做好的绿品武器
        /// </summary>
        public const int LGTaskDescription45130 = 1457635808;
        /// <summary>
        /// LG-TaskConfig-Task-60758-Description-452-3-0
        /// 完成绿色稀有度副本
        /// </summary>
        public const int LGTaskDescription45230 = 842494325;
        /// <summary>
        /// LG-TaskConfig-Task-60980-Description-453-3-0
        /// 让3名英雄装备绿品武器
        /// </summary>
        public const int LGTaskDescription45330 = 2088218161;
        /// <summary>
        /// LG-TaskConfig-Task-61082-Description-454-3-0
        /// 对话裁缝店老板
        /// </summary>
        public const int LGTaskDescription45430 = 847428748;
        /// <summary>
        /// LG-TaskConfig-Task-60859-Description-455-3-0
        /// 装备白品防具的人数
        /// </summary>
        public const int LGTaskDescription45530 = 1766471542;
        /// <summary>
        /// LG-TaskConfig-Task-61088-Description-456-3-0
        /// 对话首饰店老板
        /// </summary>
        public const int LGTaskDescription45630 = 198001016;
        /// <summary>
        /// LG-TaskConfig-Task-60869-Description-457-3-0
        /// 装备白品饰品的人数
        /// </summary>
        public const int LGTaskDescription45730 = 184287167;
        /// <summary>
        /// LG-TaskConfig-Task-60646-Description-459-3-0
        /// 给任意英雄升星
        /// </summary>
        public const int LGTaskDescription45930 = 477647480;
        /// <summary>
        /// LG-TaskConfig-Task-60975-Description-460-3-0
        /// 安排8名英雄入驻村庄
        /// </summary>
        public const int LGTaskDescription46030 = 462980547;
        /// <summary>
        /// LG-TaskConfig-Task-60978-Description-462-3-0
        /// 让5名英雄装备绿品武器
        /// </summary>
        public const int LGTaskDescription46230 = 321493190;
        /// <summary>
        /// LG-TaskConfig-Task-60981-Description-463-3-0
        /// 集结霍尔山5.半山营地
        /// </summary>
        public const int LGTaskDescription46330 = 1127939177;
        /// <summary>
        /// LG-TaskConfig-Task-61087-Description-465-3-0
        /// 装备绿品防具的人数
        /// </summary>
        public const int LGTaskDescription46530 = 1605157203;
        /// <summary>
        /// LG-TaskConfig-Task-61090-Description-466-3-0
        /// 升级首饰店到2级
        /// </summary>
        public const int LGTaskDescription46630 = 1988647002;
        /// <summary>
        /// LG-TaskConfig-Task-61093-Description-467-3-0
        /// 装备绿品饰品的人数
        /// </summary>
        public const int LGTaskDescription46730 = 101978664;
        /// <summary>
        /// LG-TaskConfig-Task-61194-Description-468-3-0
        /// 通关霍尔山5.半山营地
        /// </summary>
        public const int LGTaskDescription46830 = 463627767;
        /// <summary>
        /// LG-TaskConfig-Task-61197-Description-470-3-0
        /// 集结霍尔山6.断桥
        /// </summary>
        public const int LGTaskDescription47030 = 1716202463;
        /// <summary>
        /// LG-TaskConfig-Task-61100-Description-472-3-0
        /// 集结霍尔山7.兽群巢穴
        /// </summary>
        public const int LGTaskDescription47230 = 1694469589;
        /// <summary>
        /// LG-TaskConfig-Task-61201-Description-473-3-0
        /// 查看首充礼包
        /// </summary>
        public const int LGTaskDescription47330 = 1855321696;
        /// <summary>
        /// LG-TaskConfig-Task-61203-Description-474-3-0
        /// 装备武器的人数
        /// </summary>
        public const int LGTaskDescription47430 = 1481449627;
        /// <summary>
        /// LG-TaskConfig-Task-61204-Description-475-3-0
        /// 装备防具的人数
        /// </summary>
        public const int LGTaskDescription47530 = 1948893729;
        /// <summary>
        /// LG-TaskConfig-Task-61205-Description-476-3-0
        /// 装备饰品的人数
        /// </summary>
        public const int LGTaskDescription47630 = 23561051;
        /// <summary>
        /// LG-TaskConfig-Task-61206-Description-477-3-0
        /// 通关霍尔山8.蛛网密林
        /// </summary>
        public const int LGTaskDescription47730 = 266854629;
        /// <summary>
        /// LG-TaskConfig-Task-61307-Description-478-3-0
        /// 提升探索等级到3级
        /// </summary>
        public const int LGTaskDescription47830 = 1177209824;
        /// <summary>
        /// LG-TaskConfig-Task-61310-Description-481-3-0
        /// 交易10级蓝品武器给英雄
        /// </summary>
        public const int LGTaskDescription48130 = 639494100;
        /// <summary>
        /// LG-TaskConfig-Task-61312-Description-483-3-0
        /// 交易10级蓝品防具给英雄
        /// </summary>
        public const int LGTaskDescription48330 = 2097397596;
        /// <summary>
        /// LG-TaskConfig-Task-61313-Description-484-3-0
        /// 升级首饰店到3级
        /// </summary>
        public const int LGTaskDescription48430 = 2084221126;
        /// <summary>
        /// LG-TaskConfig-Task-61314-Description-485-3-0
        /// 交易10级蓝品饰品给英雄
        /// </summary>
        public const int LGTaskDescription48530 = 381490092;
        /// <summary>
        /// LG-TaskConfig-Task-61316-Description-486-3-0
        /// 集结霍尔山9.豺狼哨站
        /// </summary>
        public const int LGTaskDescription48630 = 1157175191;
        /// <summary>
        /// LG-TaskConfig-Task-61431-Description-488-3-0
        /// 查看每日任务
        /// </summary>
        public const int LGTaskDescription48830 = 165952315;
        /// <summary>
        /// LG-TaskConfig-Task-61418-Description-489-3-0
        /// 在集市购买免费道具
        /// </summary>
        public const int LGTaskDescription48930 = 596663929;
        /// <summary>
        /// LG-TaskConfig-Task-61424-Description-491-3-0
        /// 装备蓝品武器的人数
        /// </summary>
        public const int LGTaskDescription49130 = 1204712635;
        /// <summary>
        /// LG-TaskConfig-Task-61420-Description-492-3-0
        /// 集结霍尔山10.山腰废墟
        /// </summary>
        public const int LGTaskDescription49230 = 772281426;
        /// <summary>
        /// LG-TaskConfig-Task-61421-Description-493-3-0
        /// 查看并领取七日签到奖励
        /// </summary>
        public const int LGTaskDescription49330 = 725961526;
        /// <summary>
        /// LG-TaskConfig-Task-61425-Description-494-3-0
        /// 装备蓝品防具的人数
        /// </summary>
        public const int LGTaskDescription49430 = 938982403;
        /// <summary>
        /// LG-TaskConfig-Task-61422-Description-495-3-0
        /// 集结霍尔山11.风暴山径
        /// </summary>
        public const int LGTaskDescription49530 = 898049493;
        /// <summary>
        /// LG-TaskConfig-Task-61423-Description-496-3-0
        /// 查看并领取成长试炼活动奖励
        /// </summary>
        public const int LGTaskDescription49630 = 1668046883;
        /// <summary>
        /// LG-TaskConfig-Task-61426-Description-497-3-0
        /// 装备蓝品饰品的人数
        /// </summary>
        public const int LGTaskDescription49730 = 1667782339;
        /// <summary>
        /// LG-TaskConfig-Task-61427-Description-498-3-0
        /// 通关霍尔山12.山顶集结
        /// </summary>
        public const int LGTaskDescription49830 = 1840875769;
        /// <summary>
        /// LG-TaskConfig-Task-61428-Description-499-3-0
        /// 切换地图到西部旷野
        /// </summary>
        public const int LGTaskDescription49930 = 1237753007;
        /// <summary>
        /// LG-TaskConfig-Task-61429-Description-500-3-0
        /// 升级旅店到11级
        /// </summary>
        public const int LGTaskDescription50030 = 1800031661;
        /// <summary>
        /// LG-TaskConfig-Task-61430-Description-501-3-0
        /// 升级医院到11级
        /// </summary>
        public const int LGTaskDescription50130 = 1474881976;
        /// <summary>
        /// LG-TaskConfig-Task-61502-Description-503-3-0
        /// 参与1次竞技场
        /// </summary>
        public const int LGTaskDescription50330 = 80670536;
        /// <summary>
        /// LG-TaskConfig-Task-61506-Description-504-3-0
        /// 通关致命矿井1.矿口营地
        /// </summary>
        public const int LGTaskDescription50430 = 1115896457;
        /// <summary>
        /// LG-TaskConfig-Task-61507-Description-505-3-0
        /// 通关圣印之塔1层
        /// </summary>
        public const int LGTaskDescription50530 = 2107950713;
        /// <summary>
        /// LG-TaskConfig-Task-61505-Description-506-3-0
        /// 装配1个绿色圣印
        /// </summary>
        public const int LGTaskDescription50630 = 267612478;
        /// <summary>
        /// LG-TaskConfig-Task-61610-Description-510-3-0
        /// 通关致命矿井2.旧矿栈道
        /// </summary>
        public const int LGTaskDescription51030 = 1604660718;
        /// <summary>
        /// LG-TaskConfig-Task-61701-Description-511-3-0
        /// 提升西部旷野探索等级
        /// </summary>
        public const int LGTaskDescription51130 = 406391100;
        /// <summary>
        /// LG-TaskConfig-Task-61706-Description-514-3-0
        /// 使村庄等级达到初级村庄II
        /// </summary>
        public const int LGTaskDescription51430 = 79396074;
        /// <summary>
        /// LG-TaskConfig-Task-61708-Description-516-3-0
        /// 安排10名英雄入驻村庄
        /// </summary>
        public const int LGTaskDescription51630 = 1725803474;
        /// <summary>
        /// LG-TaskConfig-Task-61709-Description-517-3-0
        /// 装备20级武器的人数
        /// </summary>
        public const int LGTaskDescription51730 = 1677447054;
        /// <summary>
        /// LG-TaskConfig-Task-61710-Description-518-3-0
        /// 装备20级防具的人数
        /// </summary>
        public const int LGTaskDescription51830 = 1912624001;
        /// <summary>
        /// LG-TaskConfig-Task-61711-Description-519-3-0
        /// 装备20级饰品的人数
        /// </summary>
        public const int LGTaskDescription51930 = 1826897541;
        /// <summary>
        /// LG-TaskConfig-Task-61712-Description-520-3-0
        /// 通关致命矿井3.断轨深处
        /// </summary>
        public const int LGTaskDescription52030 = 1747692688;
        /// <summary>
        /// LG-TaskConfig-Task-61801-Description-521-3-0
        /// 累计参与4次竞技场
        /// </summary>
        public const int LGTaskDescription52130 = 1774603894;
        /// <summary>
        /// LG-TaskConfig-Task-61802-Description-522-3-0
        /// 强化1次圣印
        /// </summary>
        public const int LGTaskDescription52230 = 493011242;
        /// <summary>
        /// LG-TaskConfig-Task-61807-Description-526-3-0
        /// 通关致命矿井4.碎石矿坑
        /// </summary>
        public const int LGTaskDescription52630 = 732179409;
        /// <summary>
        /// LG-TaskConfig-Task-61912-Description-532-3-0
        /// 通关致命矿井5.鼠人巷道
        /// </summary>
        public const int LGTaskDescription53230 = 1558135285;
        /// <summary>
        /// LG-TaskConfig-Task-62001-Description-533-3-0
        /// 通关圣印之塔5层
        /// </summary>
        public const int LGTaskDescription53330 = 527021710;
        /// <summary>
        /// LG-TaskConfig-Task-62002-Description-534-3-0
        /// 装配2个绿色圣印
        /// </summary>
        public const int LGTaskDescription53430 = 838986598;
        /// <summary>
        /// LG-TaskConfig-Task-62003-Description-535-3-0
        /// 装备至少20级绿品武器人数
        /// </summary>
        public const int LGTaskDescription53530 = 1721992742;
        /// <summary>
        /// LG-TaskConfig-Task-62004-Description-536-3-0
        /// 装备至少20级绿品防具人数
        /// </summary>
        public const int LGTaskDescription53630 = 347027726;
        /// <summary>
        /// LG-TaskConfig-Task-62005-Description-537-3-0
        /// 装备至少20级绿品饰品人数
        /// </summary>
        public const int LGTaskDescription53730 = 82167166;
        /// <summary>
        /// LG-TaskConfig-Task-62006-Description-538-3-0
        /// 通关致命矿井6.毒蛛矿层
        /// </summary>
        public const int LGTaskDescription53830 = 35503046;
        /// <summary>
        /// LG-TaskConfig-Task-62102-Description-540-3-0
        /// 累计完成20级紫色稀有度副本
        /// </summary>
        public const int LGTaskDescription54030 = 1081981982;
        /// <summary>
        /// LG-TaskConfig-Task-62104-Description-541-3-0
        /// 装备至少20级紫品武器人数
        /// </summary>
        public const int LGTaskDescription54130 = 1575188679;
        /// <summary>
        /// LG-TaskConfig-Task-62105-Description-542-3-0
        /// 装备至少20级紫品防具人数
        /// </summary>
        public const int LGTaskDescription54230 = 2066268173;
        /// <summary>
        /// LG-TaskConfig-Task-62106-Description-543-3-0
        /// 装备至少20级紫品饰品人数
        /// </summary>
        public const int LGTaskDescription54330 = 1260010895;
        /// <summary>
        /// LG-TaskConfig-Task-62107-Description-544-3-0
        /// 使用副本搜索功能
        /// </summary>
        public const int LGTaskDescription54430 = 627233417;
        /// <summary>
        /// LG-TaskConfig-Task-62111-Description-546-3-0
        /// 使村庄等级达到初级村庄III
        /// </summary>
        public const int LGTaskDescription54630 = 1737300212;
        /// <summary>
        /// LG-TaskConfig-Task-62113-Description-548-3-0
        /// 安排11名英雄入驻村庄
        /// </summary>
        public const int LGTaskDescription54830 = 383184280;
        /// <summary>
        /// LG-TaskConfig-Task-62117-Description-552-3-0
        /// 通关致命矿井7.鼠人巷道
        /// </summary>
        public const int LGTaskDescription55230 = 2051853287;
        /// <summary>
        /// LG-TaskConfig-Task-62201-Description-553-3-0
        /// 通关圣印之塔10层
        /// </summary>
        public const int LGTaskDescription55330 = 2029085354;
        /// <summary>
        /// LG-TaskConfig-Task-62202-Description-554-3-0
        /// 装配3个绿色圣印
        /// </summary>
        public const int LGTaskDescription55430 = 1586440062;
        /// <summary>
        /// LG-TaskConfig-Task-62207-Description-558-3-0
        /// 通关致命矿井8.炸药仓库
        /// </summary>
        public const int LGTaskDescription55830 = 1960259677;
        /// <summary>
        /// LG-TaskConfig-Task-62302-Description-560-3-0
        /// 累计完成20级蓝色稀有度副本
        /// </summary>
        public const int LGTaskDescription56030 = 70633790;
        /// <summary>
        /// LG-TaskConfig-Task-62312-Description-564-3-0
        /// 通关致命矿井9.黑铁熔炉
        /// </summary>
        public const int LGTaskDescription56430 = 1634859527;
        /// <summary>
        /// LG-TaskConfig-Task-62401-Description-565-3-0
        /// 累计参与7次竞技场
        /// </summary>
        public const int LGTaskDescription56530 = 32028721;
        /// <summary>
        /// LG-TaskConfig-Task-62402-Description-566-3-0
        /// 累计强化2次圣印
        /// </summary>
        public const int LGTaskDescription56630 = 1017434245;
        /// <summary>
        /// LG-TaskConfig-Task-62405-Description-568-3-0
        /// 装备至少20级蓝品武器人数
        /// </summary>
        public const int LGTaskDescription56830 = 2050489534;
        /// <summary>
        /// LG-TaskConfig-Task-62406-Description-569-3-0
        /// 装备至少20级蓝品防具人数
        /// </summary>
        public const int LGTaskDescription56930 = 2096182628;
        /// <summary>
        /// LG-TaskConfig-Task-62407-Description-570-3-0
        /// 装备至少20级蓝色饰品人数
        /// </summary>
        public const int LGTaskDescription57030 = 317141569;
        /// <summary>
        /// LG-TaskConfig-Task-62408-Description-571-3-0
        /// 通关致命矿井10.塌方深井
        /// </summary>
        public const int LGTaskDescription57130 = 731371051;
        /// <summary>
        /// LG-TaskConfig-Task-62505-Description-574-3-0
        /// 使村庄等级达到中级村庄
        /// </summary>
        public const int LGTaskDescription57430 = 177609592;
        /// <summary>
        /// LG-TaskConfig-Task-62507-Description-575-3-0
        /// 安排12名英雄入驻村庄
        /// </summary>
        public const int LGTaskDescription57530 = 1573212309;
        /// <summary>
        /// LG-TaskConfig-Task-62510-Description-578-3-0
        /// 装备至少20级蓝品饰品人数
        /// </summary>
        public const int LGTaskDescription57830 = 580534370;
        /// <summary>
        /// LG-TaskConfig-Task-62511-Description-579-3-0
        /// 通关致命矿井11.头目矿厅
        /// </summary>
        public const int LGTaskDescription57930 = 256062674;
        /// <summary>
        /// LG-TaskConfig-Task-62601-Description-580-3-0
        /// 通关圣印之塔15层
        /// </summary>
        public const int LGTaskDescription58030 = 1818710142;
        /// <summary>
        /// LG-TaskConfig-Task-62602-Description-581-3-0
        /// 扫荡1次圣印之塔
        /// </summary>
        public const int LGTaskDescription58130 = 1518935400;
        /// <summary>
        /// LG-TaskConfig-Task-62604-Description-583-3-0
        /// 装备至少20级蓝色武器人数
        /// </summary>
        public const int LGTaskDescription58330 = 28960828;
        /// <summary>
        /// LG-TaskConfig-Task-62605-Description-584-3-0
        /// 装备至少20级蓝色防具人数
        /// </summary>
        public const int LGTaskDescription58430 = 1756843830;
        /// <summary>
        /// LG-TaskConfig-Task-62607-Description-586-3-0
        /// 通关致命矿井12.矿底集结
        /// </summary>
        public const int LGTaskDescription58630 = 499368974;
        /// <summary>
        /// LG-TaskConfig-Task-62608-Description-587-3-0
        /// 切换地图到幽暗沼泽
        /// </summary>
        public const int LGTaskDescription58730 = 375561612;
        /// <summary>
        /// LG-TaskConfig-Task-62609-Description-588-3-0
        /// 升级旅店到21级
        /// </summary>
        public const int LGTaskDescription58830 = 970223406;
        /// <summary>
        /// LG-TaskConfig-Task-62610-Description-589-3-0
        /// 升级医院到21级
        /// </summary>
        public const int LGTaskDescription58930 = 323776235;
        /// <summary>
        /// LG-TaskConfig-Task-62702-Description-591-3-0
        /// 去领地采集1次资源
        /// </summary>
        public const int LGTaskDescription59130 = 1297109950;
        /// <summary>
        /// LG-TaskConfig-Task-62704-Description-593-3-0
        /// 通关月影湖1.雾沼入口
        /// </summary>
        public const int LGTaskDescription59330 = 658888286;
        /// <summary>
        /// LG-TaskConfig-Task-62705-Description-594-3-0
        /// 升级铁匠铺到7级
        /// </summary>
        public const int LGTaskDescription59430 = 473469656;
        /// <summary>
        /// LG-TaskConfig-Task-62706-Description-595-3-0
        /// 升级裁缝铺到7级
        /// </summary>
        public const int LGTaskDescription59530 = 1542098902;
        /// <summary>
        /// LG-TaskConfig-Task-62707-Description-596-3-0
        /// 升级炼金商店到7级
        /// </summary>
        public const int LGTaskDescription59630 = 479481852;
        /// <summary>
        /// LG-TaskConfig-Task-62708-Description-597-3-0
        /// 通关月影湖4.荧火浅滩
        /// </summary>
        public const int LGTaskDescription59730 = 1065235478;
        /// <summary>
        /// LG-TaskConfig-Task-62801-Description-598-3-0
        /// 提升幽暗沼泽探索等级
        /// </summary>
        public const int LGTaskDescription59830 = 1267489677;
        /// <summary>
        /// LG-TaskConfig-Task-62803-Description-600-3-0
        /// 使村庄等级达到中级村庄II
        /// </summary>
        public const int LGTaskDescription60030 = 2119889719;
        /// <summary>
        /// LG-TaskConfig-Task-62804-Description-601-3-0
        /// 安排13名英雄入驻村庄
        /// </summary>
        public const int LGTaskDescription60130 = 242774953;
        /// <summary>
        /// LG-TaskConfig-Task-62805-Description-602-3-0
        /// 装备至少30级武器人数
        /// </summary>
        public const int LGTaskDescription60230 = 1632049387;
        /// <summary>
        /// LG-TaskConfig-Task-62806-Description-603-3-0
        /// 装备至少30级防具人数
        /// </summary>
        public const int LGTaskDescription60330 = 1570503113;
        /// <summary>
        /// LG-TaskConfig-Task-62807-Description-604-3-0
        /// 装备至少30级饰品人数
        /// </summary>
        public const int LGTaskDescription60430 = 1303127903;
        /// <summary>
        /// LG-TaskConfig-Task-62808-Description-605-3-0
        /// 通关月影湖6.沼泽边哨
        /// </summary>
        public const int LGTaskDescription60530 = 156774393;
        /// <summary>
        /// LG-TaskConfig-Task-62809-Description-606-3-0
        /// 在领地采集1次资源
        /// </summary>
        public const int LGTaskDescription60630 = 1915451131;
        /// <summary>
        /// LG-TaskConfig-Task-62810-Description-607-3-0
        /// 探索领地秘境难度1第1层
        /// </summary>
        public const int LGTaskDescription60730 = 563165130;
        /// <summary>
        /// LG-TaskConfig-Task-62811-Description-608-3-0
        /// 挑战领地战役关卡1
        /// </summary>
        public const int LGTaskDescription60830 = 1356066864;
        /// <summary>
        /// LG-TaskConfig-Task-62815-Description-612-3-0
        /// 通关月影湖8.灰藤岔路
        /// </summary>
        public const int LGTaskDescription61230 = 792330271;
        /// <summary>
        /// LG-TaskConfig-Task-62903-Description-615-3-0
        /// 升级铁匠铺到8级
        /// </summary>
        public const int LGTaskDescription61530 = 1507322582;
        /// <summary>
        /// LG-TaskConfig-Task-62904-Description-616-3-0
        /// 升级裁缝铺到8级
        /// </summary>
        public const int LGTaskDescription61630 = 1695309922;
        /// <summary>
        /// LG-TaskConfig-Task-62905-Description-617-3-0
        /// 升级炼金商店到8级
        /// </summary>
        public const int LGTaskDescription61730 = 760376406;
        /// <summary>
        /// LG-TaskConfig-Task-62906-Description-618-3-0
        /// 通关月影湖10.雾沼集结
        /// </summary>
        public const int LGTaskDescription61830 = 1479019250;
        /// <summary>
        /// LG-TaskConfig-Task-62909-Description-619-3-0
        /// 装备至少30级绿品武器人数
        /// </summary>
        public const int LGTaskDescription61930 = 1758678672;
        /// <summary>
        /// LG-TaskConfig-Task-62910-Description-620-3-0
        /// 装备至少30级绿品防具人数
        /// </summary>
        public const int LGTaskDescription62030 = 1111974266;
        /// <summary>
        /// LG-TaskConfig-Task-62911-Description-621-3-0
        /// 装备至少30级绿品饰品人数
        /// </summary>
        public const int LGTaskDescription62130 = 773412086;
        /// <summary>
        /// LG-TaskConfig-Task-62912-Description-622-3-0
        /// 通关月影湖12.破网滩涂
        /// </summary>
        public const int LGTaskDescription62230 = 1116947770;
        /// <summary>
        /// LG-TaskConfig-Task-63002-Description-624-3-0
        /// 完成30级橙色稀有度副本
        /// </summary>
        public const int LGTaskDescription62430 = 2066272739;
        /// <summary>
        /// LG-TaskConfig-Task-63003-Description-625-3-0
        /// 装备至少30级橙品装备人数
        /// </summary>
        public const int LGTaskDescription62530 = 161755151;
        /// <summary>
        /// LG-TaskConfig-Task-63005-Description-627-3-0
        /// 使村庄等级达到中级村庄III
        /// </summary>
        public const int LGTaskDescription62730 = 951075387;
        /// <summary>
        /// LG-TaskConfig-Task-63006-Description-628-3-0
        /// 安排14名英雄入驻村庄
        /// </summary>
        public const int LGTaskDescription62830 = 1805705995;
        /// <summary>
        /// LG-TaskConfig-Task-63010-Description-632-3-0
        /// 通关月影湖14.泡沫水洼
        /// </summary>
        public const int LGTaskDescription63230 = 2068222015;
        /// <summary>
        /// LG-TaskConfig-Task-63017-Description-636-3-0
        /// 通关月影湖16.乱鳞巢穴
        /// </summary>
        public const int LGTaskDescription63630 = 868028190;
        /// <summary>
        /// LG-TaskConfig-Task-63103-Description-639-3-0
        /// 升级铁匠铺到9级
        /// </summary>
        public const int LGTaskDescription63930 = 580222753;
        /// <summary>
        /// LG-TaskConfig-Task-63104-Description-640-3-0
        /// 升级裁缝铺到9级
        /// </summary>
        public const int LGTaskDescription64030 = 131734928;
        /// <summary>
        /// LG-TaskConfig-Task-63105-Description-641-3-0
        /// 升级炼金商店到9级
        /// </summary>
        public const int LGTaskDescription64130 = 1673781848;
        /// <summary>
        /// LG-TaskConfig-Task-63106-Description-642-3-0
        /// 通关月影湖18.潮声洞口
        /// </summary>
        public const int LGTaskDescription64230 = 1073656480;
        /// <summary>
        /// LG-TaskConfig-Task-63108-Description-644-3-0
        /// 装备至少30级蓝品武器人数
        /// </summary>
        public const int LGTaskDescription64430 = 94216048;
        /// <summary>
        /// LG-TaskConfig-Task-63109-Description-645-3-0
        /// 装备至少30级蓝品防具人数
        /// </summary>
        public const int LGTaskDescription64530 = 1620632760;
        /// <summary>
        /// LG-TaskConfig-Task-63110-Description-646-3-0
        /// 装备至少30级蓝品饰品人数
        /// </summary>
        public const int LGTaskDescription64630 = 780737667;
        /// <summary>
        /// LG-TaskConfig-Task-63111-Description-647-3-0
        /// 通关月影湖20.鱼人集结
        /// </summary>
        public const int LGTaskDescription64730 = 2121030939;
        /// <summary>
        /// LG-TaskConfig-Task-63202-Description-649-3-0
        /// 使村庄等级达到高级村庄
        /// </summary>
        public const int LGTaskDescription64930 = 1693506892;
        /// <summary>
        /// LG-TaskConfig-Task-63203-Description-650-3-0
        /// 安排15名英雄入驻村庄
        /// </summary>
        public const int LGTaskDescription65030 = 1615189701;
        /// <summary>
        /// LG-TaskConfig-Task-63207-Description-654-3-0
        /// 通关月影湖24.断舟码头
        /// </summary>
        public const int LGTaskDescription65430 = 680184893;
        /// <summary>
        /// LG-TaskConfig-Task-63212-Description-659-3-0
        /// 通关月影湖30.月湖集结
        /// </summary>
        public const int LGTaskDescription65930 = 941284680;
        /// <summary>
        /// LG-TaskConfig-Task-63213-Description-660-3-0
        /// 切换地图到环形山脉
        /// </summary>
        public const int LGTaskDescription66030 = 1902723763;
        /// <summary>
        /// LG-TaskConfig-Task-63214-Description-661-3-0
        /// 升级旅店到31级
        /// </summary>
        public const int LGTaskDescription66130 = 1689266025;
        /// <summary>
        /// LG-TaskConfig-Task-63215-Description-662-3-0
        /// 升级医院到31级
        /// </summary>
        public const int LGTaskDescription66230 = 1685404007;
        /// <summary>
        /// LG-TaskConfig-Task-63302-Description-664-3-0
        /// 在领地升级30次祝福
        /// </summary>
        public const int LGTaskDescription66430 = 2002809414;
        /// <summary>
        /// LG-TaskConfig-Task-63012-Description-666-3-0
        /// 通关圣印之塔70层
        /// </summary>
        public const int LGTaskDescription66630 = 1582200452;
        /// <summary>
        /// LG-TaskConfig-Task-62908-Description-667-3-0
        /// 领地抢夺1次资源
        /// </summary>
        public const int LGTaskDescription66730 = 122810606;
        /// <summary>
        /// LG-TaskConfig-Task-63303-Description-668-3-0
        /// 升级铁匠铺到10级
        /// </summary>
        public const int LGTaskDescription66830 = 479642337;
        /// <summary>
        /// LG-TaskConfig-Task-63304-Description-669-3-0
        /// 升级裁缝铺到10级
        /// </summary>
        public const int LGTaskDescription66930 = 614071539;
        /// <summary>
        /// LG-TaskConfig-Task-63305-Description-670-3-0
        /// 升级炼金商店到10级
        /// </summary>
        public const int LGTaskDescription67030 = 1970197254;
        /// <summary>
        /// LG-TaskConfig-Task-63306-Description-671-3-0
        /// 通关巨骸裂谷4.古木哨点
        /// </summary>
        public const int LGTaskDescription67130 = 236475932;
        /// <summary>
        /// LG-TaskConfig-Task-63307-Description-672-3-0
        /// 使村庄等级达到高级村庄II
        /// </summary>
        public const int LGTaskDescription67230 = 1933884658;
        /// <summary>
        /// LG-TaskConfig-Task-63308-Description-673-3-0
        /// 提升环形山脉探索等级
        /// </summary>
        public const int LGTaskDescription67330 = 776431108;
        /// <summary>
        /// LG-TaskConfig-Task-63309-Description-675-3-0
        /// 通关巨骸裂谷8.暴龙足迹
        /// </summary>
        public const int LGTaskDescription67530 = 733301577;
        /// <summary>
        /// LG-TaskConfig-Task-63402-Description-677-3-0
        /// 升级铁匠铺到11级
        /// </summary>
        public const int LGTaskDescription67730 = 1791083511;
        /// <summary>
        /// LG-TaskConfig-Task-63403-Description-678-3-0
        /// 升级裁缝铺到11级
        /// </summary>
        public const int LGTaskDescription67830 = 2009851537;
        /// <summary>
        /// LG-TaskConfig-Task-63404-Description-679-3-0
        /// 升级炼金商店到11级
        /// </summary>
        public const int LGTaskDescription67930 = 24889651;
        /// <summary>
        /// LG-TaskConfig-Task-63405-Description-681-3-0
        /// 通关巨骸裂谷12.藤叶暗径
        /// </summary>
        public const int LGTaskDescription68130 = 2065012819;
        /// <summary>
        /// LG-TaskConfig-Task-63406-Description-682-3-0
        /// 使村庄等级达到高级村庄III
        /// </summary>
        public const int LGTaskDescription68230 = 2130420331;
        /// <summary>
        /// LG-TaskConfig-Task-63408-Description-684-3-0
        /// 通关巨骸裂谷16.沉木营地
        /// </summary>
        public const int LGTaskDescription68430 = 1968228291;
        /// <summary>
        /// LG-TaskConfig-Task-63502-Description-686-3-0
        /// 升级铁匠铺到12级
        /// </summary>
        public const int LGTaskDescription68630 = 942249904;
        /// <summary>
        /// LG-TaskConfig-Task-63503-Description-687-3-0
        /// 升级裁缝铺到12级
        /// </summary>
        public const int LGTaskDescription68730 = 1626290904;
        /// <summary>
        /// LG-TaskConfig-Task-63504-Description-688-3-0
        /// 升级炼金商店到12级
        /// </summary>
        public const int LGTaskDescription68830 = 898309328;
        /// <summary>
        /// LG-TaskConfig-Task-63505-Description-689-3-0
        /// 通关巨骸裂谷20.雨林集结
        /// </summary>
        public const int LGTaskDescription68930 = 1459701440;
        /// <summary>
        /// LG-TaskConfig-Task-63506-Description-690-3-0
        /// 使村庄等级达到高级村庄IV
        /// </summary>
        public const int LGTaskDescription69030 = 1887150159;
        /// <summary>
        /// LG-TaskConfig-Task-63508-Description-692-3-0
        /// 通关巨骸裂谷30.巨骨集结
        /// </summary>
        public const int LGTaskDescription69230 = 609941223;
        /// <summary>
        /// LG-TaskConfig-Task-63509-Description-693-3-0
        /// 切换地图到埋骨林地
        /// </summary>
        public const int LGTaskDescription69330 = 192106051;
        /// <summary>
        /// LG-TaskConfig-Task-63510-Description-694-3-0
        /// 升级旅店到41级
        /// </summary>
        public const int LGTaskDescription69430 = 560026616;
        /// <summary>
        /// LG-TaskConfig-Task-63511-Description-695-3-0
        /// 升级医院到41级
        /// </summary>
        public const int LGTaskDescription69530 = 9863708;
        /// <summary>
        /// LG-TaskConfig-Task-63602-Description-697-3-0
        /// 升级铁匠铺到13级
        /// </summary>
        public const int LGTaskDescription69730 = 661086447;
        /// <summary>
        /// LG-TaskConfig-Task-63603-Description-698-3-0
        /// 升级裁缝铺到13级
        /// </summary>
        public const int LGTaskDescription69830 = 873977013;
        /// <summary>
        /// LG-TaskConfig-Task-63604-Description-699-3-0
        /// 升级炼金商店到13级
        /// </summary>
        public const int LGTaskDescription69930 = 1493096627;
        /// <summary>
        /// LG-TaskConfig-Task-63605-Description-700-3-0
        /// 通关血色庭院4.乌鸦栅门
        /// </summary>
        public const int LGTaskDescription70030 = 1068969369;
        /// <summary>
        /// LG-TaskConfig-Task-63606-Description-701-3-0
        /// 使村庄等级达到高级村庄V
        /// </summary>
        public const int LGTaskDescription70130 = 761343059;
        /// <summary>
        /// LG-TaskConfig-Task-63607-Description-702-3-0
        /// 提升埋骨林地探索等级
        /// </summary>
        public const int LGTaskDescription70230 = 1535026809;
        /// <summary>
        /// LG-TaskConfig-Task-63608-Description-703-3-0
        /// 通关血色庭院8.白骨岗哨
        /// </summary>
        public const int LGTaskDescription70330 = 2029811447;
        /// <summary>
        /// LG-TaskConfig-Task-63702-Description-705-3-0
        /// 升级铁匠铺到14级
        /// </summary>
        public const int LGTaskDescription70530 = 1060736096;
        /// <summary>
        /// LG-TaskConfig-Task-63703-Description-706-3-0
        /// 升级裁缝铺到14级
        /// </summary>
        public const int LGTaskDescription70630 = 631057174;
        /// <summary>
        /// LG-TaskConfig-Task-63704-Description-707-3-0
        /// 升级炼金商店到14级
        /// </summary>
        public const int LGTaskDescription70730 = 1792594980;
        /// <summary>
        /// LG-TaskConfig-Task-63705-Description-708-3-0
        /// 通关血色庭院12.破旗广场
        /// </summary>
        public const int LGTaskDescription70830 = 630912462;
        /// <summary>
        /// LG-TaskConfig-Task-63706-Description-709-3-0
        /// 使村庄等级达到高级村庄VI
        /// </summary>
        public const int LGTaskDescription70930 = 1666068416;
        /// <summary>
        /// LG-TaskConfig-Task-63708-Description-711-3-0
        /// 通关血色庭院16.圣像残庭
        /// </summary>
        public const int LGTaskDescription71130 = 1736005015;
        /// <summary>
        /// LG-TaskConfig-Task-63802-Description-713-3-0
        /// 升级铁匠铺到15级
        /// </summary>
        public const int LGTaskDescription71330 = 591433274;
        /// <summary>
        /// LG-TaskConfig-Task-63803-Description-714-3-0
        /// 升级裁缝铺到15级
        /// </summary>
        public const int LGTaskDescription71430 = 120423700;
        /// <summary>
        /// LG-TaskConfig-Task-63804-Description-715-3-0
        /// 升级炼金商店到15级
        /// </summary>
        public const int LGTaskDescription71530 = 753319334;
        /// <summary>
        /// LG-TaskConfig-Task-63805-Description-716-3-0
        /// 通关血色庭院20.庭院集结
        /// </summary>
        public const int LGTaskDescription71630 = 1330053172;
        /// <summary>
        /// LG-TaskConfig-Task-63806-Description-717-3-0
        /// 使村庄等级达到高级村庄VII
        /// </summary>
        public const int LGTaskDescription71730 = 1171366762;
        /// <summary>
        /// LG-TaskConfig-Task-63808-Description-719-3-0
        /// 通关圣印之塔145层
        /// </summary>
        public const int LGTaskDescription71930 = 1106083102;
        /// <summary>
        /// LG-TaskConfig-Task-63811-Description-720-3-0
        /// 在领地采集5次资源
        /// </summary>
        public const int LGTaskDescription72030 = 1625443300;
        /// <summary>
        /// LG-TaskConfig-Task-63812-Description-721-3-0
        /// 通关血色庭院24.猩红钟楼
        /// </summary>
        public const int LGTaskDescription72130 = 1041333934;
        /// <summary>
        /// LG-TaskConfig-Task-63813-Description-722-3-0
        /// 提升埋骨林地探索等级到7级
        /// </summary>
        public const int LGTaskDescription72230 = 1823325692;
        /// <summary>
        /// LG-TaskConfig-Task-63814-Description-723-3-0
        /// 通关血色庭院28.暗仪回声
        /// </summary>
        public const int LGTaskDescription72330 = 1723597906;
        /// <summary>
        /// LG-TaskConfig-Task-63815-Description-724-3-0
        /// 提升埋骨林地探索等级到8级
        /// </summary>
        public const int LGTaskDescription72430 = 2054619436;
        /// <summary>
        /// LG-TaskConfig-Task-63816-Description-725-3-0
        /// 通关血色庭院30.血色集结
        /// </summary>
        public const int LGTaskDescription72530 = 806545422;
        /// <summary>
        /// LG-TaskConfig-Task-63817-Description-726-3-0
        /// 切换地图到灰烬矿脊
        /// </summary>
        public const int LGTaskDescription72630 = 733134244;
        /// <summary>
        /// LG-TaskConfig-Task-63818-Description-727-3-0
        /// 通关圣印之塔175层
        /// </summary>
        public const int LGTaskDescription72730 = 891257866;
        /// <summary>
        /// LG-TaskConfig-Task-63819-Description-728-3-0
        /// 升级旅店到51级
        /// </summary>
        public const int LGTaskDescription72830 = 740661444;
        /// <summary>
        /// LG-TaskConfig-Task-63820-Description-729-3-0
        /// 升级医院到51级
        /// </summary>
        public const int LGTaskDescription72930 = 1932829639;
        /// <summary>
        /// LG-TaskConfig-Task-63822-Description-731-3-0
        /// 通关焚骨矿窟4.饿狼岩口
        /// </summary>
        public const int LGTaskDescription73130 = 95424952;
        /// <summary>
        /// LG-TaskConfig-Task-63823-Description-732-3-0
        /// 提升灰烬矿脊探索等级到2级
        /// </summary>
        public const int LGTaskDescription73230 = 1876660470;
        /// <summary>
        /// LG-TaskConfig-Task-63824-Description-733-3-0
        /// 通关焚骨矿窟8.蛛巢矿窟
        /// </summary>
        public const int LGTaskDescription73330 = 2119088328;
        /// <summary>
        /// LG-TaskConfig-Task-63825-Description-734-3-0
        /// 提升灰烬矿脊探索等级到3级
        /// </summary>
        public const int LGTaskDescription73430 = 340527378;
        /// <summary>
        /// LG-TaskConfig-Task-63826-Description-735-3-0
        /// 通关焚骨矿窟12.塌陷矿区
        /// </summary>
        public const int LGTaskDescription73530 = 1803708904;
        /// <summary>
        /// LG-TaskConfig-Task-64263-Description-736-3-0
        /// 使村庄等级达到高级村庄VIII
        /// </summary>
        public const int LGTaskDescription73630 = 837527915;
        /// <summary>
        /// LG-TaskConfig-Task-63827-Description-737-3-0
        /// 提升灰烬矿脊探索等级到4级
        /// </summary>
        public const int LGTaskDescription73730 = 52214185;
        /// <summary>
        /// LG-TaskConfig-Task-63828-Description-738-3-0
        /// 打造任意装备3次
        /// </summary>
        public const int LGTaskDescription73830 = 1134264485;
        /// <summary>
        /// LG-TaskConfig-Task-63829-Description-739-3-0
        /// 通关焚骨矿窟16.悬空矿梯
        /// </summary>
        public const int LGTaskDescription73930 = 649771149;
        /// <summary>
        /// LG-TaskConfig-Task-63830-Description-740-3-0
        /// 提升灰烬矿脊探索等级到5级
        /// </summary>
        public const int LGTaskDescription74030 = 146387923;
        /// <summary>
        /// LG-TaskConfig-Task-63831-Description-741-3-0
        /// 通关焚骨矿窟20.矿窟集结
        /// </summary>
        public const int LGTaskDescription74130 = 1151540571;
        /// <summary>
        /// LG-TaskConfig-Task-64264-Description-742-3-0
        /// 使村庄等级达到高级村庄IX
        /// </summary>
        public const int LGTaskDescription74230 = 970292197;
        /// <summary>
        /// LG-TaskConfig-Task-63832-Description-743-3-0
        /// 提升灰烬矿脊探索等级到6级
        /// </summary>
        public const int LGTaskDescription74330 = 1245765256;
        /// <summary>
        /// LG-TaskConfig-Task-63833-Description-744-3-0
        /// 通关焚骨矿窟24.兽骸残坡
        /// </summary>
        public const int LGTaskDescription74430 = 1939777906;
        /// <summary>
        /// LG-TaskConfig-Task-63834-Description-745-3-0
        /// 提升灰烬矿脊探索等级到7级
        /// </summary>
        public const int LGTaskDescription74530 = 1759816728;
        /// <summary>
        /// LG-TaskConfig-Task-63836-Description-747-3-0
        /// 通关焚骨矿窟28.焚风长廊
        /// </summary>
        public const int LGTaskDescription74730 = 78101568;
        /// <summary>
        /// LG-TaskConfig-Task-63837-Description-748-3-0
        /// 提升灰烬矿脊探索等级到8级
        /// </summary>
        public const int LGTaskDescription74830 = 316478482;
        /// <summary>
        /// LG-TaskConfig-Task-63838-Description-749-3-0
        /// 通关焚骨矿窟30.矿脊集结
        /// </summary>
        public const int LGTaskDescription74930 = 1683806592;
        /// <summary>
        /// LG-TaskConfig-Task-64265-Description-750-3-0
        /// 使村庄等级达到高级村庄X
        /// </summary>
        public const int LGTaskDescription75030 = 256000957;
        /// <summary>
        /// LG-TaskConfig-Task-63839-Description-751-3-0
        /// 切换地图到风暴海岸
        /// </summary>
        public const int LGTaskDescription75130 = 129399958;
        /// <summary>
        /// LG-TaskConfig-Task-63840-Description-752-3-0
        /// 通关圣印之塔205层
        /// </summary>
        public const int LGTaskDescription75230 = 1035675115;
        /// <summary>
        /// LG-TaskConfig-Task-63841-Description-753-3-0
        /// 升级旅店到61级
        /// </summary>
        public const int LGTaskDescription75330 = 646950959;
        /// <summary>
        /// LG-TaskConfig-Task-63842-Description-754-3-0
        /// 升级医院到61级
        /// </summary>
        public const int LGTaskDescription75430 = 668575979;
        /// <summary>
        /// LG-TaskConfig-Task-63844-Description-756-3-0
        /// 通关怒涛海崖4.地精哨卡
        /// </summary>
        public const int LGTaskDescription75630 = 1809157155;
        /// <summary>
        /// LG-TaskConfig-Task-63845-Description-757-3-0
        /// 提升风暴海岸探索等级到2级
        /// </summary>
        public const int LGTaskDescription75730 = 595293183;
        /// <summary>
        /// LG-TaskConfig-Task-63846-Description-758-3-0
        /// 通关怒涛海崖8.海难营地
        /// </summary>
        public const int LGTaskDescription75830 = 1924833859;
        /// <summary>
        /// LG-TaskConfig-Task-63847-Description-759-3-0
        /// 提升风暴海岸探索等级到3级
        /// </summary>
        public const int LGTaskDescription75930 = 974768423;
        /// <summary>
        /// LG-TaskConfig-Task-63848-Description-760-3-0
        /// 通关怒涛海崖12.断桅船骸
        /// </summary>
        public const int LGTaskDescription76030 = 221629310;
        /// <summary>
        /// LG-TaskConfig-Task-63849-Description-761-3-0
        /// 提升风暴海岸探索等级到4级
        /// </summary>
        public const int LGTaskDescription76130 = 1884094738;
        /// <summary>
        /// LG-TaskConfig-Task-63851-Description-763-3-0
        /// 通关怒涛海崖16.珊瑚残礁
        /// </summary>
        public const int LGTaskDescription76330 = 1932144565;
        /// <summary>
        /// LG-TaskConfig-Task-63852-Description-764-3-0
        /// 提升风暴海岸探索等级到5级
        /// </summary>
        public const int LGTaskDescription76430 = 766199309;
        /// <summary>
        /// LG-TaskConfig-Task-63853-Description-765-3-0
        /// 通关怒涛海崖20.海窟集结
        /// </summary>
        public const int LGTaskDescription76530 = 556377793;
        /// <summary>
        /// LG-TaskConfig-Task-64266-Description-766-3-0
        /// 使村庄等级达到无畏要塞I
        /// </summary>
        public const int LGTaskDescription76630 = 1195778629;
        /// <summary>
        /// LG-TaskConfig-Task-63854-Description-767-3-0
        /// 提升风暴海岸探索等级到6级
        /// </summary>
        public const int LGTaskDescription76730 = 1353816638;
        /// <summary>
        /// LG-TaskConfig-Task-63855-Description-768-3-0
        /// 通关怒涛海崖24.悬藤木桥
        /// </summary>
        public const int LGTaskDescription76830 = 966304384;
        /// <summary>
        /// LG-TaskConfig-Task-63856-Description-769-3-0
        /// 提升风暴海岸探索等级到7级
        /// </summary>
        public const int LGTaskDescription76930 = 1981794066;
        /// <summary>
        /// LG-TaskConfig-Task-63857-Description-770-3-0
        /// 通关怒涛海崖28.不朽墓室
        /// </summary>
        public const int LGTaskDescription77030 = 1255644711;
        /// <summary>
        /// LG-TaskConfig-Task-63858-Description-771-3-0
        /// 提升风暴海岸探索等级到8级
        /// </summary>
        public const int LGTaskDescription77130 = 2036988821;
        /// <summary>
        /// LG-TaskConfig-Task-63859-Description-772-3-0
        /// 通关怒涛海崖32.风蚀石林
        /// </summary>
        public const int LGTaskDescription77230 = 77155351;
        /// <summary>
        /// LG-TaskConfig-Task-63860-Description-773-3-0
        /// 提升风暴海岸探索等级到9级
        /// </summary>
        public const int LGTaskDescription77330 = 646217796;
        /// <summary>
        /// LG-TaskConfig-Task-63861-Description-774-3-0
        /// 通关怒涛海崖36.双刃回廊
        /// </summary>
        public const int LGTaskDescription77430 = 1142752438;
        /// <summary>
        /// LG-TaskConfig-Task-63862-Description-775-3-0
        /// 提升风暴海岸探索等级到10级
        /// </summary>
        public const int LGTaskDescription77530 = 1263452828;
        /// <summary>
        /// LG-TaskConfig-Task-63864-Description-777-3-0
        /// 通关怒涛海崖40.风暴集结
        /// </summary>
        public const int LGTaskDescription77730 = 1221292428;
        /// <summary>
        /// LG-TaskConfig-Task-64267-Description-778-3-0
        /// 使村庄等级达到无畏要塞II
        /// </summary>
        public const int LGTaskDescription77830 = 2109058917;
        /// <summary>
        /// LG-TaskConfig-Task-63865-Description-779-3-0
        /// 提升风暴海岸探索等级到11级
        /// </summary>
        public const int LGTaskDescription77930 = 524398265;
        /// <summary>
        /// LG-TaskConfig-Task-63866-Description-780-3-0
        /// 切换地图到赤沙荒原
        /// </summary>
        public const int LGTaskDescription78030 = 612190044;
        /// <summary>
        /// LG-TaskConfig-Task-63867-Description-781-3-0
        /// 通关圣印之塔225层
        /// </summary>
        public const int LGTaskDescription78130 = 1295361820;
        /// <summary>
        /// LG-TaskConfig-Task-63868-Description-782-3-0
        /// 升级旅店到71级
        /// </summary>
        public const int LGTaskDescription78230 = 982954152;
        /// <summary>
        /// LG-TaskConfig-Task-63869-Description-783-3-0
        /// 升级医院到71级
        /// </summary>
        public const int LGTaskDescription78330 = 142537136;
        /// <summary>
        /// LG-TaskConfig-Task-63871-Description-785-3-0
        /// 通关炽日荒垒4.鸟妖巢崖
        /// </summary>
        public const int LGTaskDescription78530 = 318563527;
        /// <summary>
        /// LG-TaskConfig-Task-63872-Description-786-3-0
        /// 提升赤沙荒原探索等级到2级
        /// </summary>
        public const int LGTaskDescription78630 = 983286663;
        /// <summary>
        /// LG-TaskConfig-Task-63873-Description-787-3-0
        /// 通关炽日荒垒8.沙暴哨卡
        /// </summary>
        public const int LGTaskDescription78730 = 795681983;
        /// <summary>
        /// LG-TaskConfig-Task-63874-Description-788-3-0
        /// 提升赤沙荒原探索等级到3级
        /// </summary>
        public const int LGTaskDescription78830 = 348046679;
        /// <summary>
        /// LG-TaskConfig-Task-63875-Description-789-3-0
        /// 通关炽日荒垒12.兽群围栏
        /// </summary>
        public const int LGTaskDescription78930 = 2133971415;
        /// <summary>
        /// LG-TaskConfig-Task-63876-Description-790-3-0
        /// 提升赤沙荒原探索等级到4级
        /// </summary>
        public const int LGTaskDescription79030 = 1993236892;
        /// <summary>
        /// LG-TaskConfig-Task-63878-Description-792-3-0
        /// 通关炽日荒垒16.图腾石阵
        /// </summary>
        public const int LGTaskDescription79230 = 12094620;
        /// <summary>
        /// LG-TaskConfig-Task-63879-Description-793-3-0
        /// 提升赤沙荒原探索等级到5级
        /// </summary>
        public const int LGTaskDescription79330 = 453169392;
        /// <summary>
        /// LG-TaskConfig-Task-63880-Description-794-3-0
        /// 通关炽日荒垒20.部落集结
        /// </summary>
        public const int LGTaskDescription79430 = 1444801053;
        /// <summary>
        /// LG-TaskConfig-Task-64268-Description-795-3-0
        /// 使村庄等级达到无畏要塞III
        /// </summary>
        public const int LGTaskDescription79530 = 109981717;
        /// <summary>
        /// LG-TaskConfig-Task-63881-Description-796-3-0
        /// 提升赤沙荒原探索等级到6级
        /// </summary>
        public const int LGTaskDescription79630 = 1922576920;
        /// <summary>
        /// LG-TaskConfig-Task-63882-Description-797-3-0
        /// 通关炽日荒垒24.兽栅残迹
        /// </summary>
        public const int LGTaskDescription79730 = 510518558;
        /// <summary>
        /// LG-TaskConfig-Task-63883-Description-798-3-0
        /// 提升赤沙荒原探索等级到7级
        /// </summary>
        public const int LGTaskDescription79830 = 1195285504;
        /// <summary>
        /// LG-TaskConfig-Task-63884-Description-799-3-0
        /// 通关炽日荒垒28.掩尘遗迹
        /// </summary>
        public const int LGTaskDescription79930 = 1452922714;
        /// <summary>
        /// LG-TaskConfig-Task-63885-Description-800-3-0
        /// 提升赤沙荒原探索等级到8级
        /// </summary>
        public const int LGTaskDescription80030 = 572518366;
        /// <summary>
        /// LG-TaskConfig-Task-63886-Description-801-3-0
        /// 通关炽日荒垒32.炙阳石林
        /// </summary>
        public const int LGTaskDescription80130 = 2128749840;
        /// <summary>
        /// LG-TaskConfig-Task-63887-Description-802-3-0
        /// 提升赤沙荒原探索等级到9级
        /// </summary>
        public const int LGTaskDescription80230 = 280242830;
        /// <summary>
        /// LG-TaskConfig-Task-63888-Description-803-3-0
        /// 通关炽日荒垒36.弹坑凹地
        /// </summary>
        public const int LGTaskDescription80330 = 438775524;
        /// <summary>
        /// LG-TaskConfig-Task-63889-Description-804-3-0
        /// 提升赤沙荒原探索等级到10级
        /// </summary>
        public const int LGTaskDescription80430 = 1569091262;
        /// <summary>
        /// LG-TaskConfig-Task-63891-Description-806-3-0
        /// 通关炽日荒垒40.赤沙集结
        /// </summary>
        public const int LGTaskDescription80630 = 10000237;
        /// <summary>
        /// LG-TaskConfig-Task-64269-Description-807-3-0
        /// 使村庄等级达到无畏要塞IV
        /// </summary>
        public const int LGTaskDescription80730 = 711516572;
        /// <summary>
        /// LG-TaskConfig-Task-63892-Description-808-3-0
        /// 提升赤沙荒原探索等级到11级
        /// </summary>
        public const int LGTaskDescription80830 = 333385006;
        /// <summary>
        /// LG-TaskConfig-Task-63893-Description-809-3-0
        /// 切换地图到冰霜高地
        /// </summary>
        public const int LGTaskDescription80930 = 471537438;
        /// <summary>
        /// LG-TaskConfig-Task-63894-Description-810-3-0
        /// 通关圣印之塔250层
        /// </summary>
        public const int LGTaskDescription81030 = 894086029;
        /// <summary>
        /// LG-TaskConfig-Task-63895-Description-811-3-0
        /// 升级旅店到81级
        /// </summary>
        public const int LGTaskDescription81130 = 1976023585;
        /// <summary>
        /// LG-TaskConfig-Task-63896-Description-812-3-0
        /// 升级医院到81级
        /// </summary>
        public const int LGTaskDescription81230 = 519856513;
        /// <summary>
        /// LG-TaskConfig-Task-63898-Description-814-3-0
        /// 通关霜冠孤峰4.冰晶石柱
        /// </summary>
        public const int LGTaskDescription81430 = 1109704093;
        /// <summary>
        /// LG-TaskConfig-Task-63899-Description-815-3-0
        /// 提升冰霜高地探索等级到2级
        /// </summary>
        public const int LGTaskDescription81530 = 962845689;
        /// <summary>
        /// LG-TaskConfig-Task-63900-Description-816-3-0
        /// 通关霜冠孤峰8.深谷兽穴
        /// </summary>
        public const int LGTaskDescription81630 = 1930283941;
        /// <summary>
        /// LG-TaskConfig-Task-63901-Description-817-3-0
        /// 提升冰霜高地探索等级到3级
        /// </summary>
        public const int LGTaskDescription81730 = 1880313017;
        /// <summary>
        /// LG-TaskConfig-Task-63902-Description-818-3-0
        /// 通关霜冠孤峰12.封冻浅湾
        /// </summary>
        public const int LGTaskDescription81830 = 1441912669;
        /// <summary>
        /// LG-TaskConfig-Task-63903-Description-819-3-0
        /// 提升冰霜高地探索等级到4级
        /// </summary>
        public const int LGTaskDescription81930 = 203106033;
        /// <summary>
        /// LG-TaskConfig-Task-63905-Description-821-3-0
        /// 通关霜冠孤峰16.雾凇哨口
        /// </summary>
        public const int LGTaskDescription82130 = 695890564;
        /// <summary>
        /// LG-TaskConfig-Task-63906-Description-822-3-0
        /// 提升冰霜高地探索等级到5级
        /// </summary>
        public const int LGTaskDescription82230 = 2122730768;
        /// <summary>
        /// LG-TaskConfig-Task-63907-Description-823-3-0
        /// 通关霜冠孤峰20.冰湖集结
        /// </summary>
        public const int LGTaskDescription82330 = 595046036;
        /// <summary>
        /// LG-TaskConfig-Task-64270-Description-824-3-0
        /// 使村庄等级达到无畏要塞V
        /// </summary>
        public const int LGTaskDescription82430 = 996688081;
        /// <summary>
        /// LG-TaskConfig-Task-63908-Description-825-3-0
        /// 提升冰霜高地探索等级到6级
        /// </summary>
        public const int LGTaskDescription82530 = 1799477091;
        /// <summary>
        /// LG-TaskConfig-Task-63909-Description-826-3-0
        /// 通关霜冠孤峰24.悬索吊桥
        /// </summary>
        public const int LGTaskDescription82630 = 1074814917;
        /// <summary>
        /// LG-TaskConfig-Task-63910-Description-827-3-0
        /// 提升冰霜高地探索等级到7级
        /// </summary>
        public const int LGTaskDescription82730 = 1397433908;
        /// <summary>
        /// LG-TaskConfig-Task-63911-Description-828-3-0
        /// 通关霜冠孤峰28.冷雾回廊
        /// </summary>
        public const int LGTaskDescription82830 = 2091949426;
        /// <summary>
        /// LG-TaskConfig-Task-63912-Description-829-3-0
        /// 提升冰霜高地探索等级到8级
        /// </summary>
        public const int LGTaskDescription82930 = 299459488;
        /// <summary>
        /// LG-TaskConfig-Task-63913-Description-830-3-0
        /// 通关霜冠孤峰32.霜牙石丛
        /// </summary>
        public const int LGTaskDescription83030 = 1512821245;
        /// <summary>
        /// LG-TaskConfig-Task-63914-Description-831-3-0
        /// 提升冰霜高地探索等级到9级
        /// </summary>
        public const int LGTaskDescription83130 = 794642631;
        /// <summary>
        /// LG-TaskConfig-Task-63915-Description-832-3-0
        /// 通关霜冠孤峰36.霜风长廊
        /// </summary>
        public const int LGTaskDescription83230 = 1524694141;
        /// <summary>
        /// LG-TaskConfig-Task-63916-Description-833-3-0
        /// 提升冰霜高地探索等级到10级
        /// </summary>
        public const int LGTaskDescription83330 = 949992963;
        /// <summary>
        /// LG-TaskConfig-Task-63918-Description-835-3-0
        /// 通关霜冠孤峰40.冰霜集结
        /// </summary>
        public const int LGTaskDescription83530 = 1404231791;
        /// <summary>
        /// LG-TaskConfig-Task-64271-Description-836-3-0
        /// 使村庄等级达到无畏要塞VI
        /// </summary>
        public const int LGTaskDescription83630 = 1764951313;
        /// <summary>
        /// LG-TaskConfig-Task-63919-Description-837-3-0
        /// 提升冰霜高地探索等级到11级
        /// </summary>
        public const int LGTaskDescription83730 = 1899710546;
        /// <summary>
        /// LG-TaskConfig-Task-63920-Description-838-3-0
        /// 切换地图到巨魔台地
        /// </summary>
        public const int LGTaskDescription83830 = 1330348107;
        /// <summary>
        /// LG-TaskConfig-Task-63921-Description-839-3-0
        /// 通关圣印之塔280层
        /// </summary>
        public const int LGTaskDescription83930 = 1077193435;
        /// <summary>
        /// LG-TaskConfig-Task-63922-Description-840-3-0
        /// 升级旅店到91级
        /// </summary>
        public const int LGTaskDescription84030 = 951515270;
        /// <summary>
        /// LG-TaskConfig-Task-63923-Description-841-3-0
        /// 升级医院到91级
        /// </summary>
        public const int LGTaskDescription84130 = 1865882246;
        /// <summary>
        /// LG-TaskConfig-Task-63925-Description-843-3-0
        /// 通关颅骨高台4.兽人哨棚
        /// </summary>
        public const int LGTaskDescription84330 = 1495790730;
        /// <summary>
        /// LG-TaskConfig-Task-63926-Description-844-3-0
        /// 提升巨魔台地探索等级到2级
        /// </summary>
        public const int LGTaskDescription84430 = 1296746222;
        /// <summary>
        /// LG-TaskConfig-Task-63927-Description-845-3-0
        /// 通关颅骨高台8.颅骨栅墙
        /// </summary>
        public const int LGTaskDescription84530 = 1434898654;
        /// <summary>
        /// LG-TaskConfig-Task-63928-Description-846-3-0
        /// 提升巨魔台地探索等级到3级
        /// </summary>
        public const int LGTaskDescription84630 = 88471962;
        /// <summary>
        /// LG-TaskConfig-Task-63929-Description-847-3-0
        /// 通关颅骨高台12.烟熏铁炉
        /// </summary>
        public const int LGTaskDescription84730 = 973158122;
        /// <summary>
        /// LG-TaskConfig-Task-63930-Description-848-3-0
        /// 提升巨魔台地探索等级到4级
        /// </summary>
        public const int LGTaskDescription84830 = 1028767285;
        /// <summary>
        /// LG-TaskConfig-Task-63932-Description-850-3-0
        /// 通关颅骨高台16.囚笼围场
        /// </summary>
        public const int LGTaskDescription85030 = 1576594742;
        /// <summary>
        /// LG-TaskConfig-Task-63933-Description-851-3-0
        /// 提升巨魔台地探索等级到5级
        /// </summary>
        public const int LGTaskDescription85130 = 1622765066;
        /// <summary>
        /// LG-TaskConfig-Task-63934-Description-852-3-0
        /// 通关颅骨高台20.村寨集结
        /// </summary>
        public const int LGTaskDescription85230 = 1705926054;
        /// <summary>
        /// LG-TaskConfig-Task-64272-Description-853-3-0
        /// 使村庄等级达到无畏要塞VII
        /// </summary>
        public const int LGTaskDescription85330 = 566434709;
        /// <summary>
        /// LG-TaskConfig-Task-63935-Description-854-3-0
        /// 提升巨魔台地探索等级到6级
        /// </summary>
        public const int LGTaskDescription85430 = 1793724123;
        /// <summary>
        /// LG-TaskConfig-Task-63936-Description-855-3-0
        /// 通关颅骨高台24.龙牙陡阶
        /// </summary>
        public const int LGTaskDescription85530 = 979040073;
        /// <summary>
        /// LG-TaskConfig-Task-63937-Description-856-3-0
        /// 提升巨魔台地探索等级到7级
        /// </summary>
        public const int LGTaskDescription85630 = 1978109695;
        /// <summary>
        /// LG-TaskConfig-Task-63938-Description-857-3-0
        /// 通关颅骨高台28.骸骨谷地
        /// </summary>
        public const int LGTaskDescription85730 = 243784505;
        /// <summary>
        /// LG-TaskConfig-Task-63939-Description-858-3-0
        /// 提升巨魔台地探索等级到8级
        /// </summary>
        public const int LGTaskDescription85830 = 1180443867;
        /// <summary>
        /// LG-TaskConfig-Task-63940-Description-859-3-0
        /// 通关颅骨高台32.哨卫石像
        /// </summary>
        public const int LGTaskDescription85930 = 2142376656;
        /// <summary>
        /// LG-TaskConfig-Task-63941-Description-860-3-0
        /// 提升巨魔台地探索等级到9级
        /// </summary>
        public const int LGTaskDescription86030 = 2008065331;
        /// <summary>
        /// LG-TaskConfig-Task-63942-Description-861-3-0
        /// 通关颅骨高台36.残偶废坑
        /// </summary>
        public const int LGTaskDescription86130 = 552403461;
        /// <summary>
        /// LG-TaskConfig-Task-63943-Description-862-3-0
        /// 提升巨魔台地探索等级到10级
        /// </summary>
        public const int LGTaskDescription86230 = 1308941435;
        /// <summary>
        /// LG-TaskConfig-Task-63945-Description-864-3-0
        /// 通关颅骨高台40.台地集结
        /// </summary>
        public const int LGTaskDescription86430 = 605328355;
        /// <summary>
        /// LG-TaskConfig-Task-64273-Description-865-3-0
        /// 使村庄等级达到无畏要塞VIII
        /// </summary>
        public const int LGTaskDescription86530 = 62611915;
        /// <summary>
        /// LG-TaskConfig-Task-63946-Description-866-3-0
        /// 提升巨魔台地探索等级到11级
        /// </summary>
        public const int LGTaskDescription86630 = 1172055188;
        /// <summary>
        /// LG-TaskConfig-Task-63947-Description-867-3-0
        /// 切换地图到月影废墟
        /// </summary>
        public const int LGTaskDescription86730 = 1124990312;
        /// <summary>
        /// LG-TaskConfig-Task-63948-Description-868-3-0
        /// 通关圣印之塔315层
        /// </summary>
        public const int LGTaskDescription86830 = 907115964;
        /// <summary>
        /// LG-TaskConfig-Task-63949-Description-869-3-0
        /// 升级旅店到101级
        /// </summary>
        public const int LGTaskDescription86930 = 617462448;
        /// <summary>
        /// LG-TaskConfig-Task-63950-Description-870-3-0
        /// 升级医院到101级
        /// </summary>
        public const int LGTaskDescription87030 = 973784328;
        /// <summary>
        /// LG-TaskConfig-Task-63952-Description-872-3-0
        /// 通关月影废墟5.崖边货栈
        /// </summary>
        public const int LGTaskDescription87230 = 1395237836;
        /// <summary>
        /// LG-TaskConfig-Task-63953-Description-873-3-0
        /// 提升月影废墟探索等级到2级
        /// </summary>
        public const int LGTaskDescription87330 = 1249379116;
        /// <summary>
        /// LG-TaskConfig-Task-63954-Description-874-3-0
        /// 通关月影废墟10.崖脚集结
        /// </summary>
        public const int LGTaskDescription87430 = 530313928;
        /// <summary>
        /// LG-TaskConfig-Task-63955-Description-875-3-0
        /// 提升月影废墟探索等级到3级
        /// </summary>
        public const int LGTaskDescription87530 = 1109510512;
        /// <summary>
        /// LG-TaskConfig-Task-63956-Description-876-3-0
        /// 通关月影废墟15.龙骨梁桥
        /// </summary>
        public const int LGTaskDescription87630 = 867619572;
        /// <summary>
        /// LG-TaskConfig-Task-63957-Description-877-3-0
        /// 提升月影废墟探索等级到4级
        /// </summary>
        public const int LGTaskDescription87730 = 151865732;
        /// <summary>
        /// LG-TaskConfig-Task-63959-Description-879-3-0
        /// 通关月影废墟20.村寨集结
        /// </summary>
        public const int LGTaskDescription87930 = 1673579280;
        /// <summary>
        /// LG-TaskConfig-Task-64274-Description-880-3-0
        /// 使村庄等级达到无畏要塞IX
        /// </summary>
        public const int LGTaskDescription88030 = 1843351583;
        /// <summary>
        /// LG-TaskConfig-Task-63960-Description-881-3-0
        /// 提升月影废墟探索等级到5级
        /// </summary>
        public const int LGTaskDescription88130 = 285227619;
        /// <summary>
        /// LG-TaskConfig-Task-63961-Description-882-3-0
        /// 通关月影废墟25.腐骨祭坑
        /// </summary>
        public const int LGTaskDescription88230 = 1283457089;
        /// <summary>
        /// LG-TaskConfig-Task-63962-Description-883-3-0
        /// 提升月影废墟探索等级到6级
        /// </summary>
        public const int LGTaskDescription88330 = 2140121571;
        /// <summary>
        /// LG-TaskConfig-Task-63963-Description-884-3-0
        /// 通关月影废墟30.龙骨集结
        /// </summary>
        public const int LGTaskDescription88430 = 2142698581;
        /// <summary>
        /// LG-TaskConfig-Task-63964-Description-885-3-0
        /// 提升月影废墟探索等级到7级
        /// </summary>
        public const int LGTaskDescription88530 = 2002427515;
        /// <summary>
        /// LG-TaskConfig-Task-63965-Description-886-3-0
        /// 通关月影废墟35.石偶工坊
        /// </summary>
        public const int LGTaskDescription88630 = 1263342313;
        /// <summary>
        /// LG-TaskConfig-Task-63966-Description-887-3-0
        /// 提升月影废墟探索等级到8级
        /// </summary>
        public const int LGTaskDescription88730 = 102616875;
        /// <summary>
        /// LG-TaskConfig-Task-63967-Description-888-3-0
        /// 通关月影废墟40.台地集结
        /// </summary>
        public const int LGTaskDescription88830 = 929625269;
        /// <summary>
        /// LG-TaskConfig-Task-64275-Description-889-3-0
        /// 使村庄等级达到无畏要塞X
        /// </summary>
        public const int LGTaskDescription88930 = 804669471;
        /// <summary>
        /// LG-TaskConfig-Task-63968-Description-890-3-0
        /// 提升月影废墟探索等级到9级
        /// </summary>
        public const int LGTaskDescription89030 = 1970412065;
        /// <summary>
        /// LG-TaskConfig-Task-63969-Description-891-3-0
        /// 通关月影废墟45.台地集结
        /// </summary>
        public const int LGTaskDescription89130 = 1437115205;
        /// <summary>
        /// LG-TaskConfig-Task-63970-Description-892-3-0
        /// 提升月影废墟探索等级到10级
        /// </summary>
        public const int LGTaskDescription89230 = 1230974274;
        /// <summary>
        /// LG-TaskConfig-Task-63972-Description-894-3-0
        /// 通关月影废墟50.台地集结
        /// </summary>
        public const int LGTaskDescription89430 = 778965058;
        /// <summary>
        /// LG-TaskConfig-Task-63973-Description-895-3-0
        /// 提升月影废墟探索等级到11级
        /// </summary>
        public const int LGTaskDescription89530 = 627000246;
        /// <summary>
        /// LG-TaskConfig-Task-63974-Description-896-3-0
        /// 切换地图到断矛峡谷
        /// </summary>
        public const int LGTaskDescription89630 = 349779722;
        /// <summary>
        /// LG-TaskConfig-Task-63975-Description-897-3-0
        /// 通关圣印之塔350层
        /// </summary>
        public const int LGTaskDescription89730 = 506796358;
        /// <summary>
        /// LG-TaskConfig-Task-63976-Description-898-3-0
        /// 升级旅店到111级
        /// </summary>
        public const int LGTaskDescription89830 = 1122802618;
        /// <summary>
        /// LG-TaskConfig-Task-63977-Description-899-3-0
        /// 升级医院到111级
        /// </summary>
        public const int LGTaskDescription89930 = 1820760678;
        /// <summary>
        /// LG-TaskConfig-Task-63979-Description-901-3-0
        /// 通关断矛峡谷5.崖边货栈
        /// </summary>
        public const int LGTaskDescription90130 = 157469370;
        /// <summary>
        /// LG-TaskConfig-Task-63980-Description-902-3-0
        /// 提升断矛峡谷探索等级到2级
        /// </summary>
        public const int LGTaskDescription90230 = 1633084559;
        /// <summary>
        /// LG-TaskConfig-Task-63981-Description-903-3-0
        /// 通关断矛峡谷10.崖脚集结
        /// </summary>
        public const int LGTaskDescription90330 = 1979260767;
        /// <summary>
        /// LG-TaskConfig-Task-63982-Description-904-3-0
        /// 提升断矛峡谷探索等级到3级
        /// </summary>
        public const int LGTaskDescription90430 = 1693726819;
        /// <summary>
        /// LG-TaskConfig-Task-63983-Description-905-3-0
        /// 通关断矛峡谷15.龙骨梁桥
        /// </summary>
        public const int LGTaskDescription90530 = 549370491;
        /// <summary>
        /// LG-TaskConfig-Task-63984-Description-906-3-0
        /// 提升断矛峡谷探索等级到4级
        /// </summary>
        public const int LGTaskDescription90630 = 439237351;
        /// <summary>
        /// LG-TaskConfig-Task-63986-Description-908-3-0
        /// 通关断矛峡谷20.村寨集结
        /// </summary>
        public const int LGTaskDescription90830 = 1944374387;
        /// <summary>
        /// LG-TaskConfig-Task-64276-Description-909-3-0
        /// 使村庄等级达到暴风之城I
        /// </summary>
        public const int LGTaskDescription90930 = 287593765;
        /// <summary>
        /// LG-TaskConfig-Task-63987-Description-910-3-0
        /// 提升断矛峡谷探索等级到5级
        /// </summary>
        public const int LGTaskDescription91030 = 1006025305;
        /// <summary>
        /// LG-TaskConfig-Task-63988-Description-911-3-0
        /// 通关断矛峡谷25.腐骨祭坑
        /// </summary>
        public const int LGTaskDescription91130 = 372462151;
        /// <summary>
        /// LG-TaskConfig-Task-63989-Description-912-3-0
        /// 提升断矛峡谷探索等级到6级
        /// </summary>
        public const int LGTaskDescription91230 = 817446897;
        /// <summary>
        /// LG-TaskConfig-Task-63990-Description-913-3-0
        /// 通关断矛峡谷30.龙骨集结
        /// </summary>
        public const int LGTaskDescription91330 = 1852805844;
        /// <summary>
        /// LG-TaskConfig-Task-63991-Description-914-3-0
        /// 提升断矛峡谷探索等级到7级
        /// </summary>
        public const int LGTaskDescription91430 = 198782010;
        /// <summary>
        /// LG-TaskConfig-Task-63992-Description-915-3-0
        /// 通关断矛峡谷35.石偶工坊
        /// </summary>
        public const int LGTaskDescription91530 = 235669228;
        /// <summary>
        /// LG-TaskConfig-Task-63993-Description-916-3-0
        /// 提升断矛峡谷探索等级到8级
        /// </summary>
        public const int LGTaskDescription91630 = 1362142966;
        /// <summary>
        /// LG-TaskConfig-Task-63994-Description-917-3-0
        /// 通关断矛峡谷40.台地集结
        /// </summary>
        public const int LGTaskDescription91730 = 1041331484;
        /// <summary>
        /// LG-TaskConfig-Task-64277-Description-918-3-0
        /// 使村庄等级达到暴风之城II
        /// </summary>
        public const int LGTaskDescription91830 = 1212534988;
        /// <summary>
        /// LG-TaskConfig-Task-63995-Description-919-3-0
        /// 提升断矛峡谷探索等级到9级
        /// </summary>
        public const int LGTaskDescription91930 = 903239909;
        /// <summary>
        /// LG-TaskConfig-Task-63996-Description-920-3-0
        /// 通关断矛峡谷45.台地集结
        /// </summary>
        public const int LGTaskDescription92030 = 1783265056;
        /// <summary>
        /// LG-TaskConfig-Task-63997-Description-921-3-0
        /// 提升断矛峡谷探索等级到10级
        /// </summary>
        public const int LGTaskDescription92130 = 1152554628;
        /// <summary>
        /// LG-TaskConfig-Task-63999-Description-923-3-0
        /// 通关断矛峡谷50.台地集结
        /// </summary>
        public const int LGTaskDescription92330 = 1645489256;
        /// <summary>
        /// LG-TaskConfig-Task-64000-Description-924-3-0
        /// 提升断矛峡谷探索等级到11级
        /// </summary>
        public const int LGTaskDescription92430 = 499730479;
        /// <summary>
        /// LG-TaskConfig-Task-64001-Description-925-3-0
        /// 切换地图到黑铁堡垒
        /// </summary>
        public const int LGTaskDescription92530 = 1145054403;
        /// <summary>
        /// LG-TaskConfig-Task-64002-Description-926-3-0
        /// 通关圣印之塔385层
        /// </summary>
        public const int LGTaskDescription92630 = 1832579319;
        /// <summary>
        /// LG-TaskConfig-Task-64003-Description-927-3-0
        /// 升级旅店到121级
        /// </summary>
        public const int LGTaskDescription92730 = 395966107;
        /// <summary>
        /// LG-TaskConfig-Task-64004-Description-928-3-0
        /// 升级医院到121级
        /// </summary>
        public const int LGTaskDescription92830 = 1543096071;
        /// <summary>
        /// LG-TaskConfig-Task-64006-Description-930-3-0
        /// 通关黑铁堡垒5.崖边货栈
        /// </summary>
        public const int LGTaskDescription93030 = 651435492;
        /// <summary>
        /// LG-TaskConfig-Task-64007-Description-931-3-0
        /// 提升黑铁堡垒探索等级到2级
        /// </summary>
        public const int LGTaskDescription93130 = 1058631956;
        /// <summary>
        /// LG-TaskConfig-Task-64008-Description-932-3-0
        /// 通关黑铁堡垒10.崖脚集结
        /// </summary>
        public const int LGTaskDescription93230 = 1450560932;
        /// <summary>
        /// LG-TaskConfig-Task-64009-Description-933-3-0
        /// 提升黑铁堡垒探索等级到3级
        /// </summary>
        public const int LGTaskDescription93330 = 670557188;
        /// <summary>
        /// LG-TaskConfig-Task-64010-Description-934-3-0
        /// 通关黑铁堡垒15.龙骨梁桥
        /// </summary>
        public const int LGTaskDescription93430 = 1336578631;
        /// <summary>
        /// LG-TaskConfig-Task-64011-Description-935-3-0
        /// 提升黑铁堡垒探索等级到4级
        /// </summary>
        public const int LGTaskDescription93530 = 212904599;
        /// <summary>
        /// LG-TaskConfig-Task-64013-Description-937-3-0
        /// 通关黑铁堡垒20.村寨集结
        /// </summary>
        public const int LGTaskDescription93730 = 48377315;
        /// <summary>
        /// LG-TaskConfig-Task-64278-Description-938-3-0
        /// 使村庄等级达到暴风之城III
        /// </summary>
        public const int LGTaskDescription93830 = 566265095;
        /// <summary>
        /// LG-TaskConfig-Task-64014-Description-939-3-0
        /// 提升黑铁堡垒探索等级到5级
        /// </summary>
        public const int LGTaskDescription93930 = 1530202796;
        /// <summary>
        /// LG-TaskConfig-Task-64015-Description-940-3-0
        /// 通关黑铁堡垒25.腐骨祭坑
        /// </summary>
        public const int LGTaskDescription94030 = 1882183423;
        /// <summary>
        /// LG-TaskConfig-Task-64016-Description-941-3-0
        /// 提升黑铁堡垒探索等级到6级
        /// </summary>
        public const int LGTaskDescription94130 = 1734262685;
        /// <summary>
        /// LG-TaskConfig-Task-64017-Description-942-3-0
        /// 通关黑铁堡垒30.龙骨集结
        /// </summary>
        public const int LGTaskDescription94230 = 849687287;
        /// <summary>
        /// LG-TaskConfig-Task-64018-Description-943-3-0
        /// 提升黑铁堡垒探索等级到7级
        /// </summary>
        public const int LGTaskDescription94330 = 592087705;
        /// <summary>
        /// LG-TaskConfig-Task-64019-Description-944-3-0
        /// 通关黑铁堡垒35.石偶工坊
        /// </summary>
        public const int LGTaskDescription94430 = 728005647;
        /// <summary>
        /// LG-TaskConfig-Task-64020-Description-945-3-0
        /// 提升黑铁堡垒探索等级到8级
        /// </summary>
        public const int LGTaskDescription94530 = 432922716;
        /// <summary>
        /// LG-TaskConfig-Task-64021-Description-946-3-0
        /// 通关黑铁堡垒40.台地集结
        /// </summary>
        public const int LGTaskDescription94630 = 1573952242;
        /// <summary>
        /// LG-TaskConfig-Task-64022-Description-947-3-0
        /// 提升黑铁堡垒探索等级到9级
        /// </summary>
        public const int LGTaskDescription94730 = 1151986036;
        /// <summary>
        /// LG-TaskConfig-Task-64023-Description-948-3-0
        /// 通关黑铁堡垒45.台地集结
        /// </summary>
        public const int LGTaskDescription94830 = 1502880326;
        /// <summary>
        /// LG-TaskConfig-Task-64024-Description-949-3-0
        /// 提升黑铁堡垒探索等级到10级
        /// </summary>
        public const int LGTaskDescription94930 = 450409420;
        /// <summary>
        /// LG-TaskConfig-Task-64026-Description-951-3-0
        /// 通关黑铁堡垒50.台地集结
        /// </summary>
        public const int LGTaskDescription95130 = 996405599;
        /// <summary>
        /// LG-TaskConfig-Task-64279-Description-952-3-0
        /// 使村庄等级达到暴风之城IV
        /// </summary>
        public const int LGTaskDescription95230 = 173311648;
        /// <summary>
        /// LG-TaskConfig-Task-64027-Description-953-3-0
        /// 提升黑铁堡垒探索等级到11级
        /// </summary>
        public const int LGTaskDescription95330 = 2129337478;
        /// <summary>
        /// LG-TaskConfig-Task-64028-Description-954-3-0
        /// 切换地图到迷雾群岛
        /// </summary>
        public const int LGTaskDescription95430 = 1554125006;
        /// <summary>
        /// LG-TaskConfig-Task-64029-Description-955-3-0
        /// 通关圣印之塔420层
        /// </summary>
        public const int LGTaskDescription95530 = 257021578;
        /// <summary>
        /// LG-TaskConfig-Task-64030-Description-956-3-0
        /// 升级旅店到131级
        /// </summary>
        public const int LGTaskDescription95630 = 1081441269;
        /// <summary>
        /// LG-TaskConfig-Task-64031-Description-957-3-0
        /// 升级医院到131级
        /// </summary>
        public const int LGTaskDescription95730 = 1420660425;
        /// <summary>
        /// LG-TaskConfig-Task-64033-Description-959-3-0
        /// 通关迷雾群岛5.崖边货栈
        /// </summary>
        public const int LGTaskDescription95930 = 1849764417;
        /// <summary>
        /// LG-TaskConfig-Task-64034-Description-960-3-0
        /// 提升迷雾群岛探索等级到2级
        /// </summary>
        public const int LGTaskDescription96030 = 1736139792;
        /// <summary>
        /// LG-TaskConfig-Task-64035-Description-961-3-0
        /// 通关迷雾群岛10.崖脚集结
        /// </summary>
        public const int LGTaskDescription96130 = 1865922148;
        /// <summary>
        /// LG-TaskConfig-Task-64036-Description-962-3-0
        /// 提升迷雾群岛探索等级到3级
        /// </summary>
        public const int LGTaskDescription96230 = 200060744;
        /// <summary>
        /// LG-TaskConfig-Task-64037-Description-963-3-0
        /// 通关迷雾群岛15.龙骨梁桥
        /// </summary>
        public const int LGTaskDescription96330 = 2033795444;
        /// <summary>
        /// LG-TaskConfig-Task-64038-Description-964-3-0
        /// 提升迷雾群岛探索等级到4级
        /// </summary>
        public const int LGTaskDescription96430 = 1786681232;
        /// <summary>
        /// LG-TaskConfig-Task-64040-Description-966-3-0
        /// 通关迷雾群岛20.村寨集结
        /// </summary>
        public const int LGTaskDescription96630 = 976721853;
        /// <summary>
        /// LG-TaskConfig-Task-64041-Description-967-3-0
        /// 提升迷雾群岛探索等级到5级
        /// </summary>
        public const int LGTaskDescription96730 = 1797110113;
        /// <summary>
        /// LG-TaskConfig-Task-64042-Description-968-3-0
        /// 通关迷雾群岛25.腐骨祭坑
        /// </summary>
        public const int LGTaskDescription96830 = 897957353;
        /// <summary>
        /// LG-TaskConfig-Task-64043-Description-969-3-0
        /// 提升迷雾群岛探索等级到6级
        /// </summary>
        public const int LGTaskDescription96930 = 1947120765;
        /// <summary>
        /// LG-TaskConfig-Task-64044-Description-970-3-0
        /// 通关迷雾群岛30.龙骨集结
        /// </summary>
        public const int LGTaskDescription97030 = 214819174;
        /// <summary>
        /// LG-TaskConfig-Task-64045-Description-971-3-0
        /// 提升迷雾群岛探索等级到7级
        /// </summary>
        public const int LGTaskDescription97130 = 403852486;
        /// <summary>
        /// LG-TaskConfig-Task-64046-Description-972-3-0
        /// 通关迷雾群岛35.石偶工坊
        /// </summary>
        public const int LGTaskDescription97230 = 479289642;
        /// <summary>
        /// LG-TaskConfig-Task-64047-Description-973-3-0
        /// 提升迷雾群岛探索等级到8级
        /// </summary>
        public const int LGTaskDescription97330 = 1084873778;
        /// <summary>
        /// LG-TaskConfig-Task-64048-Description-974-3-0
        /// 通关迷雾群岛40.台地集结
        /// </summary>
        public const int LGTaskDescription97430 = 1209541526;
        /// <summary>
        /// LG-TaskConfig-Task-64049-Description-975-3-0
        /// 提升迷雾群岛探索等级到9级
        /// </summary>
        public const int LGTaskDescription97530 = 1819432902;
        /// <summary>
        /// LG-TaskConfig-Task-64050-Description-976-3-0
        /// 通关迷雾群岛45.台地集结
        /// </summary>
        public const int LGTaskDescription97630 = 190466117;
        /// <summary>
        /// LG-TaskConfig-Task-64051-Description-977-3-0
        /// 提升迷雾群岛探索等级到10级
        /// </summary>
        public const int LGTaskDescription97730 = 985930829;
        /// <summary>
        /// LG-TaskConfig-Task-64053-Description-979-3-0
        /// 通关迷雾群岛50.台地集结
        /// </summary>
        public const int LGTaskDescription97930 = 2021889765;
        /// <summary>
        /// LG-TaskConfig-Task-64280-Description-980-3-0
        /// 使村庄等级达到暴风之城V
        /// </summary>
        public const int LGTaskDescription98030 = 1574302487;
        /// <summary>
        /// LG-TaskConfig-Task-64054-Description-981-3-0
        /// 提升迷雾群岛探索等级到11级
        /// </summary>
        public const int LGTaskDescription98130 = 1637947551;
        /// <summary>
        /// LG-TaskConfig-Task-64055-Description-982-3-0
        /// 切换地图到龙骨荒丘
        /// </summary>
        public const int LGTaskDescription98230 = 1608043629;
        /// <summary>
        /// LG-TaskConfig-Task-64056-Description-983-3-0
        /// 通关圣印之塔435层
        /// </summary>
        public const int LGTaskDescription98330 = 200566519;
        /// <summary>
        /// LG-TaskConfig-Task-64057-Description-984-3-0
        /// 升级旅店到141级
        /// </summary>
        public const int LGTaskDescription98430 = 828584625;
        /// <summary>
        /// LG-TaskConfig-Task-64058-Description-985-3-0
        /// 升级医院到141级
        /// </summary>
        public const int LGTaskDescription98530 = 1322875263;
        /// <summary>
        /// LG-TaskConfig-Task-64060-Description-987-3-0
        /// 通关龙骨荒丘5.崖边货栈
        /// </summary>
        public const int LGTaskDescription98730 = 853524666;
        /// <summary>
        /// LG-TaskConfig-Task-64061-Description-988-3-0
        /// 提升龙骨荒丘探索等级到2级
        /// </summary>
        public const int LGTaskDescription98830 = 1046556008;
        /// <summary>
        /// LG-TaskConfig-Task-64062-Description-989-3-0
        /// 通关龙骨荒丘10.崖脚集结
        /// </summary>
        public const int LGTaskDescription98930 = 433259270;
        /// <summary>
        /// LG-TaskConfig-Task-64063-Description-990-3-0
        /// 提升龙骨荒丘探索等级到3级
        /// </summary>
        public const int LGTaskDescription99030 = 1168055711;
        /// <summary>
        /// LG-TaskConfig-Task-64064-Description-991-3-0
        /// 通关龙骨荒丘15.龙骨梁桥
        /// </summary>
        public const int LGTaskDescription99130 = 1547298929;
        /// <summary>
        /// LG-TaskConfig-Task-64065-Description-992-3-0
        /// 提升龙骨荒丘探索等级到4级
        /// </summary>
        public const int LGTaskDescription99230 = 154772439;
        /// <summary>
        /// LG-TaskConfig-Task-64067-Description-994-3-0
        /// 通关龙骨荒丘20.村寨集结
        /// </summary>
        public const int LGTaskDescription99430 = 642755343;
        /// <summary>
        /// LG-TaskConfig-Task-64068-Description-995-3-0
        /// 提升龙骨荒丘探索等级到5级
        /// </summary>
        public const int LGTaskDescription99530 = 1957329657;
        /// <summary>
        /// LG-TaskConfig-Task-64069-Description-996-3-0
        /// 通关龙骨荒丘25.腐骨祭坑
        /// </summary>
        public const int LGTaskDescription99630 = 1727625383;
        /// <summary>
        /// LG-TaskConfig-Task-64070-Description-997-3-0
        /// 提升龙骨荒丘探索等级到6级
        /// </summary>
        public const int LGTaskDescription99730 = 1092895290;
        /// <summary>
        /// LG-TaskConfig-Task-64071-Description-998-3-0
        /// 通关龙骨荒丘30.龙骨集结
        /// </summary>
        public const int LGTaskDescription99830 = 492858524;
        /// <summary>
        /// LG-TaskConfig-Task-64072-Description-999-3-0
        /// 提升龙骨荒丘探索等级到7级
        /// </summary>
        public const int LGTaskDescription99930 = 659544634;
        /// <summary>
        /// LG-TaskConfig-Task-64073-Description-1000-3-0
        /// 通关龙骨荒丘35.石偶工坊
        /// </summary>
        public const int LGTaskDescription100030 = 1513672827;
        /// <summary>
        /// LG-TaskConfig-Task-64074-Description-1001-3-0
        /// 提升龙骨荒丘探索等级到8级
        /// </summary>
        public const int LGTaskDescription100130 = 1685689219;
        /// <summary>
        /// LG-TaskConfig-Task-64075-Description-1002-3-0
        /// 通关龙骨荒丘40.台地集结
        /// </summary>
        public const int LGTaskDescription100230 = 1621455139;
        /// <summary>
        /// LG-TaskConfig-Task-64076-Description-1003-3-0
        /// 提升龙骨荒丘探索等级到9级
        /// </summary>
        public const int LGTaskDescription100330 = 1418105731;
        /// <summary>
        /// LG-TaskConfig-Task-64077-Description-1004-3-0
        /// 通关龙骨荒丘45.台地集结
        /// </summary>
        public const int LGTaskDescription100430 = 479301587;
        /// <summary>
        /// LG-TaskConfig-Task-64078-Description-1005-3-0
        /// 提升龙骨荒丘探索等级到10级
        /// </summary>
        public const int LGTaskDescription100530 = 1480077531;
        /// <summary>
        /// LG-TaskConfig-Task-64080-Description-1007-3-0
        /// 通关龙骨荒丘50.台地集结
        /// </summary>
        public const int LGTaskDescription100730 = 741044128;
        /// <summary>
        /// LG-TaskConfig-Task-64281-Description-1008-3-0
        /// 使村庄等级达到暴风之城VI
        /// </summary>
        public const int LGTaskDescription100830 = 62291450;
        /// <summary>
        /// LG-TaskConfig-Task-64081-Description-1009-3-0
        /// 提升龙骨荒丘探索等级到11级
        /// </summary>
        public const int LGTaskDescription100930 = 1962749671;
        /// <summary>
        /// LG-TaskConfig-Task-64082-Description-1010-3-0
        /// 切换地图到风暴尖塔
        /// </summary>
        public const int LGTaskDescription101030 = 1319149594;
        /// <summary>
        /// LG-TaskConfig-Task-64083-Description-1011-3-0
        /// 通关圣印之塔455层
        /// </summary>
        public const int LGTaskDescription101130 = 2140500896;
        /// <summary>
        /// LG-TaskConfig-Task-64084-Description-1012-3-0
        /// 升级旅店到151级
        /// </summary>
        public const int LGTaskDescription101230 = 1170264918;
        /// <summary>
        /// LG-TaskConfig-Task-64085-Description-1013-3-0
        /// 升级医院到151级
        /// </summary>
        public const int LGTaskDescription101330 = 1540982768;
        /// <summary>
        /// LG-TaskConfig-Task-64087-Description-1015-3-0
        /// 通关风暴尖塔5.崖边货栈
        /// </summary>
        public const int LGTaskDescription101530 = 947477400;
        /// <summary>
        /// LG-TaskConfig-Task-64088-Description-1016-3-0
        /// 提升风暴尖塔探索等级到2级
        /// </summary>
        public const int LGTaskDescription101630 = 1777997278;
        /// <summary>
        /// LG-TaskConfig-Task-64089-Description-1017-3-0
        /// 通关风暴尖塔10.崖脚集结
        /// </summary>
        public const int LGTaskDescription101730 = 1401160936;
        /// <summary>
        /// LG-TaskConfig-Task-64090-Description-1018-3-0
        /// 提升风暴尖塔探索等级到3级
        /// </summary>
        public const int LGTaskDescription101830 = 1230489851;
        /// <summary>
        /// LG-TaskConfig-Task-64091-Description-1019-3-0
        /// 通关风暴尖塔15.龙骨梁桥
        /// </summary>
        public const int LGTaskDescription101930 = 1243214725;
        /// <summary>
        /// LG-TaskConfig-Task-64092-Description-1020-3-0
        /// 提升风暴尖塔探索等级到4级
        /// </summary>
        public const int LGTaskDescription102030 = 2013614474;
        /// <summary>
        /// LG-TaskConfig-Task-64094-Description-1022-3-0
        /// 通关风暴尖塔20.村寨集结
        /// </summary>
        public const int LGTaskDescription102230 = 1856754462;
        /// <summary>
        /// LG-TaskConfig-Task-64095-Description-1023-3-0
        /// 提升风暴尖塔探索等级到5级
        /// </summary>
        public const int LGTaskDescription102330 = 1540700864;
        /// <summary>
        /// LG-TaskConfig-Task-64096-Description-1024-3-0
        /// 通关风暴尖塔25.腐骨祭坑
        /// </summary>
        public const int LGTaskDescription102430 = 790681050;
        /// <summary>
        /// LG-TaskConfig-Task-64097-Description-1025-3-0
        /// 提升风暴尖塔探索等级到6级
        /// </summary>
        public const int LGTaskDescription102530 = 892669008;
        /// <summary>
        /// LG-TaskConfig-Task-64098-Description-1026-3-0
        /// 通关风暴尖塔30.龙骨集结
        /// </summary>
        public const int LGTaskDescription102630 = 2136811734;
        /// <summary>
        /// LG-TaskConfig-Task-64099-Description-1027-3-0
        /// 提升风暴尖塔探索等级到7级
        /// </summary>
        public const int LGTaskDescription102730 = 234607608;
        /// <summary>
        /// LG-TaskConfig-Task-64100-Description-1028-3-0
        /// 通关风暴尖塔35.石偶工坊
        /// </summary>
        public const int LGTaskDescription102830 = 1010390722;
        /// <summary>
        /// LG-TaskConfig-Task-64101-Description-1029-3-0
        /// 提升风暴尖塔探索等级到8级
        /// </summary>
        public const int LGTaskDescription102930 = 1184728608;
        /// <summary>
        /// LG-TaskConfig-Task-64102-Description-1030-3-0
        /// 通关风暴尖塔40.台地集结
        /// </summary>
        public const int LGTaskDescription103030 = 385344077;
        /// <summary>
        /// LG-TaskConfig-Task-64103-Description-1031-3-0
        /// 提升风暴尖塔探索等级到9级
        /// </summary>
        public const int LGTaskDescription103130 = 2126115151;
        /// <summary>
        /// LG-TaskConfig-Task-64104-Description-1032-3-0
        /// 通关风暴尖塔45.台地集结
        /// </summary>
        public const int LGTaskDescription103230 = 2120083189;
        /// <summary>
        /// LG-TaskConfig-Task-64105-Description-1033-3-0
        /// 提升风暴尖塔探索等级到10级
        /// </summary>
        public const int LGTaskDescription103330 = 2053573819;
        /// <summary>
        /// LG-TaskConfig-Task-64107-Description-1035-3-0
        /// 通关风暴尖塔50.台地集结
        /// </summary>
        public const int LGTaskDescription103530 = 1552943743;
        /// <summary>
        /// LG-TaskConfig-Task-64282-Description-1036-3-0
        /// 使村庄等级达到暴风之城VII
        /// </summary>
        public const int LGTaskDescription103630 = 1911090024;
        /// <summary>
        /// LG-TaskConfig-Task-64108-Description-1037-3-0
        /// 提升风暴尖塔探索等级到11级
        /// </summary>
        public const int LGTaskDescription103730 = 1928985298;
        /// <summary>
        /// LG-TaskConfig-Task-64109-Description-1038-3-0
        /// 切换地图到熔火裂谷
        /// </summary>
        public const int LGTaskDescription103830 = 313834714;
        /// <summary>
        /// LG-TaskConfig-Task-64110-Description-1039-3-0
        /// 通关圣印之塔470层
        /// </summary>
        public const int LGTaskDescription103930 = 1043825171;
        /// <summary>
        /// LG-TaskConfig-Task-64111-Description-1040-3-0
        /// 升级旅店到161级
        /// </summary>
        public const int LGTaskDescription104030 = 300837890;
        /// <summary>
        /// LG-TaskConfig-Task-64112-Description-1041-3-0
        /// 升级医院到161级
        /// </summary>
        public const int LGTaskDescription104130 = 1821534658;
        /// <summary>
        /// LG-TaskConfig-Task-64114-Description-1043-3-0
        /// 通关熔火裂谷5.崖边货栈
        /// </summary>
        public const int LGTaskDescription104330 = 729192306;
        /// <summary>
        /// LG-TaskConfig-Task-64115-Description-1044-3-0
        /// 提升熔火裂谷探索等级到2级
        /// </summary>
        public const int LGTaskDescription104430 = 69072802;
        /// <summary>
        /// LG-TaskConfig-Task-64116-Description-1045-3-0
        /// 通关熔火裂谷10.崖脚集结
        /// </summary>
        public const int LGTaskDescription104530 = 129908466;
        /// <summary>
        /// LG-TaskConfig-Task-64117-Description-1046-3-0
        /// 提升熔火裂谷探索等级到3级
        /// </summary>
        public const int LGTaskDescription104630 = 1260005346;
        /// <summary>
        /// LG-TaskConfig-Task-64118-Description-1047-3-0
        /// 通关熔火裂谷15.龙骨梁桥
        /// </summary>
        public const int LGTaskDescription104730 = 610147202;
        /// <summary>
        /// LG-TaskConfig-Task-64119-Description-1048-3-0
        /// 提升熔火裂谷探索等级到4级
        /// </summary>
        public const int LGTaskDescription104830 = 48466082;
        /// <summary>
        /// LG-TaskConfig-Task-64121-Description-1050-3-0
        /// 通关熔火裂谷20.村寨集结
        /// </summary>
        public const int LGTaskDescription105030 = 1509682562;
        /// <summary>
        /// LG-TaskConfig-Task-64122-Description-1051-3-0
        /// 提升熔火裂谷探索等级到5级
        /// </summary>
        public const int LGTaskDescription105130 = 993547802;
        /// <summary>
        /// LG-TaskConfig-Task-64123-Description-1052-3-0
        /// 通关熔火裂谷25.腐骨祭坑
        /// </summary>
        public const int LGTaskDescription105230 = 1755990938;
        /// <summary>
        /// LG-TaskConfig-Task-64124-Description-1053-3-0
        /// 提升熔火裂谷探索等级到6级
        /// </summary>
        public const int LGTaskDescription105330 = 1960208994;
        /// <summary>
        /// LG-TaskConfig-Task-64125-Description-1054-3-0
        /// 通关熔火裂谷30.龙骨集结
        /// </summary>
        public const int LGTaskDescription105430 = 1345357250;
        /// <summary>
        /// LG-TaskConfig-Task-64126-Description-1055-3-0
        /// 提升熔火裂谷探索等级到7级
        /// </summary>
        public const int LGTaskDescription105530 = 914122234;
        /// <summary>
        /// LG-TaskConfig-Task-64127-Description-1056-3-0
        /// 通关熔火裂谷35.石偶工坊
        /// </summary>
        public const int LGTaskDescription105630 = 1380574474;
        /// <summary>
        /// LG-TaskConfig-Task-64128-Description-1057-3-0
        /// 提升熔火裂谷探索等级到8级
        /// </summary>
        public const int LGTaskDescription105730 = 661816674;
        /// <summary>
        /// LG-TaskConfig-Task-64129-Description-1058-3-0
        /// 通关熔火裂谷40.台地集结
        /// </summary>
        public const int LGTaskDescription105830 = 1750673170;
        /// <summary>
        /// LG-TaskConfig-Task-64130-Description-1059-3-0
        /// 提升熔火裂谷探索等级到9级
        /// </summary>
        public const int LGTaskDescription105930 = 1994686975;
        /// <summary>
        /// LG-TaskConfig-Task-64131-Description-1060-3-0
        /// 通关熔火裂谷45.台地集结
        /// </summary>
        public const int LGTaskDescription106030 = 1526758706;
        /// <summary>
        /// LG-TaskConfig-Task-64132-Description-1061-3-0
        /// 提升熔火裂谷探索等级到10级
        /// </summary>
        public const int LGTaskDescription106130 = 610081866;
        /// <summary>
        /// LG-TaskConfig-Task-64134-Description-1063-3-0
        /// 通关熔火裂谷50.台地集结
        /// </summary>
        public const int LGTaskDescription106330 = 1237642634;
        /// <summary>
        /// LG-TaskConfig-Task-64283-Description-1064-3-0
        /// 使村庄等级达到暴风之城VIII
        /// </summary>
        public const int LGTaskDescription106430 = 2004297538;
        /// <summary>
        /// LG-TaskConfig-Task-64135-Description-1065-3-0
        /// 提升熔火裂谷探索等级到11级
        /// </summary>
        public const int LGTaskDescription106530 = 1347284549;
        /// <summary>
        /// LG-TaskConfig-Task-64136-Description-1066-3-0
        /// 切换地图到永夜冰原
        /// </summary>
        public const int LGTaskDescription106630 = 66562391;
        /// <summary>
        /// LG-TaskConfig-Task-64137-Description-1067-3-0
        /// 通关圣印之塔490层
        /// </summary>
        public const int LGTaskDescription106730 = 307305653;
        /// <summary>
        /// LG-TaskConfig-Task-64138-Description-1068-3-0
        /// 升级旅店到171级
        /// </summary>
        public const int LGTaskDescription106830 = 803170979;
        /// <summary>
        /// LG-TaskConfig-Task-64139-Description-1069-3-0
        /// 升级医院到171级
        /// </summary>
        public const int LGTaskDescription106930 = 113390101;
        /// <summary>
        /// LG-TaskConfig-Task-64141-Description-1071-3-0
        /// 通关永夜冰原5.崖边货栈
        /// </summary>
        public const int LGTaskDescription107130 = 249130613;
        /// <summary>
        /// LG-TaskConfig-Task-64142-Description-1072-3-0
        /// 提升永夜冰原探索等级到2级
        /// </summary>
        public const int LGTaskDescription107230 = 993963007;
        /// <summary>
        /// LG-TaskConfig-Task-64143-Description-1073-3-0
        /// 通关永夜冰原10.崖脚集结
        /// </summary>
        public const int LGTaskDescription107330 = 1267770957;
        /// <summary>
        /// LG-TaskConfig-Task-64144-Description-1074-3-0
        /// 提升永夜冰原探索等级到3级
        /// </summary>
        public const int LGTaskDescription107430 = 1180320011;
        /// <summary>
        /// LG-TaskConfig-Task-64145-Description-1075-3-0
        /// 通关永夜冰原15.龙骨梁桥
        /// </summary>
        public const int LGTaskDescription107530 = 347256741;
        /// <summary>
        /// LG-TaskConfig-Task-64146-Description-1076-3-0
        /// 提升永夜冰原探索等级到4级
        /// </summary>
        public const int LGTaskDescription107630 = 1413783583;
        /// <summary>
        /// LG-TaskConfig-Task-64148-Description-1078-3-0
        /// 通关永夜冰原20.村寨集结
        /// </summary>
        public const int LGTaskDescription107830 = 1921704851;
        /// <summary>
        /// LG-TaskConfig-Task-64149-Description-1079-3-0
        /// 提升永夜冰原探索等级到5级
        /// </summary>
        public const int LGTaskDescription107930 = 1139468261;
        /// <summary>
        /// LG-TaskConfig-Task-64150-Description-1080-3-0
        /// 通关永夜冰原25.腐骨祭坑
        /// </summary>
        public const int LGTaskDescription108030 = 716431811;
        /// <summary>
        /// LG-TaskConfig-Task-64151-Description-1081-3-0
        /// 提升永夜冰原探索等级到6级
        /// </summary>
        public const int LGTaskDescription108130 = 1342140541;
        /// <summary>
        /// LG-TaskConfig-Task-64152-Description-1082-3-0
        /// 通关永夜冰原30.龙骨集结
        /// </summary>
        public const int LGTaskDescription108230 = 1443926583;
        /// <summary>
        /// LG-TaskConfig-Task-64153-Description-1083-3-0
        /// 提升永夜冰原探索等级到7级
        /// </summary>
        public const int LGTaskDescription108330 = 1256540813;
        /// <summary>
        /// LG-TaskConfig-Task-64154-Description-1084-3-0
        /// 通关永夜冰原35.石偶工坊
        /// </summary>
        public const int LGTaskDescription108430 = 866904171;
        /// <summary>
        /// LG-TaskConfig-Task-64155-Description-1085-3-0
        /// 提升永夜冰原探索等级到8级
        /// </summary>
        public const int LGTaskDescription108530 = 2051299485;
        /// <summary>
        /// LG-TaskConfig-Task-64156-Description-1086-3-0
        /// 通关永夜冰原40.台地集结
        /// </summary>
        public const int LGTaskDescription108630 = 1614623783;
        /// <summary>
        /// LG-TaskConfig-Task-64157-Description-1087-3-0
        /// 提升永夜冰原探索等级到9级
        /// </summary>
        public const int LGTaskDescription108730 = 945664461;
        /// <summary>
        /// LG-TaskConfig-Task-64158-Description-1088-3-0
        /// 通关永夜冰原45.台地集结
        /// </summary>
        public const int LGTaskDescription108830 = 1895989027;
        /// <summary>
        /// LG-TaskConfig-Task-64159-Description-1089-3-0
        /// 提升永夜冰原探索等级到10级
        /// </summary>
        public const int LGTaskDescription108930 = 905787629;
        /// <summary>
        /// LG-TaskConfig-Task-64161-Description-1091-3-0
        /// 通关永夜冰原50.台地集结
        /// </summary>
        public const int LGTaskDescription109130 = 661535805;
        /// <summary>
        /// LG-TaskConfig-Task-64284-Description-1092-3-0
        /// 使村庄等级达到暴风之城IX
        /// </summary>
        public const int LGTaskDescription109230 = 348185824;
        /// <summary>
        /// LG-TaskConfig-Task-64162-Description-1093-3-0
        /// 提升永夜冰原探索等级到11级
        /// </summary>
        public const int LGTaskDescription109330 = 1564284476;
        /// <summary>
        /// LG-TaskConfig-Task-64163-Description-1094-3-0
        /// 切换地图到星陨荒庭
        /// </summary>
        public const int LGTaskDescription109430 = 19340224;
        /// <summary>
        /// LG-TaskConfig-Task-64164-Description-1095-3-0
        /// 通关圣印之塔505层
        /// </summary>
        public const int LGTaskDescription109530 = 167490824;
        /// <summary>
        /// LG-TaskConfig-Task-64165-Description-1096-3-0
        /// 升级旅店到181级
        /// </summary>
        public const int LGTaskDescription109630 = 1896953092;
        /// <summary>
        /// LG-TaskConfig-Task-64166-Description-1097-3-0
        /// 升级医院到181级
        /// </summary>
        public const int LGTaskDescription109730 = 2147107196;
        /// <summary>
        /// LG-TaskConfig-Task-64168-Description-1099-3-0
        /// 通关星陨荒庭5.崖边货栈
        /// </summary>
        public const int LGTaskDescription109930 = 25932848;
        /// <summary>
        /// LG-TaskConfig-Task-64169-Description-1100-3-0
        /// 提升星陨荒庭探索等级到2级
        /// </summary>
        public const int LGTaskDescription110030 = 1801790992;
        /// <summary>
        /// LG-TaskConfig-Task-64170-Description-1101-3-0
        /// 通关星陨荒庭10.崖脚集结
        /// </summary>
        public const int LGTaskDescription110130 = 209213077;
        /// <summary>
        /// LG-TaskConfig-Task-64171-Description-1102-3-0
        /// 提升星陨荒庭探索等级到3级
        /// </summary>
        public const int LGTaskDescription110230 = 1419016309;
        /// <summary>
        /// LG-TaskConfig-Task-64172-Description-1103-3-0
        /// 通关星陨荒庭15.龙骨梁桥
        /// </summary>
        public const int LGTaskDescription110330 = 1187121793;
        /// <summary>
        /// LG-TaskConfig-Task-64173-Description-1104-3-0
        /// 提升星陨荒庭探索等级到4级
        /// </summary>
        public const int LGTaskDescription110430 = 817544937;
        /// <summary>
        /// LG-TaskConfig-Task-64175-Description-1106-3-0
        /// 通关星陨荒庭20.村寨集结
        /// </summary>
        public const int LGTaskDescription110630 = 201867109;
        /// <summary>
        /// LG-TaskConfig-Task-64176-Description-1107-3-0
        /// 提升星陨荒庭探索等级到5级
        /// </summary>
        public const int LGTaskDescription110730 = 552903769;
        /// <summary>
        /// LG-TaskConfig-Task-64177-Description-1108-3-0
        /// 通关星陨荒庭25.腐骨祭坑
        /// </summary>
        public const int LGTaskDescription110830 = 822638705;
        /// <summary>
        /// LG-TaskConfig-Task-64178-Description-1109-3-0
        /// 提升星陨荒庭探索等级到6级
        /// </summary>
        public const int LGTaskDescription110930 = 1917198741;
        /// <summary>
        /// LG-TaskConfig-Task-64179-Description-1110-3-0
        /// 通关星陨荒庭30.龙骨集结
        /// </summary>
        public const int LGTaskDescription111030 = 338390678;
        /// <summary>
        /// LG-TaskConfig-Task-64180-Description-1111-3-0
        /// 提升星陨荒庭探索等级到7级
        /// </summary>
        public const int LGTaskDescription111130 = 651987281;
        /// <summary>
        /// LG-TaskConfig-Task-64181-Description-1112-3-0
        /// 通关星陨荒庭35.石偶工坊
        /// </summary>
        public const int LGTaskDescription111230 = 402822297;
        /// <summary>
        /// LG-TaskConfig-Task-64182-Description-1113-3-0
        /// 提升星陨荒庭探索等级到8级
        /// </summary>
        public const int LGTaskDescription111330 = 1461653541;
        /// <summary>
        /// LG-TaskConfig-Task-64183-Description-1114-3-0
        /// 通关星陨荒庭40.台地集结
        /// </summary>
        public const int LGTaskDescription111430 = 318516445;
        /// <summary>
        /// LG-TaskConfig-Task-64184-Description-1115-3-0
        /// 提升星陨荒庭探索等级到9级
        /// </summary>
        public const int LGTaskDescription111530 = 1344472201;
        /// <summary>
        /// LG-TaskConfig-Task-64185-Description-1116-3-0
        /// 通关星陨荒庭45.台地集结
        /// </summary>
        public const int LGTaskDescription111630 = 1111786241;
        /// <summary>
        /// LG-TaskConfig-Task-64186-Description-1117-3-0
        /// 提升星陨荒庭探索等级到10级
        /// </summary>
        public const int LGTaskDescription111730 = 2008296565;
        /// <summary>
        /// LG-TaskConfig-Task-64188-Description-1119-3-0
        /// 通关星陨荒庭50.台地集结
        /// </summary>
        public const int LGTaskDescription111930 = 1398200577;
        /// <summary>
        /// LG-TaskConfig-Task-64285-Description-1120-3-0
        /// 使村庄等级达到暴风之城X
        /// </summary>
        public const int LGTaskDescription112030 = 74814887;
        /// <summary>
        /// LG-TaskConfig-Task-64189-Description-1121-3-0
        /// 提升星陨荒庭探索等级到11级
        /// </summary>
        public const int LGTaskDescription112130 = 199222383;
        /// <summary>
        /// LG-TaskConfig-Task-64190-Description-1122-3-0
        /// 切换地图到世界之门
        /// </summary>
        public const int LGTaskDescription112230 = 238560348;
        /// <summary>
        /// LG-TaskConfig-Task-64191-Description-1123-3-0
        /// 通关圣印之塔525层
        /// </summary>
        public const int LGTaskDescription112330 = 921431338;
        /// <summary>
        /// LG-TaskConfig-Task-64192-Description-1124-3-0
        /// 升级旅店到191级
        /// </summary>
        public const int LGTaskDescription112430 = 791682524;
        /// <summary>
        /// LG-TaskConfig-Task-64193-Description-1125-3-0
        /// 升级医院到191级
        /// </summary>
        public const int LGTaskDescription112530 = 455817990;
        /// <summary>
        /// LG-TaskConfig-Task-64195-Description-1127-3-0
        /// 通关世界之门5.崖边货栈
        /// </summary>
        public const int LGTaskDescription112730 = 1410825298;
        /// <summary>
        /// LG-TaskConfig-Task-64196-Description-1128-3-0
        /// 提升世界之门探索等级到2级
        /// </summary>
        public const int LGTaskDescription112830 = 399030612;
        /// <summary>
        /// LG-TaskConfig-Task-64197-Description-1129-3-0
        /// 通关世界之门10.崖脚集结
        /// </summary>
        public const int LGTaskDescription112930 = 116698582;
        /// <summary>
        /// LG-TaskConfig-Task-64198-Description-1130-3-0
        /// 提升世界之门探索等级到3级
        /// </summary>
        public const int LGTaskDescription113030 = 2030717307;
        /// <summary>
        /// LG-TaskConfig-Task-64199-Description-1131-3-0
        /// 通关世界之门15.龙骨梁桥
        /// </summary>
        public const int LGTaskDescription113130 = 423121825;
        /// <summary>
        /// LG-TaskConfig-Task-64200-Description-1132-3-0
        /// 提升世界之门探索等级到4级
        /// </summary>
        public const int LGTaskDescription113230 = 1952992701;
        /// <summary>
        /// LG-TaskConfig-Task-64202-Description-1134-3-0
        /// 通关世界之门20.村寨集结
        /// </summary>
        public const int LGTaskDescription113430 = 18067041;
        /// <summary>
        /// LG-TaskConfig-Task-64203-Description-1135-3-0
        /// 提升世界之门探索等级到5级
        /// </summary>
        public const int LGTaskDescription113530 = 477297695;
        /// <summary>
        /// LG-TaskConfig-Task-64204-Description-1136-3-0
        /// 通关世界之门25.腐骨祭坑
        /// </summary>
        public const int LGTaskDescription113630 = 357736781;
        /// <summary>
        /// LG-TaskConfig-Task-64205-Description-1137-3-0
        /// 提升世界之门探索等级到6级
        /// </summary>
        public const int LGTaskDescription113730 = 281855175;
        /// <summary>
        /// LG-TaskConfig-Task-64206-Description-1138-3-0
        /// 通关世界之门30.龙骨集结
        /// </summary>
        public const int LGTaskDescription113830 = 2015167593;
        /// <summary>
        /// LG-TaskConfig-Task-64207-Description-1139-3-0
        /// 提升世界之门探索等级到7级
        /// </summary>
        public const int LGTaskDescription113930 = 1016472959;
        /// <summary>
        /// LG-TaskConfig-Task-64208-Description-1140-3-0
        /// 通关世界之门35.石偶工坊
        /// </summary>
        public const int LGTaskDescription114030 = 1192027652;
        /// <summary>
        /// LG-TaskConfig-Task-64209-Description-1141-3-0
        /// 提升世界之门探索等级到8级
        /// </summary>
        public const int LGTaskDescription114130 = 49474198;
        /// <summary>
        /// LG-TaskConfig-Task-64210-Description-1142-3-0
        /// 通关世界之门40.台地集结
        /// </summary>
        public const int LGTaskDescription114230 = 698519749;
        /// <summary>
        /// LG-TaskConfig-Task-64211-Description-1143-3-0
        /// 提升世界之门探索等级到9级
        /// </summary>
        public const int LGTaskDescription114330 = 85994999;
        /// <summary>
        /// LG-TaskConfig-Task-64212-Description-1144-3-0
        /// 通关世界之门45.台地集结
        /// </summary>
        public const int LGTaskDescription114430 = 310907361;
        /// <summary>
        /// LG-TaskConfig-Task-64213-Description-1145-3-0
        /// 提升世界之门探索等级到10级
        /// </summary>
        public const int LGTaskDescription114530 = 797815415;
        /// <summary>
        /// LG-TaskConfig-Task-64215-Description-1147-3-0
        /// 通关世界之门50.台地集结
        /// </summary>
        public const int LGTaskDescription114730 = 6565863;
        /// <summary>
        /// LG-TaskConfig-Task-64216-Description-1148-3-0
        /// 提升世界之门探索等级到11级
        /// </summary>
        public const int LGTaskDescription114830 = 631548233;
        /// <summary>
        /// LG-TaskConfig-Task-64217-Description-1149-3-0
        /// 通关圣印之塔565层
        /// </summary>
        public const int LGTaskDescription114930 = 439855879;
        /// <summary>
        /// LG-TaskConfig-Task-64261-Description-1150-3-0
        /// 升级旅店到200级
        /// </summary>
        public const int LGTaskDescription115030 = 2049733614;
        /// <summary>
        /// LG-TaskConfig-Task-64262-Description-1151-3-0
        /// 升级医院到200级
        /// </summary>
        public const int LGTaskDescription115130 = 1479800206;
        /// <summary>
        /// LG-TaskConfig-Task-64221-Description-1153-3-0
        /// 在世界之门集结任意副本3次
        /// </summary>
        public const int LGTaskDescription115330 = 1520208103;
        /// <summary>
        /// LG-TaskConfig-Task-64222-Description-1154-3-0
        /// 在领地采集3次资源
        /// </summary>
        public const int LGTaskDescription115430 = 115630817;
        /// <summary>
        /// LG-TaskConfig-Task-64223-Description-1155-3-0
        /// 领地抢夺3次资源
        /// </summary>
        public const int LGTaskDescription115530 = 2048827071;
        /// <summary>
        /// LG-TaskConfig-Task-64224-Description-1156-3-0
        /// 助威他人获胜3次
        /// </summary>
        public const int LGTaskDescription115630 = 1178149653;
        /// <summary>
        /// LG-TaskConfig-Task-64225-Description-1157-3-0
        /// 招募英雄3次
        /// </summary>
        public const int LGTaskDescription115730 = 1763866607;
        /// <summary>
        /// LG-TaskConfig-Task-64226-Description-1158-3-0
        /// 参与竞技场3次
        /// </summary>
        public const int LGTaskDescription115830 = 616395937;
        /// <summary>
        /// LG-TaskConfig-Task-70001-Name-1160-2-0
        /// 副本
        /// </summary>
        public const int LGTaskName116020 = 1718044560;
        /// <summary>
        /// LG-TaskConfig-Task-70001-Description-1160-3-0
        /// {0}个章节任务后解锁
        /// </summary>
        public const int LGTaskDescription116030 = 579809684;
        /// <summary>
        /// LG-TaskConfig-Task-70006-Name-1165-2-0
        /// 邮件
        /// </summary>
        public const int LGTaskName116520 = 796849906;
        /// <summary>
        /// LG-TaskConfig-Task-70009-Name-1168-2-0
        /// 府邸
        /// </summary>
        public const int LGTaskName116820 = 201102256;
        /// <summary>
        /// LG-TaskConfig-Task-70010-Name-1169-2-0
        /// 领主圣印
        /// </summary>
        public const int LGTaskName116920 = 729855309;
        /// <summary>
        /// LG-TaskConfig-Task-70011-Name-1170-2-0
        /// 符文之塔
        /// </summary>
        public const int LGTaskName117020 = 1453882212;
        /// <summary>
        /// LG-TaskConfig-Task-70013-Name-1172-2-0
        /// 排行榜
        /// </summary>
        public const int LGTaskName117220 = 7622864;
        /// <summary>
        /// LG-TaskConfig-Task-70014-Name-1173-2-0
        /// 公会
        /// </summary>
        public const int LGTaskName117320 = 259109662;
        /// <summary>
        /// LG-TaskConfig-Task-70015-Name-1174-2-0
        /// 夺宝
        /// </summary>
        public const int LGTaskName117420 = 12814172;
        /// <summary>
        /// LG-TaskConfig-Task-70016-Name-1175-2-0
        /// 藏品
        /// </summary>
        public const int LGTaskName117520 = 934228566;
        /// <summary>
        /// LG-TaskConfig-Task-80002-Name-1177-2-0
        /// 副本集结1次
        /// </summary>
        public const int LGTaskName117720 = 381331684;
        /// <summary>
        /// LG-TaskConfig-Task-80003-Name-1178-2-0
        /// 进行1次圣印之塔挑战
        /// </summary>
        public const int LGTaskName117820 = 1908186910;
        /// <summary>
        /// LG-TaskConfig-Task-80004-Name-1179-2-0
        /// 进行1次竞技场挑战
        /// </summary>
        public const int LGTaskName117920 = 898319536;
        /// <summary>
        /// LG-TaskConfig-Task-80005-Name-1180-2-0
        /// 招募1次英雄
        /// </summary>
        public const int LGTaskName118020 = 2004513531;
        /// <summary>
        /// LG-TaskConfig-Task-80006-Name-1181-2-0
        /// 领取1次商店金币
        /// </summary>
        public const int LGTaskName118120 = 2029597041;
        /// <summary>
        /// LG-TaskConfig-Task-80007-Name-1182-2-0
        /// 领地采集1次资源
        /// </summary>
        public const int LGTaskName118220 = 1143725371;
        /// <summary>
        /// LG-TaskConfig-Task-80009-Name-1184-2-0
        /// 秘境扫荡1次
        /// </summary>
        public const int LGTaskName118420 = 954806467;
        /// <summary>
        /// LG-TaskConfig-Task-80010-Name-1185-2-0
        /// 藏品抽取1次
        /// </summary>
        public const int LGTaskName118520 = 705262626;
        /// <summary>
        /// LG-TaskConfig-Task-80011-Name-1186-2-0
        /// 助威他人获胜1次
        /// </summary>
        public const int LGTaskName118620 = 1516515564;
        /// <summary>
        /// LG-TaskConfig-Task-90001-Description-1187-3-0
        /// 登陆1天
        /// </summary>
        public const int LGTaskDescription118730 = 753915621;
        /// <summary>
        /// LG-TaskConfig-Task-90002-Description-1188-3-0
        /// 登陆2天
        /// </summary>
        public const int LGTaskDescription118830 = 1680968959;
        /// <summary>
        /// LG-TaskConfig-Task-90003-Description-1189-3-0
        /// 登陆3天
        /// </summary>
        public const int LGTaskDescription118930 = 2079490565;
        /// <summary>
        /// LG-TaskConfig-Task-90004-Description-1190-3-0
        /// 登陆4天
        /// </summary>
        public const int LGTaskDescription119030 = 442314424;
        /// <summary>
        /// LG-TaskConfig-Task-90005-Description-1191-3-0
        /// 登陆5天
        /// </summary>
        public const int LGTaskDescription119130 = 356129018;
        /// <summary>
        /// LG-TaskConfig-Task-90006-Description-1192-3-0
        /// 圣印之塔20关通关
        /// </summary>
        public const int LGTaskDescription119230 = 1453315652;
        /// <summary>
        /// LG-TaskConfig-Task-90007-Description-1193-3-0
        /// 圣印之塔40关通关
        /// </summary>
        public const int LGTaskDescription119330 = 485198802;
        /// <summary>
        /// LG-TaskConfig-Task-90008-Description-1194-3-0
        /// 圣印之塔60关通关
        /// </summary>
        public const int LGTaskDescription119430 = 983833696;
        /// <summary>
        /// LG-TaskConfig-Task-90009-Description-1195-3-0
        /// 圣印之塔80关通关
        /// </summary>
        public const int LGTaskDescription119530 = 1133437962;
        /// <summary>
        /// LG-TaskConfig-Task-90010-Description-1196-3-0
        /// 圣印之塔100关通关
        /// </summary>
        public const int LGTaskDescription119630 = 1785660957;
        /// <summary>
        /// LG-TaskConfig-Task-90011-Description-1197-3-0
        /// 圣印之塔120关通关
        /// </summary>
        public const int LGTaskDescription119730 = 1703473231;
        /// <summary>
        /// LG-TaskConfig-Task-90012-Description-1198-3-0
        /// 圣印之塔140关通关
        /// </summary>
        public const int LGTaskDescription119830 = 1519979121;
        /// <summary>
        /// LG-TaskConfig-Task-90013-Description-1199-3-0
        /// 圣印之塔160关通关
        /// </summary>
        public const int LGTaskDescription119930 = 1860635727;
        /// <summary>
        /// LG-TaskConfig-Task-90014-Description-1200-3-0
        /// 圣印之塔180关通关
        /// </summary>
        public const int LGTaskDescription120030 = 63644075;
        /// <summary>
        /// LG-TaskConfig-Task-90015-Description-1201-3-0
        /// 圣印之塔200关通关
        /// </summary>
        public const int LGTaskDescription120130 = 1196760657;
        /// <summary>
        /// LG-TaskConfig-Task-90016-Description-1202-3-0
        /// 圣印之塔250关通关
        /// </summary>
        public const int LGTaskDescription120230 = 1718160903;
        /// <summary>
        /// LG-TaskConfig-Task-90017-Description-1203-3-0
        /// 圣印之塔300关通关
        /// </summary>
        public const int LGTaskDescription120330 = 1619410193;
        /// <summary>
        /// LG-TaskConfig-Task-90018-Description-1204-3-0
        /// 采集10次领地资源
        /// </summary>
        public const int LGTaskDescription120430 = 411833731;
        /// <summary>
        /// LG-TaskConfig-Task-90019-Description-1205-3-0
        /// 采集20次领地资源
        /// </summary>
        public const int LGTaskDescription120530 = 1234277401;
        /// <summary>
        /// LG-TaskConfig-Task-90020-Description-1206-3-0
        /// 采集30次领地资源
        /// </summary>
        public const int LGTaskDescription120630 = 1399027228;
        /// <summary>
        /// LG-TaskConfig-Task-90021-Description-1207-3-0
        /// 采集40次领地资源
        /// </summary>
        public const int LGTaskDescription120730 = 1857164386;
        /// <summary>
        /// LG-TaskConfig-Task-90022-Description-1208-3-0
        /// 采集50次领地资源
        /// </summary>
        public const int LGTaskDescription120830 = 815495880;
        /// <summary>
        /// LG-TaskConfig-Task-90023-Description-1209-3-0
        /// 采集60次领地资源
        /// </summary>
        public const int LGTaskDescription120930 = 497754986;
        /// <summary>
        /// LG-TaskConfig-Task-90024-Description-1210-3-0
        /// 采集70次领地资源
        /// </summary>
        public const int LGTaskDescription121030 = 1201333283;
        /// <summary>
        /// LG-TaskConfig-Task-90025-Description-1211-3-0
        /// 采集80次领地资源
        /// </summary>
        public const int LGTaskDescription121130 = 599124081;
        /// <summary>
        /// LG-TaskConfig-Task-90026-Description-1212-3-0
        /// 所有圣印达到5级以上
        /// </summary>
        public const int LGTaskDescription121230 = 591052655;
        /// <summary>
        /// LG-TaskConfig-Task-90027-Description-1213-3-0
        /// 所有圣印达到10级以上
        /// </summary>
        public const int LGTaskDescription121330 = 1248248433;
        /// <summary>
        /// LG-TaskConfig-Task-90028-Description-1214-3-0
        /// 所有圣印达到15级以上
        /// </summary>
        public const int LGTaskDescription121430 = 247656995;
        /// <summary>
        /// LG-TaskConfig-Task-90029-Description-1215-3-0
        /// 所有圣印达到20级以上
        /// </summary>
        public const int LGTaskDescription121530 = 387185729;
        /// <summary>
        /// LG-TaskConfig-Task-90030-Description-1216-3-0
        /// 所有圣印达到25级以上
        /// </summary>
        public const int LGTaskDescription121630 = 1598688346;
        /// <summary>
        /// LG-TaskConfig-Task-90031-Description-1217-3-0
        /// 所有圣印达到30级以上
        /// </summary>
        public const int LGTaskDescription121730 = 1534137600;
        /// <summary>
        /// LG-TaskConfig-Task-90032-Description-1218-3-0
        /// 领地等级达到2级
        /// </summary>
        public const int LGTaskDescription121830 = 330718550;
        /// <summary>
        /// LG-TaskConfig-Task-90033-Description-1219-3-0
        /// 领地等级达到3级
        /// </summary>
        public const int LGTaskDescription121930 = 1239701208;
        /// <summary>
        /// LG-TaskConfig-Task-90034-Description-1220-3-0
        /// 领地等级达到4级
        /// </summary>
        public const int LGTaskDescription122030 = 1778105819;
        /// <summary>
        /// LG-TaskConfig-Task-90035-Description-1221-3-0
        /// 领地等级达到5级
        /// </summary>
        public const int LGTaskDescription122130 = 1816424977;
        /// <summary>
        /// LG-TaskConfig-Task-90036-Description-1222-3-0
        /// 竞技场挑战5次
        /// </summary>
        public const int LGTaskDescription122230 = 710383943;
        /// <summary>
        /// LG-TaskConfig-Task-90037-Description-1223-3-0
        /// 竞技场挑战10次
        /// </summary>
        public const int LGTaskDescription122330 = 2139767265;
        /// <summary>
        /// LG-TaskConfig-Task-90038-Description-1224-3-0
        /// 竞技场挑战15次
        /// </summary>
        public const int LGTaskDescription122430 = 399804275;
        /// <summary>
        /// LG-TaskConfig-Task-90039-Description-1225-3-0
        /// 竞技场挑战20次
        /// </summary>
        public const int LGTaskDescription122530 = 1168848233;
        /// <summary>
        /// LG-TaskConfig-Task-90040-Description-1226-3-0
        /// 竞技场挑战25次
        /// </summary>
        public const int LGTaskDescription122630 = 1590212740;
        /// <summary>
        /// LG-TaskConfig-Task-90041-Description-1227-3-0
        /// 拥有1个3级以上的藏品
        /// </summary>
        public const int LGTaskDescription122730 = 1110958138;
        /// <summary>
        /// LG-TaskConfig-Task-90042-Description-1228-3-0
        /// 拥有3个3级以上的藏品
        /// </summary>
        public const int LGTaskDescription122830 = 1156020336;
        /// <summary>
        /// LG-TaskConfig-Task-90043-Description-1229-3-0
        /// 拥有5个3级以上的藏品
        /// </summary>
        public const int LGTaskDescription122930 = 533065762;
        /// <summary>
        /// LG-TaskConfig-Task-90044-Description-1230-3-0
        /// 拥有1个5级以上的藏品
        /// </summary>
        public const int LGTaskDescription123030 = 29347627;
        /// <summary>
        /// LG-TaskConfig-Task-90045-Description-1231-3-0
        /// 拥有3个5级以上的藏品
        /// </summary>
        public const int LGTaskDescription123130 = 2146851481;
        /// <summary>
        /// LG-TaskConfig-Task-90046-Description-1232-3-0
        /// 拥有3个蓝色品质藏品
        /// </summary>
        public const int LGTaskDescription123230 = 1651694183;
        /// <summary>
        /// LG-TaskConfig-Task-90047-Description-1233-3-0
        /// 拥有5个蓝色品质藏品
        /// </summary>
        public const int LGTaskDescription123330 = 584203145;
        /// <summary>
        /// LG-TaskConfig-Task-90048-Description-1234-3-0
        /// 拥有1个紫色品质藏品
        /// </summary>
        public const int LGTaskDescription123430 = 1543070539;
        /// <summary>
        /// LG-TaskConfig-Task-90049-Description-1235-3-0
        /// 拥有3个紫色品质藏品
        /// </summary>
        public const int LGTaskDescription123530 = 530459801;
        /// <summary>
        /// LG-TaskConfig-Task-90050-Description-1236-3-0
        /// 装配5个2阶绿色品质以上圣印
        /// </summary>
        public const int LGTaskDescription123630 = 1080694030;
        /// <summary>
        /// LG-TaskConfig-Task-90051-Description-1237-3-0
        /// 装配5个2阶蓝色品质以上圣印
        /// </summary>
        public const int LGTaskDescription123730 = 1867436980;
        /// <summary>
        /// LG-TaskConfig-Task-90052-Description-1238-3-0
        /// 装配5个3阶蓝色品质以上圣印
        /// </summary>
        public const int LGTaskDescription123830 = 991162658;
        /// <summary>
        /// LG-TaskConfig-Task-90053-Description-1239-3-0
        /// 装配3个4阶紫色品质以上圣印
        /// </summary>
        public const int LGTaskDescription123930 = 1407781092;
        /// <summary>
        /// LG-TaskConfig-Task-90054-Description-1240-3-0
        /// 装配5个4阶紫色品质以上圣印
        /// </summary>
        public const int LGTaskDescription124030 = 948108819;
        /// <summary>
        /// LG-TaskConfig-Task-90056-Description-1241-3-0
        /// 领地抢夺10次资源
        /// </summary>
        public const int LGTaskDescription124130 = 1543887922;
        /// <summary>
        /// LG-TaskConfig-Task-90057-Description-1242-3-0
        /// 领地抢夺20次资源
        /// </summary>
        public const int LGTaskDescription124230 = 488603694;
        /// <summary>
        /// LG-TaskConfig-Task-90058-Description-1243-3-0
        /// 领地抢夺30次资源
        /// </summary>
        public const int LGTaskDescription124330 = 1928303546;
        /// <summary>
        /// LG-TaskConfig-Task-90059-Description-1244-3-0
        /// 领地抢夺40次资源
        /// </summary>
        public const int LGTaskDescription124430 = 335136854;
        /// <summary>
        /// LG-TaskConfig-Task-90060-Description-1245-3-0
        /// 英雄招募40次
        /// </summary>
        public const int LGTaskDescription124530 = 1276667517;
        /// <summary>
        /// LG-TaskConfig-Task-90061-Description-1246-3-0
        /// 英雄招募60次
        /// </summary>
        public const int LGTaskDescription124630 = 56459221;
        /// <summary>
        /// LG-TaskConfig-Task-90062-Description-1247-3-0
        /// 英雄招募80次
        /// </summary>
        public const int LGTaskDescription124730 = 2142638301;
        /// <summary>
        /// LG-TaskConfig-Task-90063-Description-1248-3-0
        /// 英雄招募100次
        /// </summary>
        public const int LGTaskDescription124830 = 1776939789;
        /// <summary>
        /// LG-TaskConfig-Task-90064-Description-1249-3-0
        /// 英雄招募150次
        /// </summary>
        public const int LGTaskDescription124930 = 1187348613;
        /// <summary>
        /// LG-TaskConfig-Task-90065-Description-1250-3-0
        /// 英雄升星5次
        /// </summary>
        public const int LGTaskDescription125030 = 1025043102;
        /// <summary>
        /// LG-TaskConfig-Task-90066-Description-1251-3-0
        /// 英雄升星10次
        /// </summary>
        public const int LGTaskDescription125130 = 22157050;
        /// <summary>
        /// LG-TaskConfig-Task-90067-Description-1252-3-0
        /// 英雄升星15次
        /// </summary>
        public const int LGTaskDescription125230 = 348650574;
        /// <summary>
        /// LG-TaskConfig-Task-90068-Description-1253-3-0
        /// 英雄升星20次
        /// </summary>
        public const int LGTaskDescription125330 = 471858442;
        /// <summary>
        /// LG-TaskConfig-Task-90069-Description-1254-3-0
        /// 英雄升星25次
        /// </summary>
        public const int LGTaskDescription125430 = 1645437102;
        /// <summary>
        /// LG-TaskConfig-Task-90070-Description-1255-3-0
        /// 10名英雄拥有40级绿色武器
        /// </summary>
        public const int LGTaskDescription125530 = 819286495;
        /// <summary>
        /// LG-TaskConfig-Task-90071-Description-1256-3-0
        /// 10名英雄拥有40级蓝色武器
        /// </summary>
        public const int LGTaskDescription125630 = 1559848051;
        /// <summary>
        /// LG-TaskConfig-Task-90072-Description-1257-3-0
        /// 10名英雄拥有50级蓝色武器
        /// </summary>
        public const int LGTaskDescription125730 = 362163951;
        /// <summary>
        /// LG-TaskConfig-Task-90073-Description-1258-3-0
        /// 15名英雄拥有50级蓝色武器
        /// </summary>
        public const int LGTaskDescription125830 = 1794283531;
        /// <summary>
        /// LG-TaskConfig-Task-90074-Description-1259-3-0
        /// 10名英雄拥有50级紫色武器
        /// </summary>
        public const int LGTaskDescription125930 = 818082783;
        /// <summary>
        /// LG-TaskConfig-Task-90075-Description-1260-3-0
        /// 15名英雄拥有50级紫色武器
        /// </summary>
        public const int LGTaskDescription126030 = 2142560174;
        /// <summary>
        /// LG-TaskConfig-Task-90076-Description-1261-3-0
        /// 副本集结40次
        /// </summary>
        public const int LGTaskDescription126130 = 1480788098;
        /// <summary>
        /// LG-TaskConfig-Task-90077-Description-1262-3-0
        /// 副本集结80次
        /// </summary>
        public const int LGTaskDescription126230 = 297741310;
        /// <summary>
        /// LG-TaskConfig-Task-90078-Description-1263-3-0
        /// 副本集结100次
        /// </summary>
        public const int LGTaskDescription126330 = 832664122;
        /// <summary>
        /// LG-TaskConfig-Task-90079-Description-1264-3-0
        /// 副本集结120次
        /// </summary>
        public const int LGTaskDescription126430 = 1512282662;
        /// <summary>
        /// LG-TaskConfig-Task-90080-Description-1265-3-0
        /// 副本集结150次
        /// </summary>
        public const int LGTaskDescription126530 = 787922261;
        /// <summary>
        /// LG-TaskConfig-Task-90081-Description-1266-3-0
        /// 任意佣兵等级达到5级
        /// </summary>
        public const int LGTaskDescription126630 = 318006125;
        /// <summary>
        /// LG-TaskConfig-Task-90082-Description-1267-3-0
        /// 任意佣兵等级达到10级
        /// </summary>
        public const int LGTaskDescription126730 = 2137205285;
        /// <summary>
        /// LG-TaskConfig-Task-90083-Description-1268-3-0
        /// 任意佣兵等级达到15级
        /// </summary>
        public const int LGTaskDescription126830 = 596802021;
        /// <summary>
        /// LG-TaskConfig-Task-90084-Description-1269-3-0
        /// 任意佣兵等级达到20级
        /// </summary>
        public const int LGTaskDescription126930 = 716061517;
        /// <summary>
        /// LG-TaskConfig-Task-90085-Description-1270-3-0
        /// 任意佣兵等级达到25级
        /// </summary>
        public const int LGTaskDescription127030 = 1949895270;
        /// <summary>
        /// LG-TaskConfig-Task-90086-Description-1271-3-0
        /// 任意佣兵等级达到30级
        /// </summary>
        public const int LGTaskDescription127130 = 809436898;
        /// <summary>
        /// LG-TaskConfig-Task-90106-Description-1277-3-0
        /// 符文塔10关通关
        /// </summary>
        public const int LGTaskDescription127730 = 400572053;
        /// <summary>
        /// LG-TaskConfig-Task-90107-Description-1278-3-0
        /// 符文塔15关通关
        /// </summary>
        public const int LGTaskDescription127830 = 1889673565;
        /// <summary>
        /// LG-TaskConfig-Task-90108-Description-1279-3-0
        /// 符文塔20关通关
        /// </summary>
        public const int LGTaskDescription127930 = 13106061;
        /// <summary>
        /// LG-TaskConfig-Task-90109-Description-1280-3-0
        /// 符文塔25关通关
        /// </summary>
        public const int LGTaskDescription128030 = 531657148;
        /// <summary>
        /// LG-TaskConfig-Task-90110-Description-1281-3-0
        /// 符文塔30关通关
        /// </summary>
        public const int LGTaskDescription128130 = 1361694257;
        /// <summary>
        /// LG-TaskConfig-Task-90111-Description-1282-3-0
        /// 符文塔40关通关
        /// </summary>
        public const int LGTaskDescription128230 = 1951906113;
        /// <summary>
        /// LG-TaskConfig-Task-90112-Description-1283-3-0
        /// 符文塔50关通关
        /// </summary>
        public const int LGTaskDescription128330 = 1380578497;
        /// <summary>
        /// LG-TaskConfig-Task-90113-Description-1284-3-0
        /// 符文塔60关通关
        /// </summary>
        public const int LGTaskDescription128430 = 2097273985;
        /// <summary>
        /// LG-TaskConfig-Task-90114-Description-1285-3-0
        /// 符文塔70关通关
        /// </summary>
        public const int LGTaskDescription128530 = 468652657;
        /// <summary>
        /// LG-TaskConfig-Task-90115-Description-1286-3-0
        /// 符文塔80关通关
        /// </summary>
        public const int LGTaskDescription128630 = 842772257;
        /// <summary>
        /// LG-TaskConfig-Task-90116-Description-1287-3-0
        /// 符文塔90关通关
        /// </summary>
        public const int LGTaskDescription128730 = 1977772577;
        /// <summary>
        /// LG-TaskConfig-Task-90117-Description-1288-3-0
        /// 符文塔100关通关
        /// </summary>
        public const int LGTaskDescription128830 = 1064396993;
        /// <summary>
        /// LG-TaskConfig-Task-90205-Description-1301-3-0
        /// 所有圣印达到50级以上
        /// </summary>
        public const int LGTaskDescription130130 = 65147011;
        /// <summary>
        /// LG-TaskConfig-Task-90206-Description-1302-3-0
        /// 所有圣印达到100级以上
        /// </summary>
        public const int LGTaskDescription130230 = 718758745;
        /// <summary>
        /// LG-TaskConfig-Task-90207-Description-1303-3-0
        /// 公会夺宝5次
        /// </summary>
        public const int LGTaskDescription130330 = 664065215;
        /// <summary>
        /// LG-TaskConfig-Task-90208-Description-1304-3-0
        /// 公会夺宝10次
        /// </summary>
        public const int LGTaskDescription130430 = 1487528257;
        /// <summary>
        /// LG-TaskConfig-Task-90209-Description-1305-3-0
        /// 公会夺宝15次
        /// </summary>
        public const int LGTaskDescription130530 = 1953399579;
        /// <summary>
        /// LG-TaskConfig-Task-90210-Description-1306-3-0
        /// 公会夺宝20次
        /// </summary>
        public const int LGTaskDescription130630 = 1810965560;
        /// <summary>
        /// LG-TaskConfig-Task-90310-Description-1321-3-0
        /// 拥有1个橙色品质藏品
        /// </summary>
        public const int LGTaskDescription132130 = 853966734;
        /// <summary>
        /// LG-TaskConfig-Task-90316-Description-1327-3-0
        /// 装配5个5阶紫色品质以上圣印
        /// </summary>
        public const int LGTaskDescription132730 = 2100776734;
        /// <summary>
        /// LG-TaskConfig-Task-90401-Description-1328-3-0
        /// 祝福升满1阶
        /// </summary>
        public const int LGTaskDescription132830 = 690413804;
        /// <summary>
        /// LG-TaskConfig-Task-90402-Description-1329-3-0
        /// 祝福升满2阶
        /// </summary>
        public const int LGTaskDescription132930 = 932680692;
        /// <summary>
        /// LG-TaskConfig-Task-90403-Description-1330-3-0
        /// 祝福升满3阶
        /// </summary>
        public const int LGTaskDescription133030 = 1622271695;
        /// <summary>
        /// LG-TaskConfig-Task-90404-Description-1331-3-0
        /// 祝福升满4阶
        /// </summary>
        public const int LGTaskDescription133130 = 1121432611;
        /// <summary>
        /// LG-TaskConfig-Task-90409-Description-1336-3-0
        /// 英雄招募200次
        /// </summary>
        public const int LGTaskDescription133630 = 1844403955;
        /// <summary>
        /// LG-TaskConfig-Task-90512-Description-1353-3-0
        /// 通关西部荒野12关
        /// </summary>
        public const int LGTaskDescription135330 = 1652651023;
        /// <summary>
        /// LG-TaskConfig-Task-90513-Description-1354-3-0
        /// 通关埋骨林地30关
        /// </summary>
        public const int LGTaskDescription135430 = 1678443535;
        /// <summary>
        /// LG-TaskConfig-Task-90514-Description-1355-3-0
        /// 通关幽暗沼泽30关
        /// </summary>
        public const int LGTaskDescription135530 = 863969051;
        /// <summary>
        /// LG-TaskConfig-Task-90515-Description-1356-3-0
        /// 通关幽暗沼泽60关
        /// </summary>
        public const int LGTaskDescription135630 = 129169067;
        /// <summary>
        /// LG-TaskConfig-Task-90516-Description-1357-3-0
        /// 通关环形山脉10关
        /// </summary>
        public const int LGTaskDescription135730 = 1325642103;
        /// <summary>
        /// LG-TaskConfig-Task-90517-Description-1358-3-0
        /// 通关环形山脉20关
        /// </summary>
        public const int LGTaskDescription135830 = 2104614871;
        /// <summary>
        /// LG-TaskConfig-Task-90518-Description-1359-3-0
        /// 通关环形山脉40关
        /// </summary>
        public const int LGTaskDescription135930 = 721442891;
        /// <summary>
        /// LG-TaskConfig-Task-90519-Description-1360-3-0
        /// 通关环形山脉60关
        /// </summary>
        public const int LGTaskDescription136030 = 1154717518;
        /// <summary>
        /// LG-TaskConfig-Task-90520-Description-1361-3-0
        /// 通关环形山脉80关
        /// </summary>
        public const int LGTaskDescription136130 = 138143989;
        /// <summary>
        /// LG-TaskConfig-Task-90521-Description-1362-3-0
        /// 通关环形山脉100关
        /// </summary>
        public const int LGTaskDescription136230 = 1210681721;
        /// <summary>
        /// LG-TaskConfig-Task-91002-Name-1364-2-0
        /// 助威他人获胜2次
        /// </summary>
        public const int LGTaskName136420 = 1440515800;
        /// <summary>
        /// LG-TaskConfig-Task-120001-Name-1365-2-0
        /// 加入游戏圈
        /// </summary>
        public const int LGTaskName136520 = 1854249113;
        /// <summary>
        /// LG-TaskConfig-Task-120002-Name-1366-2-0
        /// 游戏圈每日发贴1次
        /// </summary>
        public const int LGTaskName136620 = 246014293;
        /// <summary>
        /// LG-TaskConfig-Task-120002-Description-1366-3-0
        /// 发表1次贴子数
        /// </summary>
        public const int LGTaskDescription136630 = 2067383867;
        /// <summary>
        /// LG-TaskConfig-Task-120003-Name-1367-2-0
        /// 游戏圈每日点赞3次
        /// </summary>
        public const int LGTaskName136720 = 850051129;
        /// <summary>
        /// LG-TaskConfig-Task-120003-Description-1367-3-0
        /// 点赞3次贴子数
        /// </summary>
        public const int LGTaskDescription136730 = 691131009;
        /// <summary>
        /// LG-TaskConfig-Task-120004-Name-1368-2-0
        /// 游戏圈每日评论3次
        /// </summary>
        public const int LGTaskName136820 = 452683341;
        /// <summary>
        /// LG-TaskConfig-Task-120004-Description-1368-3-0
        /// 评论3次贴子数
        /// </summary>
        public const int LGTaskDescription136830 = 973789819;
        /// <summary>
        /// LG-TaskConfig-Task-130001-Name-1369-2-0
        /// 累计充值30元
        /// </summary>
        public const int LGTaskName136920 = 468123998;
        /// <summary>
        /// LG-TaskConfig-Task-130002-Name-1370-2-0
        /// 累计充值60元
        /// </summary>
        public const int LGTaskName137020 = 277939321;
        /// <summary>
        /// LG-TaskConfig-Task-130003-Name-1371-2-0
        /// 累计充值100元
        /// </summary>
        public const int LGTaskName137120 = 1754297633;
        /// <summary>
        /// LG-TaskConfig-Task-130004-Name-1372-2-0
        /// 累计充值150元
        /// </summary>
        public const int LGTaskName137220 = 1373612993;
        /// <summary>
        /// LG-TaskConfig-Task-130005-Name-1373-2-0
        /// 累计充值200元
        /// </summary>
        public const int LGTaskName137320 = 696484537;
        /// <summary>
        /// LG-TaskConfig-Task-130006-Name-1374-2-0
        /// 累计充值300元
        /// </summary>
        public const int LGTaskName137420 = 522675385;
        /// <summary>
        /// LG-TaskConfig-Task-130007-Name-1375-2-0
        /// 累计充值400元
        /// </summary>
        public const int LGTaskName137520 = 1262765617;
        /// <summary>
        /// LG-TaskConfig-Task-130008-Name-1376-2-0
        /// 累计充值500元
        /// </summary>
        public const int LGTaskName137620 = 366865697;
        /// <summary>
        /// LG-TaskConfig-Task-130009-Name-1377-2-0
        /// 累计充值600元
        /// </summary>
        public const int LGTaskName137720 = 1140628777;
        /// <summary>
        /// LG-TaskConfig-Task-130010-Name-1378-2-0
        /// 累计充值800元
        /// </summary>
        public const int LGTaskName137820 = 802421022;
        /// <summary>
        /// LG-TaskConfig-Task-130011-Name-1379-2-0
        /// 累计充值1000元
        /// </summary>
        public const int LGTaskName137920 = 2062211942;
        /// <summary>
        /// LG-TaskConfig-Task-130012-Name-1380-2-0
        /// 累计充值1200元
        /// </summary>
        public const int LGTaskName138020 = 225285183;
        /// <summary>
        /// LG-TaskConfig-Task-130013-Name-1381-2-0
        /// 累计充值1400元
        /// </summary>
        public const int LGTaskName138120 = 1656023111;
        /// <summary>
        /// LG-TaskConfig-Task-130014-Name-1382-2-0
        /// 累计充值2000元
        /// </summary>
        public const int LGTaskName138220 = 1365736475;
        /// <summary>
        /// LG-TaskConfig-Task-130015-Name-1383-2-0
        /// 累计充值2600元
        /// </summary>
        public const int LGTaskName138320 = 1122143283;
        /// <summary>
        /// LG-TaskConfig-Task-130016-Name-1384-2-0
        /// 累计充值3200元
        /// </summary>
        public const int LGTaskName138420 = 1404423631;
        /// <summary>
        /// LG-TaskConfig-Task-130017-Name-1385-2-0
        /// 累计充值3800元
        /// </summary>
        public const int LGTaskName138520 = 391814535;
        /// <summary>
        /// LG-TaskConfig-Task-130018-Name-1386-2-0
        /// 累计充值4400元
        /// </summary>
        public const int LGTaskName138620 = 1857093219;
        /// <summary>
        /// LG-TaskConfig-Task-130019-Name-1387-2-0
        /// 累计充值5000元
        /// </summary>
        public const int LGTaskName138720 = 185903723;
        /// <summary>
        /// LG-TaskConfig-Task-130020-Name-1388-2-0
        /// 累计充值5600元
        /// </summary>
        public const int LGTaskName138820 = 47190810;
        /// <summary>
        /// LG-TaskConfig-Task-140001-Name-1389-2-0
        /// 消费100钻石
        /// </summary>
        public const int LGTaskName138920 = 1653091417;
        /// <summary>
        /// LG-TaskConfig-Task-140002-Name-1390-2-0
        /// 消费200钻石
        /// </summary>
        public const int LGTaskName139020 = 794446542;
        /// <summary>
        /// LG-TaskConfig-Task-140003-Name-1391-2-0
        /// 消费300钻石
        /// </summary>
        public const int LGTaskName139120 = 411739826;
        /// <summary>
        /// LG-TaskConfig-Task-140004-Name-1392-2-0
        /// 消费400钻石
        /// </summary>
        public const int LGTaskName139220 = 1887279398;
        /// <summary>
        /// LG-TaskConfig-Task-140005-Name-1393-2-0
        /// 消费500钻石
        /// </summary>
        public const int LGTaskName139320 = 2081155034;
        /// <summary>
        /// LG-TaskConfig-Task-150001-Name-1394-2-0
        /// 查看一次商队奖励预览
        /// </summary>
        public const int LGTaskName139420 = 812121520;
        /// <summary>
        /// LG-TaskConfig-Task-150002-Name-1395-2-0
        /// 进行10次藏品探索
        /// </summary>
        public const int LGTaskName139520 = 310557614;
        /// <summary>
        /// LG-TaskConfig-Task-150003-Name-1396-2-0
        /// 进行10次宠物捕捉
        /// </summary>
        public const int LGTaskName139620 = 1927319332;
        /// <summary>
        /// LG-TaskConfig-Task-150004-Name-1397-2-0
        /// 进行10次专精书抄录
        /// </summary>
        public const int LGTaskName139720 = 1799864758;
        /// <summary>
        /// LG-TaskConfig-Task-150005-Name-1398-2-0
        /// 进行一次装备强化
        /// </summary>
        public const int LGTaskName139820 = 489398064;
        /// <summary>
        /// LG-TaskConfig-Task-150006-Name-1399-2-0
        /// 在金币商店进行一次购买
        /// </summary>
        public const int LGTaskName139920 = 1671509406;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-101001-UpTxt-3-4-0
        /// 霍尔山「5.半山营地」
        /// </summary>
        public const int LGIdleProductionUpTxt340 = 1377235288;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-101005-UpTxt-4-4-0
        /// 霍尔山「10.山腰废墟」
        /// </summary>
        public const int LGIdleProductionUpTxt440 = 1761322889;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-101010-UpTxt-5-4-0
        /// 致命矿井「6.毒蛛矿层」
        /// </summary>
        public const int LGIdleProductionUpTxt540 = 353553028;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-102006-UpTxt-6-4-0
        /// 致命矿井「12.矿底集结」
        /// </summary>
        public const int LGIdleProductionUpTxt640 = 607225357;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-102012-UpTxt-7-4-0
        /// 月影湖「6.沼泽边哨」
        /// </summary>
        public const int LGIdleProductionUpTxt740 = 1120913711;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-103006-UpTxt-8-4-0
        /// 月影湖「12.破网滩涂」
        /// </summary>
        public const int LGIdleProductionUpTxt840 = 2044981290;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-103012-UpTxt-9-4-0
        /// 月影湖「18.潮声洞口」
        /// </summary>
        public const int LGIdleProductionUpTxt940 = 2125071308;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-103018-UpTxt-10-4-0
        /// 月影湖「24.断舟码头」
        /// </summary>
        public const int LGIdleProductionUpTxt1040 = 690124062;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-103024-UpTxt-11-4-0
        /// 月影湖「30.月湖集结」
        /// </summary>
        public const int LGIdleProductionUpTxt1140 = 1211098436;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-103030-UpTxt-12-4-0
        /// 巨骸裂谷「6.苔石渡口」
        /// </summary>
        public const int LGIdleProductionUpTxt1240 = 952202286;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-104006-UpTxt-13-4-0
        /// 巨骸裂谷「12.藤叶暗径」
        /// </summary>
        public const int LGIdleProductionUpTxt1340 = 335558687;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-104012-UpTxt-14-4-0
        /// 巨骸裂谷「18.猎牙岗哨」
        /// </summary>
        public const int LGIdleProductionUpTxt1440 = 611512953;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-104018-UpTxt-15-4-0
        /// 巨骸裂谷「24.骸骨洼地」
        /// </summary>
        public const int LGIdleProductionUpTxt1540 = 344683392;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-104024-UpTxt-16-4-0
        /// 巨骸裂谷「30.巨骨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt1640 = 1206839196;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-104030-UpTxt-17-4-0
        /// 血色庭院「6.旧墓看台」
        /// </summary>
        public const int LGIdleProductionUpTxt1740 = 1666593032;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-105006-UpTxt-18-4-0
        /// 血色庭院「12.破旗广场」
        /// </summary>
        public const int LGIdleProductionUpTxt1840 = 1168707961;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-105012-UpTxt-19-4-0
        /// 血色庭院「18.烛火礼堂」
        /// </summary>
        public const int LGIdleProductionUpTxt1940 = 1559262649;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-105018-UpTxt-20-4-0
        /// 血色庭院「24.猩红钟楼」
        /// </summary>
        public const int LGIdleProductionUpTxt2040 = 908113471;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-105024-UpTxt-21-4-0
        /// 血色庭院「30.血色集结」
        /// </summary>
        public const int LGIdleProductionUpTxt2140 = 304410925;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-105030-UpTxt-22-4-0
        /// 怒涛海崖「8.海难营地」
        /// </summary>
        public const int LGIdleProductionUpTxt2240 = 968666595;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-107008-UpTxt-23-4-0
        /// 怒涛海崖「16.珊瑚残礁」
        /// </summary>
        public const int LGIdleProductionUpTxt2340 = 1676457635;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-107016-UpTxt-24-4-0
        /// 怒涛海崖「24.悬藤木桥」
        /// </summary>
        public const int LGIdleProductionUpTxt2440 = 99113867;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-107024-UpTxt-25-4-0
        /// 怒涛海崖「32.风蚀石林」
        /// </summary>
        public const int LGIdleProductionUpTxt2540 = 1092887471;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-107032-UpTxt-26-4-0
        /// 怒涛海崖「40.风暴集结」
        /// </summary>
        public const int LGIdleProductionUpTxt2640 = 1927920275;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-107040-UpTxt-27-4-0
        /// 赤沙荒原「8.沙暴哨卡」
        /// </summary>
        public const int LGIdleProductionUpTxt2740 = 1881651035;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-108008-UpTxt-28-4-0
        /// 赤沙荒原「16.图腾石阵」
        /// </summary>
        public const int LGIdleProductionUpTxt2840 = 1386948003;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-108016-UpTxt-29-4-0
        /// 赤沙荒原「24.兽栅残迹」
        /// </summary>
        public const int LGIdleProductionUpTxt2940 = 1187208433;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-108024-UpTxt-30-4-0
        /// 赤沙荒原「32.炙阳石林」
        /// </summary>
        public const int LGIdleProductionUpTxt3040 = 2120522600;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-108032-UpTxt-31-4-0
        /// 赤沙荒原「40.赤沙集结」
        /// </summary>
        public const int LGIdleProductionUpTxt3140 = 545819942;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-108040-UpTxt-32-4-0
        /// 冰霜高地「8.深谷兽穴」
        /// </summary>
        public const int LGIdleProductionUpTxt3240 = 550393176;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-109008-UpTxt-33-4-0
        /// 冰霜高地「16.雾凇哨口」
        /// </summary>
        public const int LGIdleProductionUpTxt3340 = 157897920;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-109016-UpTxt-34-4-0
        /// 冰霜高地「24.悬索吊桥」
        /// </summary>
        public const int LGIdleProductionUpTxt3440 = 1627555960;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-109024-UpTxt-35-4-0
        /// 冰霜高地「32.霜牙石丛」
        /// </summary>
        public const int LGIdleProductionUpTxt3540 = 1367738312;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-109032-UpTxt-36-4-0
        /// 冰霜高地「40.冰霜集结」
        /// </summary>
        public const int LGIdleProductionUpTxt3640 = 1176754140;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-109040-UpTxt-37-4-0
        /// 巨魔台地「8.颅骨栅墙」
        /// </summary>
        public const int LGIdleProductionUpTxt3740 = 1262393280;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-110008-UpTxt-38-4-0
        /// 巨魔台地「16.囚笼围场」
        /// </summary>
        public const int LGIdleProductionUpTxt3840 = 1785210939;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-110016-UpTxt-39-4-0
        /// 巨魔台地「24.龙牙陡阶」
        /// </summary>
        public const int LGIdleProductionUpTxt3940 = 1310683405;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-110024-UpTxt-40-4-0
        /// 巨魔台地「32.哨卫石像」
        /// </summary>
        public const int LGIdleProductionUpTxt4040 = 1158861514;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-110032-UpTxt-41-4-0
        /// 巨魔台地「40.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt4140 = 1524586956;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-110040-UpTxt-42-4-0
        /// 月影废墟「10.崖脚集结」
        /// </summary>
        public const int LGIdleProductionUpTxt4240 = 359275158;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-111010-UpTxt-43-4-0
        /// 月影废墟「20.村寨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt4340 = 304699021;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-111020-UpTxt-44-4-0
        /// 月影废墟「30.龙骨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt4440 = 864230457;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-111030-UpTxt-45-4-0
        /// 月影废墟「40.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt4540 = 808830581;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-111040-UpTxt-46-4-0
        /// 月影废墟「50.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt4640 = 419282633;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-111050-UpTxt-47-4-0
        /// 断矛峡谷「10.崖脚集结」
        /// </summary>
        public const int LGIdleProductionUpTxt4740 = 1501971685;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-112010-UpTxt-48-4-0
        /// 断矛峡谷「20.村寨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt4840 = 1886223381;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-112020-UpTxt-49-4-0
        /// 断矛峡谷「30.龙骨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt4940 = 1395040015;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-112030-UpTxt-50-4-0
        /// 断矛峡谷「40.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt5040 = 1557550818;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-112040-UpTxt-51-4-0
        /// 断矛峡谷「50.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt5140 = 1951420088;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-112050-UpTxt-52-4-0
        /// 黑铁堡垒「10.崖脚集结」
        /// </summary>
        public const int LGIdleProductionUpTxt5240 = 270914398;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-113010-UpTxt-53-4-0
        /// 黑铁堡垒「20.村寨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt5340 = 186512850;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-113020-UpTxt-54-4-0
        /// 黑铁堡垒「30.龙骨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt5440 = 2102243582;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-113030-UpTxt-55-4-0
        /// 黑铁堡垒「40.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt5540 = 1607330166;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-113040-UpTxt-56-4-0
        /// 黑铁堡垒「50.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt5640 = 902815506;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-113050-UpTxt-57-4-0
        /// 迷雾群岛「10.崖脚集结」
        /// </summary>
        public const int LGIdleProductionUpTxt5740 = 1575453962;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-114010-UpTxt-58-4-0
        /// 迷雾群岛「20.村寨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt5840 = 532972774;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-114020-UpTxt-59-4-0
        /// 迷雾群岛「30.龙骨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt5940 = 553756864;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-114030-UpTxt-60-4-0
        /// 迷雾群岛「40.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt6040 = 400659027;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-114040-UpTxt-61-4-0
        /// 迷雾群岛「50.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt6140 = 406181129;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-114050-UpTxt-62-4-0
        /// 龙骨荒丘「10.崖脚集结」
        /// </summary>
        public const int LGIdleProductionUpTxt6240 = 46009355;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-115010-UpTxt-63-4-0
        /// 龙骨荒丘「20.村寨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt6340 = 1853636639;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-115020-UpTxt-64-4-0
        /// 龙骨荒丘「30.龙骨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt6440 = 797144679;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-115030-UpTxt-65-4-0
        /// 龙骨荒丘「40.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt6540 = 1998695791;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-115040-UpTxt-66-4-0
        /// 龙骨荒丘「50.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt6640 = 334697503;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-115050-UpTxt-67-4-0
        /// 风暴尖塔「10.崖脚集结」
        /// </summary>
        public const int LGIdleProductionUpTxt6740 = 1831174735;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-116010-UpTxt-68-4-0
        /// 风暴尖塔「20.村寨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt6840 = 1107410939;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-116020-UpTxt-69-4-0
        /// 风暴尖塔「30.龙骨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt6940 = 1011173597;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-116030-UpTxt-70-4-0
        /// 风暴尖塔「40.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt7040 = 1189676924;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-116040-UpTxt-71-4-0
        /// 风暴尖塔「50.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt7140 = 1899367074;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-116050-UpTxt-72-4-0
        /// 熔火裂谷「10.崖脚集结」
        /// </summary>
        public const int LGIdleProductionUpTxt7240 = 1036756344;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-117010-UpTxt-73-4-0
        /// 熔火裂谷「20.村寨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt7340 = 507686616;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-117020-UpTxt-74-4-0
        /// 熔火裂谷「30.龙骨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt7440 = 2044921096;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-117030-UpTxt-75-4-0
        /// 熔火裂谷「40.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt7540 = 261279668;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-117040-UpTxt-76-4-0
        /// 熔火裂谷「50.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt7640 = 1863985212;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-117050-UpTxt-77-4-0
        /// 永夜冰原「10.崖脚集结」
        /// </summary>
        public const int LGIdleProductionUpTxt7740 = 751627296;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-118010-UpTxt-78-4-0
        /// 永夜冰原「20.村寨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt7840 = 1836803776;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-118020-UpTxt-79-4-0
        /// 永夜冰原「30.龙骨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt7940 = 783378946;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-118030-UpTxt-80-4-0
        /// 永夜冰原「40.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt8040 = 1121560025;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-118040-UpTxt-81-4-0
        /// 永夜冰原「50.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt8140 = 518027975;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-118050-UpTxt-82-4-0
        /// 星陨荒庭「10.崖脚集结」
        /// </summary>
        public const int LGIdleProductionUpTxt8240 = 967634585;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-119010-UpTxt-83-4-0
        /// 星陨荒庭「20.村寨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt8340 = 142694265;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-119020-UpTxt-84-4-0
        /// 星陨荒庭「30.龙骨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt8440 = 416883949;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-119030-UpTxt-85-4-0
        /// 星陨荒庭「40.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt8540 = 443089353;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-119040-UpTxt-86-4-0
        /// 星陨荒庭「50.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt8640 = 1047622477;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-119050-UpTxt-87-4-0
        /// 世界之门「10.崖脚集结」
        /// </summary>
        public const int LGIdleProductionUpTxt8740 = 1441163201;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-120010-UpTxt-88-4-0
        /// 世界之门「20.村寨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt8840 = 981850668;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-120020-UpTxt-89-4-0
        /// 世界之门「30.龙骨集结」
        /// </summary>
        public const int LGIdleProductionUpTxt8940 = 804651650;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-120030-UpTxt-90-4-0
        /// 世界之门「40.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt9040 = 1602075007;
        /// <summary>
        /// LG-IdleProductionConfig-IdleProduction-120040-UpTxt-91-4-0
        /// 世界之门「50.台地集结」
        /// </summary>
        public const int LGIdleProductionUpTxt9140 = 1131340233;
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