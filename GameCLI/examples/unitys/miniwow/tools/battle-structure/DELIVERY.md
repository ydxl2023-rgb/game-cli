# Battle 结构交付

按“职责符合保留，职责不符迁移”完整整理Battle。原39份源码及整套资源均迁到Battle目录，仅统筹System改名。FightReport中的Resolver实现原文提取为partial文件，无战斗数值、事件时序、任务或存档变更。职责与实际框架重载见 `MECHANISMS.md`。

|正式对象|结果|
|---|---|
|源码|`client/Assets/Scripts/Systems/Battle/`，40份C#，UI6/VM6，其余系统根；准确的Entry/Fight命名保留|
|注册|FunctionSystem数字10011不变，ClassType=BattleSystem，旧类不存在|
|资源|`client/Assets/Data/Widgets/Battle/`；1016个迁移文件，518个原meta GUID保持|
|内容|原文件仅6份内容改变；Report职责提取，其余为严格类型/路径替换；其余1010份与开工捕获字节相同|
|配置|4份Excel、11项值，通过UnityCLI逐项dry-run再set、正式e2cs；49份运行bytes与实测候选完全相同|
|保存|Home/Task三键、deployment、lastFight、assemblies、个人钱包和收据契约保持|
|Inspector|新增原生WidgetSettings，仅在默认两程序集后增加已安装Oathx.Widget.Extension；未改框架/VM/Metadata|
|边界|Home/Explore/Hospital及两层Common源码内容不动；Inn共享资源路径联动，实际页面复验|

所有资源/源码目录和System文件均经UnityCLI调用AssetDatabase移动；部署预制28个字符串经正式modify修改，未写YAML/meta，新Legacy源码meta由Unity导入生成。历史源码快照、manifest、hash及原始CLI保持。部署安装器在Library生成路径适配材料副本，不改历史材料输入。当前ui-adaptation和dungeon-tax边界/预览等可复跑脚本已同步实际路径。

## 实现侧回归结果

|验证|原始证据（Library/GameCLI/BattleStructure/runtime-review）|
|---|---|
|当前Code/Architecture passed|本目录 `final-code.json`、`final-architecture.json`，source/policy hash对应当前源码|
|Unity编译/Console|`final-unity-compile.json`成功；最终error=0|
|System10011与三主Widget|`contracts.json`，实际BattleSystem active、旧类型不存在、无缺脚本/失效字符串|
|固定101001|`fixed101001-*`，真实地图/关卡行指针→集结→三路播放/Continue倍率→收据结算→回城|
|随机201001|`random-*`，原合法未改档中的发现实例→原入口→集结→播放→结算→回城，保存真实eventId/taxRate22，无补值/挑seed|
|部署/Swap/取消|`actual-deployment-*`、`after-real-swap.json`，原Home402指针、列表筛选、英雄125操作板/真实Swap、同attempt变化、GatherBack取消|
|旧报告|`legacy-format3-*`，历史rule2/format3原报告明确作为归档夹具，经真实Gather/播放/回城；另`old-report-json-capture.json`验证原format5的JSON/Capture等价|
|收据防重|`*-duplicate*.json`，固定及随机真实完成后，重复独立已完成报告，完整村庄不变|
|中断与迟到|`real-retired-owner-late-callbacks.json`，真实播放关闭/房间卸载，新B集结收到真实旧A的加载/关闭/完成回调后，B及完整村庄不变，再取消B|
|完整重启|`full-restart-*`，Stop→Play恢复独立测试检查点后，deployment/passedStages/fightReceipts/lastFight/assemblies相等，System和页面重开|
|Metadata/Inspector|`final-inspector-*`，三主Widget实选前后classGuid/字段type/组件目标不变，canonical hash保存；补齐设置后Console0|
|Inn必要关联|`inn-loaded-shared-icons.json`，实际打开旅店、读取共享英雄卡/图标和普通关页|

未重跑其他系统全矩阵：Home/Inn恢复/付费仲裁与Explore唯一状态源的代码字节不变，保留既有完整Inn证据，并以本轮依赖hash等价和资源联动复验支撑。静态架构检查不能完整覆盖反射、间接调用、生成代码/全部预处理分支，另实跑了反射装配、动态加载、原生对象身份和Runtime完成认证。不因此宣称重新完成探索。

## 已修问题及限制

首次openpyxl写Excel违反共享约定，已保留初次文件到Library，从本轮干净HEAD恢复4源表后，UnityCLI11次dry-run/正式set重做，再完整正式导出。`EXCEL-NATIVE-VALIDATION.json`证明49份运行bytes与实测候选相同；没有以说明代替纠正。migrate.py的正式写入入口也已改为UnityCLI，openpyxl仅读。原net8工具在本机仅.NET10时不启动，使用仅本进程DOTNET_ROLL_FORWARD=Major运行原工具。外部指针工具最初只按重复按钮名定位而拒绝，已按真实stage/member身份投递；原失败CLI保留。

原生Inspector实选产生的34条错误保存在 `runtime-console-before-final.json`。Git基线没有WidgetSettings，框架默认只有Assembly-CSharp/Oathx.Widget，既有部署VM已使用Fancy同步器；这是基线已有缺口，迁移的实际Inspector复验需要修复。使用既有WidgetSettings.Save原生保存Extension程序集配置，记录before/after数组，重选三主Widget、Metadata不变、完整重启和最终Console0，未改框架或扩成全工程绑定重构。

同步录制5段GameView，按原帧realtime间隔转码，没有加速或伪造时序。`MEDIA-INDEX.json`保存原帧/TSV/视频hash。analyze-video先scan聚合图及时间索引，再inspect固定战斗6.5–11秒的传送/黑场/加载窗口，可见门收拢、短黑场、三路淡入，之后技能/血条/结算/回程与业务快照吻合；代表固定、随机、部署/中断图未见迁移缺件或身份错位。

固定/随机等实际运行尺寸1080×1920。2400段在SetResolution前Begin，采集器沿开始时1080×1920缓冲缩放为720×1280；随后业务快照实际1080×2400、部署真实指针Y超过1920。该录像仅用于动态过程，不能当作原生2400像素几何证据，更不能把转码尺寸称为运行尺寸。本轮布局/安全区资产未改，几何依据为实际业务投影/指针和原资产等价；未逐像素精修或宣称重验所有中间尺寸。

## 原档与交审

提交前仅去除FightResolver.Legacy.cs提取块末尾多余空行，保留一个结尾换行；方法体/DTO不变。校验仅在该文件提取块的EOF边界允许这一变化，当前Code/Architecture快速重跑，旧报告以pre-eof前缀保留；业务、编译及原档证据按纯空白等价复用，未再进入Play。

EOF修正的首次检查重跑因GameCLI禁止覆盖既有输出而被EEXIST拒绝，误读旧passed报告的核验错误已纠正。失败stdout原样保留；确认旧报告与pre-eof副本完全相等后移除旧目标，正式命令重新生成当前报告，强制检查真实exit=0及passed，并将每条sources的raw SHA256逐项对照实际文件。结果见EOF-CHECK-SOURCE-AUDIT.json；没有手改任何正式检查报告的源哈希。

本轮最新native7/typed3在 `20261208-111959Z-user-protected` 双备份。测试检查点分开。结束按正常Return→等Runtime退出→恢复typed及完整namespace→Stop，两次逐值恢复成功；最终7项全等、无活动backup、Stopped/unpaused/Console0。canonical SHA256：`a653acdb0d3d6956ae4b9b879275261cb99a6e76880a0d768e8e85bb2bc9e6ca`，未用历史Inn档覆盖新进度。

`FINAL-CANDIDATE.json`冻结正式输入；`EVIDENCE-INDEX.json`列原始证据。当前为唯一实现子Agent的完整回归交付，独立最终审查由主会话签署。Unity独占已归还，无待修产品缺陷；未执行Git提交/推送，不启动下一系统。
