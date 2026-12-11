# 第二章开发中独立静态复核

2026-12-03。候选尚未冻结；本记录不是最终签收。验收者未修改产品代码、源表或Unity资产，未运行Play。根实施者提供的实际流程证据仅用来定位，不替代独立验收。

## R01：旧山道换位分支不可达（P2，已退回开发）

文件：`client/Assets/Scripts/Systems/BattleEntry/BattleDeploymentEntity.cs`，方法`Swap`。复核时第56行前置条件包含`inputs == null`并直接返回null，而第63行新加入的assembly-only逻辑又以`inputs == null`为入口。这使该分支永远无法执行。

101002的`BattleEntryEntity.Gather`按本章设计仅创建集结报告，没有战斗计算`inputs`。因此其正常集结换位请求会被拒绝，原可见换位控制无业务效果。开发者已收到原条件与复现输入，并确认将移除过早拒绝并自测实际换位。修复完成仍需在冻结候选独立复验，不能用静态改动替代实际换位/次数/模型对应证据。

## 已核对的事务与边界

- 医院沿用`HomeScene.CalculateHospitalRoute`，可选guide身份通过`HospitalNavigationRequested`、`HomeHospitalArrived`传递；取消保持原guide对象识别。
- 医院收入在实际范围进入或有效医院到达时捕获amount，HospitalSystem持有请求对象身份。UI原五币在0.1秒间隔开始，0.5秒到达源请求回调，0.75秒结束表现；成功/取消通过同一请求身份回传。
- `ReceiveHospitalIncome`重查可用性与非空amount，将金币加amount、待收减amount、累计收款+1放在同一次村庄Commit。期间新增收入不会因清零而丢失；实际中断、新收入与恢复仍待运行验证。
- `RecruitEntity.Call`重查任务、前置领取、免费与常规计数、候选集合和139已有状态；扣81001、139所有权、累计1、pendingCall和完成回执由同一候选Commit。免费接收使用不同路径且未增加regularCount。
- `ReportProgress`使用具体taskId报告对话/招募，并由原任务领奖链处理奖励。第二章Fracture成本配置为0以兼容首章本地已消费83010，原3032不发新83010；原type2碎裂不播放首章视频。
- `BattleEntryEntity.Gather`为101002构造无战斗actions的三路报告。`FightRuntime`由实际ready回调发`BattleAssemblyReady`，System同时核对当前runtime引用，实体按attemptId保存独立assemblies集合。assemblyOnly阻止进入OpenRooms；集结不调用SettleFight、不增加通关或战斗奖励。
- 源表及生成数据中章节2的NextChapterID为3，章节3的后继为0；既有`AdvanceCompletedChapter`仍要求本章全部任务已领奖，沿用`OpenChapter`与原存储。

这些为当前源码机制核对，不标成运行passed。非法请求、重复回调、Stop→Play、旧档与自然新档仍按专项方案执行。

## 原候选角色可见性补证

开发当前截图显示三候选姓名和底座可见而角色体型缺失，开发者正在修复。独立静态读取同版三英雄分包，原FightPrefab的SkeletonAnimation.initialSkinName均为空、flip均false、timeScale1；SkeletonData.scale均0.01，没有特殊skin遗漏证据。原root/visual缩放均1；139视觉y=-0.085，143视觉y=-0.032，127视觉原点。

完整原参数为`research/chapter-two-original/hero-call-native-prefabs.json`。原UICallHeroSpine.Load使用FightModel原prefab、wrapper坐标换算和idle。目标Spine SkeletonGraphic.UpdateMeshSingleCanvasRenderer已按canvas.referencePixelsPerUnit放大mesh，制作端原本再乘95是需要开发核验的额外倍率；该结论仅指出确定存在的两次换算，实际不可见根因须由开发观测mesh bounds和真实画面确认。

原HeroCall结果的动画分支、门遮罩与三候选显示gear也需在冻结后的实际图像中逐项核对。源客户端存在HeroCalling三候选轮转表现及直接结果两种响应路径，不从原表字段自行声称完整服务器返回时序。

## 下一步

收到修复后的冻结候选、配置/资源来源、工程检查及当前ChapterTwo存档保护记录后，再与开发串行移交Unity。独立验收必须从新档自然跑首章至第二章，并执行29项required矩阵；当前开发侧已跑通不作为这些用例的独立通过证据。
