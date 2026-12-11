# Battle 迁移机制与职责审查

本轮仅结构迁移，以 `9e0ac109` 完整旅店交付为输入；没有新增战斗规则、修改任务数据库、提交或推送。`INVENTORY.json`、`FILE-MAPPING.csv` 是开工前盘点，最终结果见 `FINAL-FILE-MAPPING.csv`、`MIGRATION-VALIDATION.json`。

|实际方法/契约|沿用机制|本轮处理|
|---|---|---|
|development RuntimeSystem.DoLoadAsync/DoUnloadAsync；目标 GamePlugin.InstallSystems/TryGetFunctionSystem、目标 XEventDispatcher.Load(Type)/Unload(Type)|配置指定类型反射装配，原框架激活/停用及延后清理|FunctionSystem 数字10011保持；ClassType 改为 BattleSystem；无旧类型包装|
|BattleSystem.OnOpen/OnGather/OnAssemblyReady/OnSwap/OnFinished/OnFightClosed/CloseEntry|入口选择→集结→按实际 Runtime 身份接受完成→村庄单次事务；关闭由持有者清理|原 BattleEntrySystem 统筹完整战斗流程，按职责改名，方法体不变|
|BattleEntryEntity.Check/Select/SelectRandom/Gather|入口资格、关卡/发现实例选择、准备冻结战报|职责仍为入口，保留类型、文件、事件和配置表名|
|FightReport.Capture/CapturePlayback、FightAction 构造参数 JsonProperty|JSON复制、旧键及只读构造契约|DTO、参数、字段顺序及方法完全保持；将无关的 FightResolver partial 原文移至 FightResolver.Legacy.cs|
|FightResolver.Resolve(stageId, HeroEntity[])、Resolve(stageId,party,inputs)、ResolveLegacy|原单英雄兼容解算及原重载转接|仅换文件，9626字节的原实现块保持；无数值或随机修改|
|UISystem.OpenWidget<T>、LoadAsyncWidget(Type,...)、CloseWidget(Type)|Config.path加载、loadingMap所有权取消、迟到加载不重建关闭页面|三主Widget仅改路径，VM与Metadata均不变；关页仍用原框架|
|UIWidget.Ref/Unref、MetadataSyncFactory及WidgetMetadataInspector.TryCollectSyncTypes/CollectSyncTypes|VM字段/Metadata绑定与原生Inspector类型扫描|发现产品没有WidgetSettings，默认扫描不含已安装Extension；原生保存该程序集配置并复验，不改框架|
|FightRuntime.OnLoadEnter/OnLoadUpdate/OnReadyUpdate/OnUnloadEnter/OnUnloadUpdate|借用Home上下文、三路播放、完成认证、关页、卸载场景→Stopped|保持同一资源所有者与生命周期；迁移后真实固定、随机、旧报告播放与中断验证|
|BattleLaneView.Open/Tick/AdvanceAction/Close|一路角色、效果、受击、同一播放时钟，Close同步退役回调/tween|职责一致，整文件保留；1341行不是拆分理由|
|BattlePassageView.Assemble/TickGather/BindPartyCards/DepartThroughPortal/TickReturn/OnDestroy|集结/传送/过渡/结果/回程的同一表现持有者，配对释放原生对象/材质|职责一致，整文件保留；1618行不是拆分理由|
|HomeVillageEntity.Snapshot/Commit、SettleFight；StorageKey.For|既有deployment、lastFight、assemblies、钱包/收据归村庄；Home/Task存储键|不迁存档类型或键；真实重启后五项持久契约不变|

`source-drift.json` 的参考工程仍为 stale（559文件/196变化），未刷新基线。本轮针对装配、实际加载重载、JSON/Capture与清理链阅读，复核目标框架现有实现；没有将旧全量文件索引说成逐行审阅，也没有以结构迁移修改原作服务端算法。本地战斗规则原批准差异继续见产品 `group-battle.md` 及各批交付。

源码仍按系统根目录 + UI/VM 组织；没有新造 BattleEntity、AI、保存框架或层次。Home/Explore/Hospital/Common 的源码内容不变；其必要资源配置引用随原 Battle 资产迁移。全局 Common 与 Systems/Common 分层保持。

## 原生操作与配置

完整源码/资源目录及System文件由 UnityCLI `asset move` 调用 AssetDatabase.MoveAsset，518个原meta GUID逐一比对。部署预制四组共28个字符串路径由 UnityCLI `modify --asset` 修改，序列化其余内容与Git基线规范化后严格等价；没有手写YAML或meta。新增Legacy源码meta由Unity导入生成。

四份Excel有11个值变化：System类型1项，其余为资源位置。首次用openpyxl写入不符合共享Excel约定，已保留该次文件到Library并纠正：从本轮干净HEAD恢复四源表，通过UnityCLI逐项 `cell` 核原值、`set --dry-run`、正式`set`，再完整e2cs导出。`EXCEL-NATIVE-VALIDATION.json`证明全部已测运行数据bytes与纠正前完全相同。openpyxl现在仅用于读源表；正式写入入口已改用UnityCLI。导出仅本进程设置 DOTNET_ROLL_FORWARD=Major，以运行本机.NET10上的原net8工具。

历史manifest、原始CLI和源码快照保持原文。当前Editor作者、配置生成器及相关可复跑检查脚本更新新路径。部署安装器对历史ui-input-v6材料表在Library生成路径适配副本，同时记录原表hash；不修改历史材料表/来源哈希。旧编译/打包脚本若明确绑定历史候选，其适用范围仍为原候选，不作为当前迁移入口。当前CLI：`client/Library/UnityCLI/UnityCLI.exe`；已读技能：`client/LocalPackages/com.oathx.unitycli/unity-cli/SKILL.md` 及其 `references/unity-cli-commands.md`。
