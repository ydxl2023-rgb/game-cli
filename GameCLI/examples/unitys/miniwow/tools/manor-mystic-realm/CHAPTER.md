# MW-049 章节、月影湖和英雄资源接续

2026-12-17。以下为开发和离线核对记录。独立验收、游戏内操作和录像由整体验收记录单列。目录相对 Miniwow。

## 配置与业务入口

- [conditions.csv](conditions.csv) 列出本次新增的 16 项。以 research/config-study/tables/tbchaptertask.json 的 TaskId 顺序为准，[chapter.py](chapter.py) 对 tbtask、tbguidetask、tbfeatureunlock、能力矩阵、Excel 和安装产物交叉核对。第 27 章八项后接第 28 章十项，NextChapterID 为 0，62811 至 62815 仍留在 Task 表。
- 原客户端 research/code-study/managed/decompiled/HotUpdate/Zombie/TaskProxy.cs 通过下发的 ChapterTasks、FinishedChapterTasks 和接收奖励通知维护状态。单机端继续由 TaskCollectionEntity.Restore 和 AdvanceCompletedChapter 恢复章节、保留旧收据与锻造基线，通过 VillageTaskObservations.ReportProgress 和 XPluginUtility.FireEvent 传递已经提交的绝对值。development 的 GamePlugin.ReadConfigFiles、TryGetExcelFields 及目标工程同名方法按 TextAsset 和 Excel 配置字段加载。沿用 e2cs 与现有 TaskProgressReported 类型，未刷新共享源码漂移基线。
- 原 UIManorMainView.RenderFuncBtn、OnClickFuncBtn 在右列第一格指向 ManorDungeonStartPage。原功能 1074 的条件是 62701，ShowPopup 为假。产品复用领地功能开放、原表功能 4、newterr_icon_11 与 UIManor 的监听注册和释放。引导 1071001、1059001 分别走主界面世界按钮、原右列、开始和选择页。后者含 0.8 秒等待。TaskGuideRunner 与 TaskFingerAction 继续负责等待及点击。原 ManorProxy.Register2Server(116017) 依赖缺失的服务端红点，没有本地公式。
- 62802 读取 BattleSystem 的 randomVictories 累计胜利。62809 的 TwoParamCondition(-1,0) 由 HomeVillageEntity.RecordManorGather 随到账计数写入 activeCounts，仅统计已派发任务。在途和 62702 的 lifetime 标记均不计入。62810 读取 MysticRealmCompleteStage 的 Param1 难度所对应的已完成层。
- tbguildlevel 的第 8 行要求通过 103004，花费 8000 金币，DeployHero 从 12 提升到 13。BattleDeploymentEntity.Capacity 和 FastDeploy 按村庄等级、当前资格、已持有英雄及资源状态选人。普通招募与英雄资源装配各自独立。

## 战斗前置

[lake_assets.py](lake_assets.py) 复用原包、Spine 几何测量与已有 Editor 原生制作流程。[lake_config.py](lake_config.py) 读取 tbbattle、tbmonster、tbmonstergroup、tbskillplay，生成 168 行增量。前三关沿用 map_16，第四至六关用 map_17。关卡 103002、103003、103005 由正常关卡选择进入。第 4 关发放 83005，区域 3 的 13→14 级消耗一份。203001、203004 为区域 3 对应品质 0 和 3 的副本，绑定 map_18。沿用上一批固定战斗的三队和原 WaveRule 最低怪数投影，缺失服务端的随机抽取没有用测试指定胜负替代。[verify_lake.py](verify_lake.py) 回读八场引用、怪物骨骼、播放与奖励，保留 [lake-assets.json](lake-assets.json) 的场景身份。

## 英雄原件与原生挂载

确认开放全英雄后，[roster_recover.py](roster_recover.py) 使用 DefaultPackage_106.202611191278.bytes 和项目原包恢复器，核包长、MD5、CRC。按 tbhero.FightModel 定位原始 GameObject、Transform、MeshRenderer 与 Text、hit_1、hit_2、hit_3。[roster_evidence.py](roster_evidence.py) 逐一比对本地 57 个原生骨骼、Spine 二进制、统一换行后的 atlas、原图 RGBA 像素和缩放，详见 [hero-sources.json](hero-sources.json)。复用已有 FirstBattle、Town/Spine、Explore/Models 资源。头图和品质框复用原 HeroHead 蒙版与图集裁切偏移，半身、全身、卡面及条带使用已安装的原图。

首个缺口 132 已在第 13 名可招募英雄接入时完成，沿用 owned-deployment 的历史输入。全量增量另由 [roster_all.py](roster_all.py) 按剩余 43 个身份生成 deployment、四张表和原生挂载输入，保留历史检查点。世界 ActorID 与镇内出生和返回坐标为本地场景编排，Unity NavMesh 校验真实可达位置。MiniwowHeroResourcesSetup.Build 复用配置身份挂载村庄、探索派遣、服务锚点、招募、部署、地图、战斗和结算页。普通战斗和竞技场共用英雄原件及 [hero_media.py](hero_media.py) 输出的播放与音频。正式加载的 57 名英雄仍需实际持有和满足上阵条件。

原生读回见 [hero-bindings.json](hero-bindings.json)。[verify_roster.py](verify_roster.py) 逐一对照 UIFight、UIBattleEntry、UIHero、UIRecruitCall、UIHeroReward 的 57 个身份与所属原骨骼 GUID，并查验部署图、世界主角与 56 个可招募角色及三套服务绑定。第一次导航检查发现 175 的镇内出生点超出可用区域，末两排 11 个角色统一内移到已验证的街道空隙，重新导表后原生导航与挂载读回通过。

## 数据链与验证范围

- [restore/result.txt](restore/result.txt) 通过实际 TaskCollectionEntity 和 TaskEntity 在内存 PlayerPrefs 边界核对四份历史检查点。旧第 26 章末档保留 185 项并发 8 项，三份第 27 章旧档分别保留 62702 进行中、待领、已领，再补齐 6 项。二次恢复未重复写入。
- [route049.py](route049.py) 校验 MW055-R10 的 34 个链接，接上一批隔离辅助副本，再核 Manor-R1、R2、R3、R4 分别 23、36、25、11 个检查点。R2 从 R1/00004，R3 从 R2/00017，R4 从 R3/00009 另开。主链使用 R3/00025，原 SHA256 为 6b72ecb7200a5f16554fa8d8b9c4864745f848f9fcdc4bb2fb9bb4d8fdccd285。R3 与 R4 都已领 62702，有两次历史到账、28 次真实普通招募记录及十次历史副本胜利。R3 的领地等级是 2，R4 为 1。无未结付费战斗、挂售或在途领地采集。英雄 138 保留医院等待 phase 1、waitReason 4，未删除未收费的旧 101002 教程集结记录。
- 已起跑的隔离副本在当时 12 名持有且双就绪的基础上补 132，并补 76025×72、76026×10、76027×10、76028×10。输出 SHA256 为 468f0386fd8549fa922ea67c60cfa89c16d7b1149712ad8d5510956a52b9d0d3。全量开放后原链按旧哈希续跑，新分支 --fresh 仅补上述材料。未设置任务、编队、穿戴、地图、战果、血量、工人、时间、收据或任何进度。
- 该链属于辅助验证，历史真实事件可核累计条件，不据此推断自然掉率、招募概率或资源产速。执行沿用 continuous-01-14/preflight_chain.execute 的当前用户保护、录制、逐步事务、故障捕获与 finally 恢复流程。实际输入只由 Unity 操作者发出。

