# Miniwow 五类重构独立最终审查

日期：2026-12-09。基线：`304e87f3`。实现由独立上下文的 subagent 完成，主 agent 负责审查、退回缺陷和独立验证；主审没有代改生产代码。对应开发说明为同目录 `2026-12-09-presentation-ownership-refactor-delivery.md`。

## 审查结论

五类整体重构的生产实现通过本轮审查。职责拆分、资产迁移和实际运行行为一致，没有发现仍阻塞本次交付的生产缺陷。结果保留在工作区，未提交或推送 Git。

新增六个运行时类：BattleGatheringView、BattleFightHud、BattleOutcomeView、BattleLaneEffects、HomeSceneInput、HomeResidentGuide。分别拥有集结、战场 HUD、结果、特效、主城输入和任务导航握手。复用 HomeSceneCamera、ShopEntity、RecruitEntity；HomeSystem 继续统一编排，HomeVillageEntity 继续拥有存档、原子交易和提交。

优化限于已定位的逐帧 Lane LINQ 清扫、同次 Home 刷新重复快照和资格查询的整档复制。没有新增通用恢复阶段、generation/ready 镜像或无消费者字段。没有用行数减少证明设计，也没有未测量的 GC/CPU 性能结论。

## 独立代码与架构检查

主审证据根目录为 `examples/unitys/miniwow/.ai-debug/five-class-refactor-review-20261209/`；实现原始证据在仓库根 `.ai-debug/five-class-implementation-20261209/`。两者分开保存。CLI 原始 stdout/stderr、失败尝试和最终输出均保留。

|检查|结果与实际边界|
|---|---|
|全项目代码、Battle、Home|通过，分别226、47、44个实际源码；0 error，原有人工 review 项保留。policy `oathx-code/13`。`final01/` 保存原输出及哈希审计|
|架构|通过，277源码、12系统；检查运行时依赖与框架使用，不声称覆盖全部动态行为|
|独立规则回归|链接当前 Shop/Recruit/Guide 源码及提取的原/现聚合入口，648种购物边界、2720项断言通过。覆盖结果/状态/失败、Snapshot/Commit 次数、招募确认顺序和导航握手；配置、持久化、事件及 Runtime 为明确隔离替身，不冒充 Unity 测试|
|原/现源码语义比较|198个原方法参与迁移比较；24个关键方法中22个 token 相同。Lane.Apply 的差异仅将碎片表现交给 Effects；FightRuntime 卸载差异为完整 Passage.Close，均手工核读。Snapshot/Commit、结算/随机报告、收据等关键逻辑保留|
|外部工具|21份外部工具/验收 observer 使用实际 Unity C# 编译器和当前程序集独立复编，0错误。初次发现旧类型/旧入口错误，退回实现者修复后复编；失败原输出保留|
|新增 Editor 类|文档、成员顺序、空行、列宽等实际规范错误均修复。剩余4个 OX027 为固定编辑资产路径，1个 OX015 为固定迁移清单定位，按工具作用域人工判 N/A；未修改检测器或拆字符串规避|

审查退回并复核的实际问题包括：资源刷新放错 Entity、部分初始化释放空引用、逐帧重复组件查询、迁移覆盖已有目标值、场景跨根引用定位、外部 observer 过期类型、奖励美术库与可见槽数量混淆，以及 Editor 规范错误。它们由实现者修复。

## 资产迁移与来源重建

四个目标为 UIFight、map_0、map_11、Home。manifest 保留155条原始映射，其中12条已证明没有消费而退休，143条有效目标语义保持一致。旧父序列化字段已移除，没有为迁移留下兼容字段。原资产/脚本 GUID、双项目 ID 保留，结构模板 UIBattlePassage 字节不变。

实现者在原生副本中移除新组件/重建整个 Fight overlay，经实际 Passage/Party/Member/Boss/Route、Fixed/Pool/Hero/Dungeon 制作链生成，Home 重走 Town/Player/Hospital/Camera 绑定。主审检查实际重建入口和原始结果：四资产11/11/111/10字段全部通过，临时输出原生删除，生产 Verify 通过，再次 Apply 的 changedAssets=0。这不是仅复制最终字段后自比。

独立身份检查最初在最终 ForceReserialize 后失败：UIFight 少18个旧 fileID。逐项证明确认为无引用的 `stripped` 嵌套引用代理，其原唯一引用均来自 retired 的 gatherRoles/bossFills/resultRoles/resultProfessionCells；真实源组件仍存在，源模板未变，全 Assets 场景/Prefab/asset 当前引用为0。因此接受原生清理，并保留失败报告与逐对象证据，不宣称所有旧 fileID 都保留。其余原对象类型/身份保持，新增只有3+1+1+1个 MonoBehaviour。

证据：`asset-identity-audit-before-proxy-review.json`、`removed-object-proof.json`、`removed-object-current-references.txt`、最终 `asset-identity-audit.json`；实现端 `native-source-rebuild.json`、`native-final-idempotent-apply.json`。

主审在全部原生回归和最终编译后，再独立请求原生 Verify：四资产 verified=true、missingScripts=0，证据 `native/migration-final-independent.json`。返回 fields 为原清单计数，包含已退休项；有效字段仍为143。

## 独立原生流程检查

主审使用明确的 Miniwow 项目路径，经 UnityCLI 操作原生 Editor。开始前备份3项原始存档，使用隔离前置条件，不拿玩家进度做回归。编辑器原现场的 App 未正常启动；在 Play Mode 从磁盘加载 App 并聚焦 Game View 后正常启动，保留编辑模式未保存现场。最初未就绪调用和过早点击被保留，未当作产品失败或通过证据。

|实际操作|独立观察|
|---|---|
|真实登录按钮→HomeReady|场景就绪、输入恢复；VerifyRules、VerifyPointerCapture、VerifyCancellation 均 true|
|地图→关卡→集结→出发|实际指针 raycast/点击，集结角色出现后经原转场到三路；未直接调用 Finish 或跳过播放|
|首关自然战斗与倍速|实际 ContinueClick 从1切2，当前演员和效果速度一致；三路自然完成，参与者1/2/3最终生命为65/58/44|
|活的结果页奖励审计|AuditRewards 的 ok=true、errors空；图标/卡片归属/数量与已提交奖励一致：大哨子3。开发端关闭后误调用的 false 已由本次正确时序检查收口|
|结果关闭|三个旧房间销毁，liveRooms为空，主城输入恢复|
|第二次真实入战，中途关闭|关闭时15个存活 Tween 全部同步停止，12条血条解绑并关闭；随后三个房间全部销毁，输入恢复，没有等待自然战斗结束|
|退出登录与存档恢复|3项存档逐值等于主审备份，也等于实施前原始备份；Console error总数0，最后停止 Play Mode|

原始独立证据在 `native/`，汇总 `native/independent-results.json`。没有把这些探针调用等同于人工触屏或设备验收。

另独立复算实现端同一真实六人 format5 冻结报告的1×/2×原生追踪：3621/1740帧，三路完整游标边界覆盖25/18/20次，按每个动作效果推导的首个可观察 HP 全部匹配；最终六人 HP 相同。粒子最大11、source弹道最大2；路 outcomeReady 早于 finished，未混淆结果与离场完成。证据 `native-trace-audit.json`。该逐帧 JSON 采集不是性能测量。

旧档与当前档检查包括真实旧版战报、缺 inn/settlementLevel/wallet 的原生迁移、收据和当前 ReportCapture。旧整档序列化精确相等曾为 false，语义差异只有补充缺省 inn:null；没有忽略该结果或声称字节完全相同。当前全档/报告 roundtrip 通过。

最后同步旧 DataChecks 构造无奖励报告的探针：同时清空 singular 与 plural 字段，避免实际仍有奖励而错误期待拒绝。实现者另建备份、隔离运行后，原生所有权、缺奖励原子拒绝、移除实时配置后的冻结回放、迟到 attempt、旧报告导入均通过，三键再还原。主审核读最窄改动与原始输出后重新原生编译通过、Console error=0、Editor stopped；证据为实现端 ledger-probe-*.json 与主审 `native/*-final-after-probe.json`。

## 视觉检查

使用 analyze-video 技能检查最终原生录像的集结、依次出发、虹膜转场、三路战斗、各路结果和最终结果，未看到拆分引起的流程中断。原帧在战斗起始后发生采集方向变化，最终视频只校正5.5秒以后的方向，保留原视频和处理中间版本；没有据此改产品 UI。

主审另捕获并实际查看1080×1920、1080×2400完整原生 backbuffer，奖励、三张队伍卡、返回按钮均可见。1920首次截图处于任务横幅入场动画中，另取稳定帧核对；2400存在正常纵向留白。窗口461×765截图未当作完整长屏证据。本轮不是全分辨率像素对齐验收。

完整截图位于 `client/Library/MW024/five-class-review-result-1920-settled.png`、`five-class-review-result-2400.png`；录像/抽帧证据索引在主审证据目录的 video-*.json。

## 参考机制与限制

主审已读适用 AGENTS、development-rules、development 研究章节和实际参考方法/目标 LocalPackages 重载。沿用 RuntimeSystem/HomeSystem 统一生命周期、UIWidget/UISystem 实际加载取消机制、Entity 管理和聚合提交、原作动作完成推进及 NormalBullet 表现释放。产品继续消费本地冻结报告，场景 Ready 由 HomeRuntime 判定，普通协作对象不注册额外系统。具体方法与产品差异见本轮方案和开发报告的参考表。

source drift 检查为 stale（559索引），未刷新基线；结论依赖实际已核方法，不把旧索引当全源码审查。未做 Android/真机、Unity Profiler GC.Alloc/CPU 对比、完整自然章节或计划矩阵的所有排列。本轮通过覆盖当前重构的关键领域/生命周期/资产/实际战斗路径；不外推为全产品零缺陷或量化性能提升。
