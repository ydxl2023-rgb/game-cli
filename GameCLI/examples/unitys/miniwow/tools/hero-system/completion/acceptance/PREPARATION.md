# MW-070 独立验收准备记录

2026-12-13；候选未冻结、无Unity lease；补齐第1轮/英雄总第4轮及补齐第2轮/总第5轮均未开始。

已读根/产品/client AGENTS、miniwow-project、共享development-rules、源码学习README及SYSTEMS/FRAMEWORK/CONFIGURATION、Oathx索引/战斗验收和产品group-battle约定、070/071完整计划、069 DELIVERY/MECHANISMS/BATTLE/ROUNDS/独立REVIEW，以及当前completion三个契约/类型矩阵。源码漂移运行返回stale、559文件；未写基线。这里只对下列定点方法负责，不将文档/索引阅读称为全源码审查。

|实读参考/目标方法|沿用方式与独立证据边界|
|---|---|
|原HeroData.GetLevelExp/UpdateExp/UpdateLv|CostValue为累计经验区间，Update接ACK；ledger.py从原JSON独立算累计阈值和门槛，不冒称源端含发放算法|
|原UIUtils.OnClickTxtDescLink|href定位选择矩形，Language(href)打开CommonDescBubble；观察器读实际字形并经EventSystem射线+pointer，不整段中心冒充链接|
|development NoticeText.OnPopulateMesh/OnPointerClick/TryGetLink|沿原marker→字形rect、drag约束和mask检测；产品必要差异是说明语言键而非OpenURL。不会调用外网|
|目标XEntityManager.QueryEntity<T>/TryGetEntity|前者缺实体抛异常，后者bool；观察器查询现有业务，不创建替代村庄/持久层|
|目标UISystem.OpenWidget<T>/TryGetWidget<T>/CloseWidget(Type[])/CloseWidget(Type)|完成回调、当前栈、loadingMap清除是实际生命周期依据；观察器不自行开页面或重复取消计数|
|RecruitEntity.PrepareCallPool/SetCallMultiply/RefreshCallPool/Call/GetCallCandidates/GetCallProbability/GetCallDiamondCost|新observer针对真实接口在明确detached夹具操作；JSON oracle独立核原表成本/价值/次数/经验/刷新来源，liveUnchanged必须成立。不签UI或自然获得|
|HomeVillageEntity.Recruit四个业务入口|Snapshot→真实业务校验→Commit；只有真实UI路径可证明正式单次提交和动画/结果恢复|
|HeroEntity.GrantExperience/AdvanceEarnedExperience/ReadLevelLimit/MeetsLevelBuilding，ExploreEntity.AdvanceDispatches实际Executing结束|来源receipt身份/版本/实际英雄/胜利与HP经验一事务；detached边界不能代替真实狩猎E01/E04|
|FightResolver.ResolveHunting|四参数签名当前未变；旧HuntingInput仍只投影，不代表真实结算；orderVersion5影响另列B06/B07|

已交付准备文件：

- `MATRIX.md`：第7节六组55项，所有项not-run。
- `run_batch.py`、`suite.py`、`routes.py`：55项实际路由已绑定，离线完整性及语法检查通过；第4轮完整55项，第5轮显式失败/影响选择+原报告哈希复用，Q07始终实际恢复检查。普通失败保留原Console并正常重进后继续无关组，不修产品。
- `ledger.py`：独立原JSON账本核对，动态1/3倍、80/80%续招、刷新日界/额度/费用、累计经验/门槛/实际HP；被动收益必须按独立收据精确传入。
- `CompletionReviewObserver*.cs`、`CompletionPlaybackDriver.cs`、`runtime_helpers.py`：detached生产接口边界、真实词段/非链接pointer及明确隔离原房间播放。不写产品、存档或Clock。独立房间复用旧BattleDeclaredStageDriver原生Widget/room/Tick/Release机制，仅旁证播放，不注册FightRuntime/发奖励/签自然获取。
- `compile_observer.py`：沿旧编译器/引用和几何helper，复制源码到独立Library后构建，原文件不写。root明确授予只读当前DLL外部编译后，最终preparation-current-03已通过；未加载到Unity。执行前核DLL、编译记录、所有独立源码及当前引用哈希，漂移须先重编工具，不启动轮次。
- `numeric.py`、`SpeedChecks.cs`、`ClosureChecks.cs`：保留独立R23的27准则；新增速度8边界及逐原消费者109项（23触发/8条件/7结束/2叠加/18修正属性/4源模式/基础值组/23Buff/11直接效果/9目标/2明确隔离互斥驱散/原125星2主动被动开场与首回合）。预期144判据，**全部尚未运行**。358条修正Buff仅有18种原属性（含速度），没有补造第19种；基础1/2/5/48/49另列。157实际委托技能/子play/selector冻结和原157模型/精灵重放纳入B12，不能用旧字段证据豁免。
- `PREPARATION.json`：离线矩阵/工具哈希，明确roundStarted=false、unityTouched=false。

离线`--prepare`和全部Python文件`py_compile`通过；独立工具C#当前oathx-code/13语法/规范检查0issue。仅对诊断工具执行dotnet build（未Main、未运行规则），当前生产7文件+当前正式schema/bytes输入投影编译通过，记录在numeric-tool-compile-preparation-05；前两处工具引用/DTO问题原日志保留，不算产品验收。准备全过程没有读取活源Excel，没有调用UnityCLI/Play或加载观察器。最终源码/程序集/编译记录哈希见`CURRENT-TOOLS.json`，定点原方法实读范围与文件哈希见`SOURCE-READS.json`。自然狩猎帧记录按真实冻结事件与实际到账收据交叉核对，未修改任何种子/期限/经验。

需独立媒体复核为8组：招募、href与获得、成长、145实际业务、多动画、Hide、Lightning、157委托及音频/清理。全部55项当前not-run；实际MP4段数随自然14胜利耗时确定，不预造数量。

正式前仍需：M交付冻结候选及当时最新typed+完整namespace双镜像保护，并移交唯一Unity lease。正式导出/绑定/编译原输出以`--delivery-index`传入；原片动态与人工规范三签分别独立审阅。Q04/Q06在签字文件到达前明确incomplete，不把静态备齐或MP4封片当通过；Q07在正常恢复后才填实际结果。当前无产品验收结论，两轮额度仍未开始。
