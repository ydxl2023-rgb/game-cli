# MW-066 独立验收准备记录 R

2026-12-10，独立 reviewer `/root/reviewer`。本文只记录只读准备和开发失败原件复核。独立运行判据签收仍为 **0**；未取得 R 的独占 Editor 交接，未调用 Unity、未写用户档、未修改产品。完整待执行判据见 [MATRIX-R.md](MATRIX-R.md)，探索专属技能为 `skills/oathx/system/explore/acceptance/SKILL.md`。

## 原档保护与合法输入

本轮唯一恢复源是 `client/Library/GameCLI/HospitalSystem/20261210-025628Z-current-user-protected/protection.json`。目录沿用 Hospital 名称，本次时间戳、保护和镜像均为新捕获，不能换用以前的保护。

- 完整 native namespace 7 值、typed 3 值，名称/类型/值、typed 解码及三组镜像文件均独立核对。
- canonical SHA256：`d178954ffc8a07005ee1f177930c5b2886963179f27dfebc243eab754252e83c`。
- 保护清单 SHA256：`e525575c4d7321f84d5d47d83523640e760df4f4a20f057076137bd9a9692501`。
- 旅店/医院合法核心链输入：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-190742-party-growth-hospital-level2-service-hero139/actual-hospital-level2-and-legally-produced-medicine-natural-preferences.json`，SHA256 `b342170e7cbfb864fb0c4967573ad6bf242d218e25d76accb906e458020f7b54`。
- 五个成长 NEXT-INPUTS 索引路径/大小/SHA 全部匹配。合法输入不是用户保护，不可用来恢复用户原档。

第一次与 M early01 后的独立只读审计分别保留于 `client/Library/GameCLI/ExploreSystem/acceptance/preparation/protection-and-lawful-input-audit-r01.json`、`protection-and-lawful-input-audit-r02-after-M-early01.json`。后一审计再次逐值比较当前注册表与本轮保护，结果一致。

## 正式配置的独立只读核对

未执行开发方 `verify_export.py` 代签。独立从实际 workbook 全表读取数据，核对 15 表的身份集合和 16,375 个正式 Excel/export 字段。空文本允许导出 `null` 与空串等价，float 按正式 float32 精度核对，未降低数值/身份精度要求。

| 正式表 | 实际行数 |
| --- | ---: |
| ExploreArea / ExploreStage | 20 / 4 |
| ExploreLevel / ExploreRandomEvent | 193 / 223 |
| ExploreDispatchEvent / ExploreDispatchSetting | 80 / 1 |
| FightModel / FightPlay | 70 / 41 |
| HomeBuilding / HomeBuildingLevel | 4 / 412 |
| HomeBuildingCost / HomeBuildingCondition | 412 / 52 |
| HomeGraveyardSetting / HomeBuildingItem / FunctionSystem | 1 / 58 / 13 |

`before-regions-source/propCommonText.xlsx` 的 773 个旧行所有字段原样保留；现有 877 个 alias/NumID 分别全部唯一。没有使用旧 dimension 截断读取。

另外直接对照原始 research JSON：4 stage、20 area、193 level、80 event、223 discovery、20 个狩猎怪。检查原始引用、名字、通关/日期条件、费用、Reward、坐标、执行时长、怪物属性和无奖励事实。193 等级链按 `(AreaId, Level + 1)` 对照，80 的 next 是 91；按 Weight.Id 对照五品质权重，二区二级为 `[95,0,0,5,0]`。这里只确认本次静态字段范围；资源实际加载、流程、页面和保存恢复仍须最终候选运行。

无效检查轮保留在任务原始工具记录：第一轮临时 XML 解析器 `KeyError: ID`，第二轮将既有文本 `null` 与空串不当判异。两者是检查工具问题，随后使用正常 typed 只读全表和明确的文本等价规则重做；未修改产品或验收工具源以放宽业务结果。

## 外部观察接口

沿用既有医院、成长、多人战斗 session、真实射线/指针、50ms 原始 trace、录像和完整 namespace 恢复。没有新增产品验收钩子或另造运行框架。

- `compile_observer.py` 只在新 Library 目录编译外部观察 DLL，归档源和编译引用 SHA；排除历史 percentage-only 医院规则。
- `ExploreReviewObserver.Snapshot / ExploreState / ClickPage / BoundControl` 只观察实际 HP、地区、事件、原生模型/动画和页面；按钮操作必须取得实际最上层射线后发送一次原生指针。
- `ExploreRulesReview.Verify(group, newLibraryPath)` 支持 `health / areas-levels / events / hunting / graveyard`。仅声明的脱离快照边界；同时核 live snapshot、typed、native、同帧未变，不能签世界移动或 UI 动态。
- `run_explore.py` 默认离线；开发执行明确要求 `--purpose development-observation --unity-lease M-exclusive-explore-development`，独立执行要求 `R-exclusive-explore-acceptance`。薄链记录真实制作、探索事件、扣能/结果、返回、本人付费用餐及再次派遣。默认至少一位英雄循环和一条已受理狩猎，主/非主齐备与四事件覆盖另判。结果始终不自动签完整系统。
- Python 语法与 `--help` 已通过。M 的外部 DLL 编译成功属于开发准备事实，R 没有借此签运行。

产品候选 manifest 刻意不包括可变验收工具/报告。工具归属必须由 `compile.json/source-at-compile` 和 runner 实际运行归档另行关联；不能称工具在产品 manifest 内。

## M early01 开发失败与恢复复核

原件：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261210-113615-party-explore-early`。这是 M 开发用途，不能充作 R 独立运行。

实际输入安装后的 setup 门禁记录 42 条错误，恢复前累计 48 条，唯一错误是 `UIGraveyardEntry.LateUpdate` 第 83 行以键 `4` 查询字典触发 `KeyNotFoundException`。失败发生在制作/核心链之前；未通过任何核心链业务项。缺陷由 M 退开发修改，R 未修产品，也未让工具忽略异常。

只读复核 `restoration-summary.json`：`exactNamespaceRestored=true`、`nativeValues=7`、`activeBackup=false`；`final-editor-status.json` 为 Stopped、unpaused、无转换。随后独立审计当前注册表完整逐值一致。

| 原始证据 | SHA256 |
| --- | --- |
| restoration-summary.json | `3cb52e7ef00a6cf908f716bfb66123d8ad6d51dcf39262e56e18c82e615e0611` |
| full-native-namespace-restored.json | `61028af74966c816513574b904c0a96b29e4d79b162b36ba364a2e40888e12d5` |
| final-editor-status.json | `fc403abb287cf12a78cc3b66cf48e9964013a55be3fb93614e5f1fc79de7f07f` |

下一门禁是修复后冻结候选、早期真实链、再由 M 正式交接独占 Editor 给 R。所有未实跑项目保持 unverified；不能拼接各候选局部通过。
