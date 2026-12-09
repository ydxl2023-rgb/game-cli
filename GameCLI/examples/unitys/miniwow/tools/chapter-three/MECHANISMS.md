# 村庄升级与第三章实施依据

2026-12-05。范围为 MW-058 与 MW-027；执行及独立结论以交付、验收报告为准。未运行原作线上服务，原作依据为保留哈希的反编译方法、解码配置与原 FGUI 组件。

|实际核对方法|原机制|本次目标处理|
|---|---|---|
|Zombie/PlayerProxy.IsMeetCondition 单项/列表|ChapterTask查已完成章任务，PassedBoss查passedFixBoss；列表AND|沿用已批准的本地Claimed收据语义；Boss直接读HomeVillageSave.passedStages，不另存胜利集合|
|PlayerProxy.RequestGuildLevelUpgrade|成功ack更新guildLevel，回调刷新并通知；错误不改等级|复用HomeVillageEntity.UpgradeSettlement的Snapshot→扣费/等级→Commit，无服务器/SDK/统计接入|
|UIGuildMainView.Refresh/OnClickUpgradeBtn|当前Icons作预告，下一等级条件/费用；成功刷新并开GuildUpgradePage|保留现有主页面，仅补成功结果与当前规范的打开/关闭清理；原预告不等同税收/英雄等级实现|
|UIGuildUpgradeView.OnInitialize/OnShow/CloseView|新级rank/level、上一等级Icons、当前UnlockDesc；BlurBG点击关闭|Home所属Widget/VM；2/3级UnlockDesc原为空；关闭结果保留主晋升页|
|HomeVillageEntity.SettleFight|真实胜利、首次奖励、attempt收据及passedStages同一Commit|升级只读既有通关事实；选择/集结/失败不满足；不改结算时点/公式/奖励|
|HomeVillageRuntime.ReportProgress|Home就绪及村庄变更回报绝对GuildLevelTo|复用12月5日修复，无60325分支，不重复升级/扣费或自动领奖|
|BattleDeploymentEntity.Capacity|按当前settlementLevel查HomeSettlement.DeployHero|真实4→6；3级规则专项7；不从页面槽位推算归属或容量|
|TaskCollectionEntity.AdvanceCompletedChapter/OpenChapter|当前chapterTasks全Claimed后按NextChapterID派发；副任务独立|源Excel仅TaskChapter!D6由0→4；不改TaskCollection/TaskSystem运行时代码|
|TaskSystem.InstallTasks/OnClaim|恢复和成功领取后均推进并保存/清理引导|旧全领章3档自然恢复章4，不重发旧奖励，不接4→5|

2级要求60220已领、70001×1100、DeployHero6；3级要求PassedBoss101003、70001×3000、DeployHero7；1级容量4。39行配置不表示39级业务全部实现。3级成功仅声明规则夹具，不宣称自然通关101003或第五章。

原PlayerProxy实际恢复方法为RequestData成功ack赋guildLevel；原TaskProxy.RequestTaskInit恢复chapter及finishedTaskIds，OnChapterInfoUpdateNotice接服务器新章，TaskReceiveRequest成功ack再通知奖励展示。因此本地NextChapterID/全Claimed推进属于已批准离线适配，不能冒称获得了原服务器派章算法；本批仅接通已有本地机制的3→4配置。

已读目标UISystem的OpenWidget<T>(Action<T>, Transform=null)、NotifyOpenWidget、LoadAsyncWidget两重载、CloseWidget(Type[])、CloseWidget(Type)、FinalizeCloseWidget及XPluginUtility.FireEvent<T>。Open先Active再回调；Type关闭移除loadingMap所有权，迟到回调不创建旧页面。cache=false关闭Unref/Destroy；数组complete只表示逐项发出关闭。Home统一清理两页，不增业务generation/VM缓存；FireEvent沿用同步派发。

源码漂移检查stale，559索引文件/196变化，未刷新基线。共享FRAMEWORK中“业务页面另用代次过滤”的过期结论已更新；只对本批实际方法负责，不将索引统计当作全源码阅读。

`presentation-source/original-components.json`保留原Main/GuildUpgradePage、BlurBlackBG、RewardPanel、FunctionLabel_2等解码结构/in过渡及包哈希，解码复用既有decode_ui.py。独立素材来源及哈希见result-imports.json，无整屏覆盖。当前UnityCLI BuildNode/ApplyRect使用全局文档坐标；保留的父局部来源先派生global输入。UGUI、Metadata、animator均dry-run后正式写入，原生后处理保留GUID；既有主晋升页未整体重建。

FunctionLabel_2原文字#FFF7E8，n11/common_bg_5原底色#0E0A09，首跑漏染按原数据修正。背景黑alpha.8，装饰禁射线，仅ResultCloseClick关闭。1080×1920/MatchWidth0、根stretch、内容中心锚点、提示底边关系；端点/安全区真实点击与中间尺寸交R核验。

原in转原生Open，背景10秒/星点1秒独立旋转；writeDefaultValues=false避免嵌套Animator覆盖入场alpha/scale。曲线为120Hz加原边界的确定性本地近似，不冒称FGUI插值字节一致。键时间按float32去重并重算斜率；只删除严格共线/同Hermite斜率的冗余键。通过UnityCLI animator import-json制作，不手写YAML。

沿用已签v3战斗、招募143/127/139及重复碎片规则，首通与任务奖分账，不调随机种子。原累计1只再成功2次；81001仅来自真实首通/任务奖。未加税收、高级建筑、随机副本或第四章业务。

最新policy12暴露历史格式错误，本次19文件仅空白/成员顺序/构造参数语义改名，无公式、分支或奖励token变化。A逐token比较19/19，R另独立复核。正式全项目检查151手写文件，0error、7review须人工核实，不表述为零提示。源Excel仅接3→4，语言表重导无语义变化。

候选01独立验收发现D01：FightAction构造参数名也是Newtonsoft反序列化契约，机械改名虽保持直接构造表达式，却使FightReport.Capture的JSON往返丢失动作字段。此前token核对不能证明反射/序列化名字契约兼容，该结论的适用范围据此收窄。必须修复显式映射并增加独立JSON往返回归，再用新候选重走自然章链；候选01前缀不拼接为最终C08。

候选02为八个构造参数增加JsonProperty(nameof(对应只读属性))。已读目标Newtonsoft13的CreateConstructorParameters/CreatePropertyFromConstructorParameter/SetPropertySettingsFromAttributes实际IL，Parameter上的JsonProperty指定原JSON键。A隔离完整源码编译验证旧真实56动作/448字段及最新用户整档；数字按实际声明类型严格比较，float32不使用epsilon。原raw字节/hash保持，未将.NET10与Unity Mono的浮点文本格式差异冒称字节相等；最终正式程序集仍由R独立S01验证。

候选01还发现D02：结果加载中Return后，主页面动态rank图的迟到SyncSprite回调访问已销毁Image。已读目标与development的同一SyncSprite.Sync/UnSync、UIResourceManager.BeginLoad/CompleteLoad/Notify和UISystem关闭链；原SyncSprite.UnSync为空，资源管理器拥有共享缓存及回调。仅在Miniwow独立包快照的原回调中用Unity对象存活检查后赋图，不新增取消代次/加载器/资源缓存，不修改development。有效图显示和加载中退出由R按影响复验。

R已在候选02独立关闭D01/D02：两组不同动作、完整Report、旧v2战报56×8字段及用户原档均保持；真实加载中Return后所有页面/请求释放、原Play即时与延后Console0。候选02完整自然章链通过，保留为该候选结果。

候选03补D03原条件显示。已读PlayerProxy.GetConditionDesc(PassedBoss)，原句为SceneName+BattleName+“通关”。源HomeSettlement追加Q/17的RequiredBossConditionTextID，39行映射，37条完整原句由CommonText309400～309436提供；旧309158保留，不修改propTask或新增BattleEntry。3级条件为“霍尔山3.碎石坡通关”，成功3级后的4级条件为“霍尔山4.林间岔路通关”。不将未来等级名称数据等同于未来业务已实现。

该列结构扩展复用已签的tools/multi-party-battle/INTEGRATION.md第11行与configure.py.extend_schema：原生Excel接口不能定位缺失列，仅追加说明/字段/类型三格并断言每个既有cell不变，保留staged/backup/hash；39映射和37文案业务值仍逐项UnityCLI dry-run/write。不冒称CLI原生支持加列。正式e2cs导表后逐项核39/37原数据与全部语言解析。最终候选03仍须R重新连续60321→60432/完整重启，不用候选02前缀替代。

开发自测从原60321字节完成对话/升级/两抽/101002首胜；观察器Rect循环序列化、漏关真实锁定提示均保留为工具失败。最终C08必须由R在同一冻结候选从60321独立连续完成。

唯一用户保护记录`client/Library/GameCLI/ChapterThree/20261205-164941-current-user-protection/protection.json`，SHA256 `d4124b2ee1e19042762e967f25a19c1e400d325cdc50efd7725ea03028feac05`。保留开工Play实态、typed、完整native namespace、返登后typed与Stop后双备份；不以历史档覆盖该档。
