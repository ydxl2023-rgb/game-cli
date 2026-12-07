# 新手池概率展示补丁

2026-12-07，A隔离准备，未修改正式Assets、未操作Unity、用户档、Git提交或数据库。补丁只涉及4个现有C#文件，原生预制保存和编译由M统一执行。

读取项目AGENTS、Miniwow Skill、共享development-rules、development README/CONFIGURATION/SYSTEMS/FRAMEWORK、Oathx索引与Entity/Widget/Widget Extension Skills。development漂移仍stale559，未刷新基线；相关结论依据下述实际方法纠正，不把索引当全文审计。

|原方法／输入／状态／提交|目标既有机制|沿用与必要差异|
|---|---|---|
|HeroProxy.UpdateCallPool把服务端权重归一为Math.Round(weight/total*10000)的整数basis points；RequestCallHero消费ack结果与新池|M的RecruitEntity.GetCallProbability(saved,step,heroId)，仅返回实际有效池0..1概率|UI不复制过滤或抽签规则；取得fraction后按同一basis-point四舍五入和F2显示。不能凭原客户端推导后两名固定先后|
|UIHeroCallMainView.Refresh逐卡设置probability；UICallHeroSpine.probability>0显示value/100f:F2%，=0转callCtrl1|UIRecruitCall.Invalidate→VMRecruitCall→SyncText及Metadata|复用现有三个原probTxt文字节点。目标没有已恢复的FGUI call控制器，零概率明确显示0.00%，不声称还原原控制器切页。无新布局、图形、价格或成功反馈|
|原结果确认后Refresh更新候选|RecruitSystem.OnCallOpened／OnCall／OnCallResultClose的三处既有Invalidate|三处均传原已有RecruitEntity局部变量；每次展示都取当前村庄快照与实体概率，不缓存另一套池状态|
|Metadata按[Binding]字段序和节点语义名生成；SyncText.Sync把VM值写入已有Text|目标WidgetMetadataPrefabGenerator.Generate(path,ui,vm,dryRun)与PrefabUtility Load/Save/Unload|只追加3个VM字段，原26字段顺序不变。既有MiniwowChapterSetup增加显式公开作者，不加轮询器。原三节点保留对象身份/字体/RectTransform/层级，只改语义名供正式Metadata绑定；不手写YAML、生成VM或metadata|

实际读了目标UIWidget/Metadata/SyncText和WidgetMetadataPrefabGenerator.Generate重载及三处调用、现预制三个原probTxt；原显示顺序来自RecruitHero配置原顺序143/127/139，既有头像和名字顺序不改变。

追加原零状态精确查证：`tools/chapter-two/source-controller-states.json`中原UICallHeroSpine的controller1=call，probTxt仅page0；page1显示n20（common_bg_4，x72/y−6，80×80）及n21（common_icon_4_0，x91/y11，47×39）。旧design.py固定call0并在flatten过滤了这两个原勾角标节点，正式预制中不存在可直接切换的零状态节点。本最小补丁未擅自重建六个图节点，仅显式0.00%，这属于原zero表现缺口，已交M决定，不能描述为原callCtrl=1完整复刻。源/目标实际阅读哈希见REVIEWED-SOURCE-HASHES.json。

## M集成与制作

1. 在GameCLI目录执行 `git apply --check --ignore-space-change examples/unitys/miniwow/tools/recruit-starter-fix/a/probability-display.patch`，再以同路径最小合入；不能复制candidate整文件覆盖正式代码。
2. 确保M的 `RecruitEntity.GetCallProbability(HomeVillageSave, Config.RecruitStep, int)` 已存在，返回0..1。Unity正式编译会通过既有SourceGenerator产生追加VM属性，不手写生成文件。
3. 在 `examples/unitys/miniwow/client`保持Stopped，复用现MiniwowChapterSetup.Poll。安装版CLI call只支持Play，最初建议的直接call命令不可执行，M已纠正并留存工具失败。先提交计划：

```powershell
Set-Content ../tools/chapter-two/install.request call-probabilities-plan
```

等待`install-result.json`匹配该operation且ok=true，核对并保存details后，才向同一request写`call-probabilities`；同样等待匹配operation与ok，再采32项绑定结果。不得同时写两条请求或在Play改资产。最终还需合入[零态增量](ZERO-STATE.md)，取代本页最初0.00%的临时表现。

apply内部在保存同一prefab的三个语义别名后，调用正式Metadata `Generate(...true)` 再 `Generate(...false)`，两者ok才成功；不修改其他prefab、场景或资源。重新导出旧UGUI页面后同样需要重跑本窄绑定命令。

## 验证与限制

`prepare_probability_patch.py`只写a/candidate及patch/index；git apply --check已通过，未声称正式合入、Unity编译或运行通过。SOURCE-HASHES记录4个原文件与隔离候选SHA。

M/R需检查原三文字RectTransform、字体及预制GUID不变；Metadata旧字段/指针/结果保持正确且追加FirstProbability/SecondProbability/ThirdProbability各唯一一个Text；动态首139100%、两未取各50%、只缺127100%、齐后各33.33%。完整sum99.99%来自原basis-point舍入，不是抽取遗漏。核对结果确认、关页/重开、重启后的概率与同次业务池一致，确认原招募动画继续用已提交结果播放。代码检查、Unity编译、Console、原生Inspector与真实点击/录屏结论由M/R另交，不以本静态patch检查替代。
