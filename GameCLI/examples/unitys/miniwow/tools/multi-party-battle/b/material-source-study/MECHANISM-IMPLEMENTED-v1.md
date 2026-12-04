# 10010 已授权最小实现：隔离候选 v1

用户已批准本地最小激活规则。此目录早期 `TASK10010-MINIMAL-PROPOSAL.md` 保留为提案历史；当前交付是 `construction-task-v1.patch`，并非已集成或独立验收通过。M统一配置、资产和公共代码集成，R独占Unity期间B没有运行Editor、Play、生成或导入，也没有写主工程Assets/config。

## 原作实际调用链与本次沿用

- 原`TaskProxy.RequestTaskInit:399`接收server chapter/unlock/order/preview/side任务列表；`OnTaskListUpdateNotice:187 → UpdateTask:192`按服务器TaskMeta的id/type/status替换、加入和通知；`OnTaskDeleteNotice:324`按服务器删除通知清理对应集合。当前本地反编译HotUpdate目录未检出TaskModule实现；不能把该名称当作已读源码，更不能推导原服务端10010的派发时刻或客户端权威条件计算。文件SHA在`source-and-target-evidence.json`及补充哈希中，原资源版本由CommonIcon台账核对为`DefaultPackage_106.202611191278`。
- 原`UIOrderTaskView.OnInitialize:58`分别绑定Accept/Doing/Commit/Close，Commit携带真实`orderTaskData.id`到`TaskProxy.TaskReceiveRequest`；Refresh按NotAccept/Unfinished/CanReceive控制按钮与实际奖励列表。`TaskProxy.RequestTaskAccept:459`发送taskId，仅CatchError处理ack，未本地假设接取成功。原`UIChapterTaskView.OnRenderTaskItem:76`按真实meta.status绑定/清空领取回调，`OnClickReceiveBtn:118`提交所呈现CfgTask.TaskID。关闭仅CloseView，不发领取或奖励请求。
- 原`TaskProxy.TaskReceiveRequest:138`发送ids，成功ack才呈现实际`ack.itemList`；Popup/Scene/Backpack不同展示分支不改变领取身份。失败不进入ShowRewards。任务后续状态仍由前述UpdateTask通知更新；不能把ShowRewards当作发奖权威，原重复领取拒绝及奖励事务服务端实现不可见。
- 原`tbtask10010`确证条件`BuildingUpLevelTo60002>=1`、完整奖励`76002×10+81005×100`。已存在本地Task定义，复用实际TaskEntity.Apply/Claim与TaskCollection.Dispatch/Save/Restore，不复制代理单例、协议、反编译工程或新建任务系统。明确差异仅为用户批准的本地派发、真实建筑绝对观察、现HUD手领、本地原子奖励/收据。
- 原`TaskProxy.GetTaskName:380`本就经`UIUtils.Language(cfg.TaskName)`解析名字。本地10010 Name/Description为已有语言112235031。`UIHome`新增名字解析窄hunk，保持普通章节3-4原样；不新增近似翻译。
- 81005原CfgItem为会长经验，`NoEffect`、`AutoUse=false`。实际`ItemProxy.RequestData/SetItemNum`以服务端计数写ItemData；`IsUsableItem:259`仅接受RandomEffect/ChoiceChestEffect。没有据此发明XP换算或成长规则。用户批准本批完整100单位计入现通用库存并使用原名字/图标，不能声称会长成长已实现。

## 本地真实输入、变更时点与失败清理

|路径|实际校验/时序|状态变更、取消与恢复|
|---|---|---|
|真实Repair成功|现`ExecuteBlacksmith`对Detached save调用实体，result0才Commit并Cancel选中项；System仅result0触发HomeVillageChanged|原成本/建筑提交完成后，既有OnVillageChanged→ReportProgress调用新窄观察；没有提前发奖。|
|新观察`BlacksmithEntity.GetConstructionTask`|原IsAvailable仍仅60329已领；真实BuildingEntity.Level>=1；ConstructionTaskID来自M源字段；条件类型/Param1/FinishValue与建筑不一致明确异常|locked/level0返回null，System不派发。没有设置关卡/建筑/领取状态，没有更改修复成本。|
|派发与观察|现真实`XPluginUtility.FireEvent<T>`即时派发，PostEvent入队；先Fire TaskDispatchRequested，再Fire配置条件及真实等级|Dispatch按任务ID幂等，Save后Post TaskChanged；重复Apply绝对值不增，不产生无限回路。用taskId限制这次观察，不误完成其他任务。|
|旧已修复档|既有OpenBlacksmith在原60329访问校验之后调用ReportProgress；OnVillageChanged/TaskChanged也重放|未派发10010幂等补派；原Active/Completed/Claimed实例保留，不覆盖旧收据。锁定档即使异常存有level1也不派发。|
|手领|TaskCollection同一GetTrackedTask供Home刷新与HomeSystem.OnVillageAction取实际ID|chapter Completed优先→已派发side Completed按ID稳定选择→原chapter Active；side不进入chapterTasks、不开新章。当前只新增10010派发者，不增加完整委托页面或接取流程。|
|重复/失败领取|TaskEntity拒绝NotCompleted/AlreadyClaimed/InProgress；缺receiver、receiver拒绝/异常均保持Completed|现HomeVillageEntity.Grant在Detached inventory中加完整两奖及receipt后一次Commit；Task保存Claimed在后，崩溃间隙靠现经济receipt再次Grant时去重。本次没有平行收据。|
|取消/退出|Repair失败不Commit，不触发HomeVillageChanged；Cancel仅清临时选择；原HomeSessionClosing/OnDetive清Blacksmith页和订阅|退出不领取、不撤销已Commit建筑或奖励；重开由上面真实状态恢复。Task/奖励展示协程取消沿原任务/页面所有权清理；本次未新增异步句柄。|

实际framework重载已重读目标`XPluginManager.FireEvent<T>`、`XPluginUtility.FireEvent<T>/PostEvent<T>/DispatchEvents`，没有直接dispatcher入口或新队列。development索引复核为stale、559文件/196变化，原始`source-drift-current.json`保留；未仅刷新基线。与本改动相关的实际target Task/Blacksmith/HUD方法已逐项读证，不把索引作为全量源码审阅。

## 验证与集成门槛

- `task-contract-check/raw.txt`：两组21/21，编译的是实际TaskEntity、已修改TaskCollection及实际生成Task配置/枚举。工具仅替代PlayerPrefs/XEntity分配/receiver接口；其中receiverreceipt模拟接口合同，不冒充真实HomeVillage/Unity事务验收。
- 两组覆盖：新派发、错误建筑/零级、绝对幂等、显示/claim同一side身份、缺receiver/拒绝/异常、完整双奖、重复领取、重启、chapter优先及不推进chapter；第二组包含高等级旧观察、两个独立收据与经济已提交但任务尚未保存的恢复合同。
- 当前main上`git apply --check construction-task-v1.patch`通过；隔离四文件`git diff --check`通过。尚未对新Blacksmith字段进行全量编译：等M正式源表导出，未手改生成类、未加入shim/fallback。
- 资源请求在`resource-request-v1.json`：76002原/现PNG同SHA且现GUID明确；81005原FGUI/源包/manifest/PNG参数齐全，GUID仅能在M原生导入后补录。M须导表、原生导入并调用已有`MiniwowStoryDetailsSetup.RefreshRewardItems`，再冻结候选清单。
- R仍须实跑合法101002胜利→60329手领→修复/10010手领→真实双英雄合法装备→多人101002胜利→回城→重启；失败、旧档、重复收据及UI两尺寸由R按新增delta独立验收。本报告的21个工具断言不增加最终33项真实通过数。
