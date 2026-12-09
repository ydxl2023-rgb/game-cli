# 第二章首抽自动上阵修复

2026-12-05。用户指出第二章招募的新英雄应直接上阵，并明确授权修复。此前第二章交付仅证明新增归属，第三章验收则手动上阵139；两份历史报告均不能证明自动上阵已实现。本页补充该遗漏的机制和专项验收，不重签原整章结果。

## 规则与来源

- 原解码 `research/config-study/tables/tbglobal.json` 的 `AutoDeployedHeroes=6`；原 `Zombie/HeroProxy.RequestCallHero` 发送招募请求、处理结果展示，`OnHeroUpdateNotice` / `OnHeroListUpdateNotice` 接收 `deployUpdateMeta.deployedList` 与 `metas`，更新部署并发送 `DeployHero`。新英雄通知可以同时包含部署结果，关闭结果页不是部署的业务提交点。
- 未取得原服务端自动选择规则，不能将配置值6解释为已证明“前六名必定自动上阵”。本次只修用户明确指出的第二章保证首抽：成功从常规次数0到1且结果为新英雄时，尝试将该英雄加入现有部署。
- 部署资格、村庄等级容量、路容量和位置均沿用 `BattleDeploymentEntity.Execute` / `Capture` / `Validate` / `IsEligible`，不增加招募专用阵容或复制校验。已部署者不重复加入；满员、资格不符或原阵容非法时不挤掉旧英雄，合法招募仍成功。
- 后续常规抽卡、重复碎片、恢复和结果确认不自动补阵。旧已抽过档不迁移，因无法可靠区分历史遗漏与玩家主动下阵。原三候选、保证首抽英雄和扣费均继续读现有产品配置；未增加数值或修改源表。

## 实现与框架核对

`HomeVillageEntity.ExecuteRecruitCall` 的两个重载仍汇入同一事务。`RecruitEntity.Call` 先对 detached `Snapshot` 验证费用、前置、收据与结果，成功后在此候选上构造 `HeroCollectionEntity`，使用新归属执行部署，再由原 `Commit` 一次保存扣费、归属、随机流、收据、pending与部署。`Commit` 的 `PlayerPrefs.SetString` / `Save` 成功后才发布实体状态。`RecruitSystem.OnCall` 继续通过已有 `HomeVillageChanged` 刷新；`AcknowledgeRecruitCall` 仅处理已提交结果的展示确认。

已读 `HeroCollectionEntity` 构造/Restore/Destroy、`HeroEntity` 构造/Restore和目标 `XEntity.Destroy` 的清理路径；临时候选集合未注册到Manager，使用 `try/finally` 调用集合自己的 `Destroy`，不先修改运行中的权威英雄集合。原框架及 development 的 Entity/System 职责沿用，未引入新状态、系统互调、事件或UI生命周期。

源码漂移检查仍为stale，559个索引文件、196项变化；未刷新基线。相关旧结论在本页修正：归属增加不代表自动部署、手动部署验收不覆盖该行为；development CharacterEntity仍是空骨架，不能作为现成招募事务。实际依据是已读原作通知、目标存档事务与部署方法，不以索引或旧摘要代替源码。

## 候选与保护

产品差异仅 `HomeVillageEntity.cs` 新增13行；不改UI、素材、预制、生成代码或存档格式。复用现有freeze工具生成 `client/Library/GameCLI/RecruitAutoDeploy/candidate-01/manifest.json`；其历史scope描述仍属于原章三工具，本专项范围以本页和独立报告为准。

本次开始时Unity已由用户开启Play，实际在第二章60220完成未领。已捕获live、typed、完整native namespace，正常Return后捕获typed，再Stop，使用已有protect工具双备份及哈希。唯一恢复依据为 `client/Library/GameCLI/RecruitAutoDeploy/20261205-191902-current-user-protection/protection.json`，业务备份SHA256 `e8557aeb0be3425641d88467862e942d2428d8d8926904d2e3ff0ec636a28a25`；完整namespace目标为同目录 `full-native-namespace-stopped.json`。不得使用此前章三或更早保护替换。

原用户此时已完成首抽，本修复不静默改写该旧档阵容。专项回放使用独立保留的首抽前自然检查点，结束恢复上述最新用户档。

## 验收入口

R独立验收AD01–AD07：真实首抽即时部署、pending完整Stop/Play和结果确认/阵容身份、重复及拒绝幂等、满员、资格不足、后续抽卡与主动下阵保持、代码/架构/编译/Console和完整原档恢复。规则夹具与真实UI自然回放分开计证；无随机种子调整、到达或动画完成注入，不重跑或冒称完整第三章验收。

R已独立签收 **AD01–AD07，7/7通过**，功能、UI、代码规范分别通过，见[专项独立报告](acceptance/RECRUIT-AUTO-DEPLOY.md)。自然首抽立即增加139且保存4人部署；pending完整Stop/Play、实际4模型集结、手动下阵后重启及真实第二抽均通过。满员、资格不足、拒绝、重复及后续新/重复结果使用明确隔离夹具验证，未冒称自然章节通关。

正式全项目代码检查policy12通过（151手写文件、0error、7项历史review逐源SHA相同）；架构和Unity编译通过，编译后Console0。Main编译/Console原始响应保留在本会话工具记录；R实际在冻结候选程序集运行，并保留各次动画自然结束后、集结退出、规则事务和最终Stop的Console0。三段真实录屏完成scan聚合图/索引审查，AD02区间追加inspect，无新增产品缺陷。两个工具断言问题的原始失败保留，修正仅涉及验收导航和持久化JSON表示比较，不改产品候选。

最新用户原档typed和完整native namespace的7值已精确恢复，最终完整性证据为 `client/Library/GameCLI/RecruitAutoDeploy/acceptance/final-offline-integrity.json`；Unity停止，无活动测试backup。候选6172项无漂移，用户旧阵容原样保留。原始证据与备份继续忽略，只保留制作/验收源码和紧凑报告。本专项未修改数据库历史done，未执行Git提交、推送或发布。
