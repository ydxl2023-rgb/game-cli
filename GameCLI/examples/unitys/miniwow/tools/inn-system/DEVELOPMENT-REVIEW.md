# 最终候选开发核查

2026-12-08。本文件由 M 记录开发检查，不代替 R 的功能、原过程/UI动态及代码规范三项签收。

final01：`client/Library/GameCLI/InnSystem/final01/manifest.json`，6710 文件，SHA256 `1671865a09f472511caaeb8da4b060af0fca8811767179689b19fc8833b10f91`。HEAD `f6a811f657176c8c9a4a9d2f8dbb29639b2117df`；工作区既有路线/任务/规划改动及旧 DLL/PDB/RSP 全部保留。没有提交、推送、发布或调用原服。

## 实际检查

- `code-final01.json`：完整手写 Assets/Scripts 209 文件，oathx-code/13，通过，0 error；项目自有 Editor/资源命名另覆盖。生成 Config、第三方与默认非活动预处理分支按报告边界排除。
- `architecture-final01.json`：260 文件/11 系统，通过，无具体系统互引。静态分析不能证明反射、事件语义、生成绑定及动态资源释放；这些交给目标编译、原生 Metadata 和实际生命周期运行。
- 最新 runtime/editor 程序集时间均晚于各自源文件；`compile-layout-poll01.json` 返回完成。中途 CLI 等待因编辑器状态延迟，未重复发起同次编译；保留原输出，不用返回值单独冒充程序集覆盖。
- `complete-presentation02` 的 world/page 均 dry-run 后正式保存；Home 场景与原 UIInn GUID 保留。正式 Metadata UIInn 40字段/40目标，子列表使用真实生成器，无 issues。
- 窄布局仅 UIInn/UIHomeHospitalEntry，分别 25矩形/20安全区和1矩形，dry/apply 完成。未批量制作章节或其他页面。
- 布局请求写入曾与 Poll 读取发生一次 Sharing violation；下一帧正常消费且制作完成。原始 Console 已留 `complete-presentation02/layout-console.json`，仅该开发工具错误基线清理后 `final-console.json` 为0。后续制作请求采用先写临时文件再 Move 发布，避免暴露未写完的文件；没有给运行时加防御状态。

## 自动 review 项的人工分类

|位置/规则|当前判断与实际失败语义|
|---|---|
|GamePlugin.ReadConfigFiles，OX020|资源加载返回 null/空是正常加载失败，返回 false 阻止后续实体/系统装配；不抛无用途参数异常。未改该历史加载规则。|
|GamePlugin，OX017|Editor AssetDatabase 分支受 UNITY_EDITOR，正式 Unity 编译覆盖本轮 Editor 目标。Player/Bundle 发布本轮未验，不将 Editor Local 成功外推。|
|ActorEntity.Initialize，OX020|初始定义未装配或无效时 bool 明确失败，不产生部分初始化。未改 Actor 初始化算法。|
|BattleEntryEntity.SelectRandom，OX020|可选随机事件不存在/不可用明确 Locked，是正常业务拒绝。旅店未改此选择算法。|
|BattleRandomMapCellView，OX020|可空当前事件清 selection 后返回 false，表示无可显示事件。未改该地图实现。|
|BuildingEntity.MapId，OX020|未来唯一探索地区输入是可选，未提供时显式返回未满足条件，不以 taskConfig[areaID] 猜地区解锁。新 DescriptionTextID 仅展示原区域名，不改变开放真值。|
|HomeEntity.InitializeActors，OX020|拒绝空/重复装配定义并保留已有集合，是世界安装失败的明确返回。|
|HomeScene.Initialize，OX020|必需序列化引用/实体缺失阻止场景就绪；实际绑定通过原生作者和 R 运行核。该 bool 是场景安装契约。|
|UIHome.FormatAmount，OX016|既有动态数量单位“万”，本次未修改；不能由旅店文案导表宣称历史全UI本地化已完成。|
|TaskEntity.Claim，OX020|有奖励却无接收器明确 MissingRewardReceiver，不写领取成功。旅店只报告实际参数/计数，不绕开此领取契约。|

## 职责与必要状态

M复读 InnEntity/InnSystem/HomeVillageInn 全文件，HomeInnRuntime 路线、HomeInnWorldView 独立反馈、BuildingEntity.GetServices/MapId 和 Explore 读写/仲裁路径。InnSystem不读缓存VM；Widget持VM，列表沿 VList/SyncScrollRect/Metadata。没有第二钱包/库存/恢复计时/英雄AI。新增 visitId、deadline、工作所有权和收据分别对应跨卸载付费、并发生产和防重业务要求；routeOwner 用实际对象身份而非新增 generation。exits 仅当前Leaving；FloatVisual只保存视觉时长，不影响业务下一动作。

FightRuntime仅两个卸载回调声明位置调整，方法体和剩余源码与HEAD精确相同，凭 `battle-unload-order-only.json` 复用未受影响的战斗证据。分析器生命周期分类补齐实际 GameRuntime overload，20正反例、20既有布局例及14集成测试通过，旧检查产物不是产品交付。

源码漂移仍为 stale，559文件/196变化，未刷新baseline。实际参考方法、目标重载及成功调用方见 MECHANISMS 与 A/B 专项记录；文件索引不是全库逐行审阅证明。

## final02修复候选补充

final01自然业务实跑与独立R2审片后，发现三项表现缺陷（加载白块、Body/条原尺寸、Y深度）。原失败与原候选保留；当前为final02，6712文件/SHA `2c277273417205f04e6cffeb00ebd2bd5b658f8699bd9c6b8116b929dbb6b556`。三源草稿经输入SHA守卫合入；UIInnDiner的Unref整组前移纠正OX007，方法体完全不变，原code失败保留。

实际参考和目标SyncScrollRect.Remove均相同，方法SHA `40ffd5b1483f246ee906113e0f30046ae8cf25ba016920dc95978012a14a51ad`，都按视觉child下标删；原AddHero的Y排序打破该假设。只在本产品本地包改此Remove按已有element的实际VM引用匹配，不扩列表框架、不改其他产品包；Unref即时vm=null，因此同帧后续Remove/Clear跳过待Destroy对象。Diner按native Y降序绘制，对应原FGUI Y升序深度；恢复原0.6和104×25条。图片只在现SyncSprite实际返回后显示，解绑清图，不创建新加载机制。

独立静态复核见R2 `MEDIA-FIX-STATIC-R2.md`。源码漂移再次执行仍stale，baseline未刷新；相关实际方法另存`final02-list-contract-review.json`。当前完整code和architecture通过，三DLL覆盖实际源；两个compile等待超时和真实数分钟domain/import均留原始失败，不伪记CLI通过。随后Stopped/未暂停/Console0，`media-page02`原生page/Metadata/布局及Prefab inspect均通过，Image引用确为Body(Image)，无缺脚本/引用。现final02冻结，全部动态/UI/身份增删/Clear/现有列表及完整自然链交R复验，不能据静态修复提前关闭缺陷。

## final03集中修复与真实原生检查

当前候选final03：6725文件，manifest SHA256 `35b02fefff630af21c380aa25824a3b8f765717c6417bf66b761bfb7977cde9b`。相对final02有15项变更、13项新增、0移除，逐项见`final03/diff-from-final02.json`；Inn业务实体、经济/恢复算法、既有1050配方数据保持。新增138正式dispatch行与地图身份；原MaxHeroes6、六槽/标记保持。R04仅将旧Inn路线清理提到Home新动作之前；UI恢复完整源区域/轴点与原棕色价格背景。三处XML补充没有改变行为。

- `final03-integration/code-author-final.json`：完整项目通过，209手写文件、10项仍为原已人工分类review；架构`architecture.json`260文件/11系统通过。Editor与本地Widget包的实际新增差异另交R2人工审查，静态范围不能替代这些方法的原生/运行核对。
- 正式Excel CLI逐笔dry/write只追加ExploreDispatchHero第7行；ZIP只有sheet2.xml变化，旧源值逐值一致。导表正常全链通过，其余48份bytes与生成schema精确不变。语言源重新导出只有容器差异，所有单元格相同，保留原语言文件二进制；原始导出结果和前后证明均在`final03-integration`。
- `final03-page01`实际page dry/apply与64字段Metadata通过；`final03-layout01`只重应用原旅店/共用入口窄布局；`final03-map01/map-apply.json`实际四身份/六槽窄制作成功，原GUID保留。
- 首次map制作的JSON守卫在外层剔字段，实际EditorJsonUtility返回MonoBehaviour包装，导致六项正常变化误报。两次保护失败都未保存预制，原始txt/Console与完整诊断保留。进入实际层级后仍只排同六字段，原始前后其余字段严格相同；没有Import根因或扩大白名单。Editor JSON的local引用为instanceID0，不能据此证明引用保全。随后`final03-native-readonly01`127项含官方原生inspect通过；`final03-a-readonly01`119项纯离线通过，全部1507保存对象排同六字段后摘要一致，真实backings逐槽、四身份品质、六markers与原GUID/三层Spine均正确。未手写YAML/meta。
- `compile.json`及`compile-preservation-diagnostic.json`真实CLI成功。最后两次初始compile请求返回operation canceled，保留为失败，未反复重试刷绿；当前程序集覆盖所有对应源，最新作者真实执行及全部原生检查成功。实际CLI先发送触发Refresh/RequestScriptCompilation的请求，只有该请求成功才进入wait；域切换可取消初始请求。此为工具边界，未改CLI来代替旅店验证。`assembly-coverage-final.json`记录runtime07:51:52、Editor08:04:13、Widget07:51:50均晚于相应源；最终08:12:23 Stopped/unpaused/Console0。最终独立Play仍必须完成。

本次源码漂移仍stale/559，未刷新基线。R实际确认的原OnBreak/StopMove先于OnEnter、目标最小前置清理、原完整heroArea/root header和实际颜色语义都在机制说明与专项证据中；未新增第二套动作/钱包/恢复框架。候选已交独立R，尚未签收，不标MW-064 done。

最终更新：R/R2/R3已完成所有必要实跑与媒体复验，35/35及功能、原过程/UI动态、代码规范三类全通过，无开放必需缺陷。最终6725文件无漂移，用户完整native7/typed3精确恢复、双副本一致、Stopped/unpaused/Console0、activeBackup=false。独立签字见[最终验收](acceptance/FINAL03-ACCEPTANCE-R.md)；MW-064及MW-022自身范围已分别更新done，原进度/失败/证据历史保留。最终业务结束后未再操作Unity或用户档，未开始下一系统。
