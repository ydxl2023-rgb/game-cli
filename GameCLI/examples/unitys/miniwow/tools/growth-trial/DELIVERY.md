# MW-040 成长试炼

产品根 examples/unitys/miniwow，目标仅 client。基准 ef796d6cf87fb34c351530f239a6e1bc64965da5。保留开工时已暂存和未暂存的其他改动。没有开放 11～14 章，没有重跑 MW-054 或 MW-076。第 10 章 NextChapterID 仍为 0。MW-054 已 3/3，连续新档 12/63，后段历史档与该新档分开。

**阻断交付。** 实现、正式表、原生预制与锁定状态可检查。没有 61422 自然收据，不能签署开放后的功能、动态、两组实玩或整单完成。详见 [唯一轮次](ROUNDS.md)、[独立复核](INDEPENDENT.md)、[媒体](MEDIA.md) 和 [证据](EVIDENCE.csv)。

## 原版到产品

源码根 research/code-study/managed/decompiled/HotUpdate。表根 research/config-study/tables。字段与参数见 [配置说明](config/README.md)、[85 条消费者](config/consumers.csv)。[页面与原件](ui/README.md)、[原生资产索引](ui/native-index.json) 和 [物品来源](icons.json) 分别记录 FGUI、素材、布局和制作。icons.json 的 sha256 对应裁片原件，目标按 sprite.offset 补回透明边。

|原始依据|产品调用与边界|
|---|---|
|Zombie/UIMainView 创建 UIMainActivitiesCom，OnShow 与 OnDispose 成对。IsOpened 按 ActivityProxy.IsOpen，遍历 TbMainActivity 有序过滤，TrialOfGrowth 红点 115001，TemplateTask 127001|Home.Entries 保留已有活动顺序，GrowthTrialSystem 根据实际门槛和活动期设置入口 105。UIHome 按可见条目计算位置和注册键。TaskGuideRunner 由后继原控件表达式识别试炼引导，HomeEntity.ActivityTarget 查实时位置，隐藏时返回空。TaskGuideTarget 检查顶层射线。原 1055003 的 Activities/3 不当固定槽位。|
|tbfeatureunlock 1026 的 ChapterTask 61422，ShowPopup 为真。tbactivity 5、tbactivitybase 1003、tbmainactivity 6、tbtaskorientedactivity 5。UIPopupQueueManager.PopupGiftActivity 仅模板|Master 登录激活系统 10018。Home 原解锁提示绑定 Function_7。成长页不显示模板礼包，不伪造礼包和自动付费弹窗。|
|UITaskActivityView.OnShow、ActivityProxy.RequestTrialOfGrowthInit 及 zfoocs/TrialOfGrowthInitResponse|请求无业务参数。code、day、mainId 为 int，endTime 为 long。dailyTasks、progress 和 giftPackage 分属不同展示。试炼按配置 DayIDs、TaskIDs、GroupIDs 和实际存档投影，不访问线上服务。|
|TaskProxy.OrderTasks、UITaskActivityView.SelectDay、OnClickDayTab、SelectTaskTab、SetTaskCom|最近有可领的日和组优先，若无则最近已开放日、首组。已达、进行、已领按 1、0、2 排序。未开放预览只汇总配置。GetBtn 发单项，GoBtn 交 ContextGuideRequested。|
|TaskProxy.TaskReceiveRequest(ids, Backpack) 收到成功 itemList 后发 ReceiveActivityTaskRewards。UIActivityScoreView 独立调用 RequestTrialOfGrowthReceive|ReceiveGrowthTrial 按 period 与实际行校验。成功后从原槽起飞，再刷新。ClaimGrowthTrial 独立处理 progressID 和 isEx，成功后使用 UIChapterReward。错误、过期、重复、无权益、未知道具、非正数量、溢出均不提交奖励。|
|GuideManager.GuideFinger 和原 1055003 → 1055004，终点 Activity/TaskActivityPage/Tasks/0/GetBtn。原条件 99 是 EmptyCondition，FinishValue 1|VillageTaskObservations 只报告已到账的单项收据总数，映射生成枚举 ReceiveTrialOfGrowthReward。原 61423 另有金币 10，仍走主线领取。没有任务 ID 分支。|

## 本次用户批准的本地规则

原协议只给出当前日和截止时间，原文仅说明前五日逐日解锁、充值门槛和到期补发。未取得原服判定代码。本次明确采用以下规则。

- 领取 61422 当日本地日期为第 1 日，第 8 日零点截止，7 天不循环。只有实际在线日计登录，缺席日不补计。次数按活动期内真实增量，从活动开启起累计，分组按日开放。未认证付款的高档均拒绝，无真实支付。
- 仅单项成功入包触发主线。任务达标、引导、开页、普通及额外宝箱均不计入。到期只封存可领未领明细，等待邮件系统。未把未领行中尚未到账的积分提前用于解锁宝箱。
- 离线日历采用设备本地日期，记录最后登录日期，回退不追加日期。没有服务器授时、反改时或实际邮件投递。原说明文案保留。

## 事务与恢复

HomeVillageSave.growthTrial 为可空扩展。老档缺字段时保持未开，不凭章节数字补发权益。HomeVillageEntity.Grant 在配置前置的原子村庄奖励事务中写入 period 和首个登录日。任务侧继续使用既有跨键收据确认。若导入缺失开期日期但已有前置的未来外部档，不臆造开期时间，需要真实来源。

- 两处常规招募计数、实际升星和首次有效集结在原生产事务里写入次数。更新集结、英雄首次合成和取消不计。当前装备复用 BlacksmithEntity.CountEquippedHeroes 的阶、品质、槽位，开放后达标保留。TaskEntity.Apply 处理形状与进度上限。其余无生产方目标不填充。
- 单项 tasks、阶段 normal/extra 各以原 ID 保存物品及 Int64 数量。积分取 83001 库存，领取阶段不扣积分。单一 Snapshot、Add、Commit 同时持久化物品与收据。截止时以 pendingTasks、pendingBoxes 封存，不写发放收据。持久化沿用 PlayerPrefs，磁盘写异常和进程强杀未实测。
- development 的 SevenDayLoginSystem 活动驱动仅参考订阅与页面分工，未沿用样例奖励或销毁标记。目标 XEntityManager.QueryEntity 按登录安装查询，XCoroutine.Run/StopCoroutine 管理跨日。UISystem.OpenWidget<T>(Action<T>, Transform)、TryGetWidget<T>(out T) 和 CloseWidget(Type[], Action, bool) 使用 loadingMap 请求身份避免迟到加载重新开页。页面停用与 Unref 释放动画、列表、遮罩和监听。公共奖励层在所属页退出前释放。跨日、关闭和重开时机仍需实跑。
- 源码索引基线 559 文件，检查 stale。换行归一化仍有真实差异，未刷新全局基线。按目标实际重载修正本单判断，特别是 loadingMap 取消、VList 下标、非缓存页与 Meta 绑定。参考工程未改动。

## 重建与交接

从产品目录先运行 python -X utf8 tools/growth-trial/shared_config.py 和 python tools/home-ui/export_config.py，再运行 python -X utf8 tools/growth-trial/config/configure.py --write，使用 tools/town/export-scene-config.ps1 官方 e2cs。此机为进程设置 DOTNET_ROLL_FORWARD=Major。验证用 configure.py --verify client/Assets/Data/Jsons/Excels。源表 [propGrowthTrial.xlsx](../../config/propGrowthTrial.xlsx)，共享表为 Home、propTask、propFunctionSystem、propHomeBuilding、propCommonText 和导出语言表。原生制作按 UI 文档，在停止态先后使用 Library/SevenDaySign.request 的 trial-dry-run 和 trial 绑定公共入口，Library/GrowthTrial.request 的 dry-run 和 apply 制作页面。仅由唯一操作者执行。

MW-078 只承接已验证的配置契约。待首批约束解除且获准配置后，由合法主线领取 61422，核开放通知、入口实际顺序与 61423 指向、任务行和主线到账，验证本地 7 天窗口、至少两组玩法与奖励、阶段门槛和拒绝、关开、跨日、存档与重启。试炼机制及缺失接入仍归 MW-040。塔、领地、圣印、竞技场、藏品、佣兵等实际依赖与恢复条件见逐行矩阵。不得通过配表补计或提前放开章节。
