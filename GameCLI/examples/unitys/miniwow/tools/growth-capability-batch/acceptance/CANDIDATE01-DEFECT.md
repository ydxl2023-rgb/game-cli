# 候选01独立验收：铁匠升级真实入口阻断

R，2026-12-07。候选 manifest SHA `fc762cd7e5751a69efeb929591a6c7a54ba4098591f0a3360eecb3bb54b7a1b1`，6725文件。033失败；032仅保留以下实际成功证据，整项仍未完成。

原始运行目录：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-173959-party-growth-first-weapon-hero139/`。输入为未修改的337真实60756已领取检查点，来源和SHA见本轮execution-contract/input-provenance。

## 阻断

真实探索地图→等级页→手动升级1至2→手领60757→实际走到60002→打开铁匠后，UpgradeClick连续30秒不可交互，无法执行铁匠1至2。没有发送升级经济意图。

- `019-actual-blacksmith-before-upgrade.json`：Button active=true、IsInteractable()有效交互=false，point(951.75,1219.75)，top=UpgradeClick、ownsTopRaycast=true；UpgradeRequirement为空且隐藏、显示成本1100。没有采到原始Button.interactable或父CanvasGroup运行时数据，不能由有效值单独区分自身与父级覆盖。
- `failure-real-operations-preserved-state.json`：真实金币22871、铁匠1、passedStages包含101004、settlementLevel3；足够且前置满足。
- `018-natural-blacksmith-generic-upgrade-raw-manifest.json`：641原始渲染帧，41.70288秒，原帧SHA核验保持。
- M已确认复制医院原按钮的disabled属性被保留，而医院现有投影显式恢复交互；待正式作者修复并冻结后由R复验，不能据原因定位标通过。

## 可保留证据

- `005-manual-level-upgrade-before.json`、`007-manual-level-upgrade-after.json`及实际pointer前后帧：83003扣1、70008增加50、areaLevels[1]=2。
- `009-actual-upgrade-success-page.png`：实际等级2、品质变化和50钻奖励。
- `017-60757-actual-hand-claimed-natural-preferences.json`及同名origin：真实手领收据与未修改继续输入，SHA `000ff08182b0ce1a9eaa9c7909b2be49bff4759ab9110d7e88afacfd9a68aa39`。它没有补材料或改任何业务字段。

仅当新候选变更影响核对支持复用时，139续跑可使用此输入和验收工具`--resume-after-exploration`，检查83003零/等级2/60757已领/铁匠1/76005零；125仍使用独立337来源。不得把此局部成功当032签收。

## 动态检查

沿原encode_recording.py按真实GPU时间戳生成只用于观看的vflip衍生物，原帧保留。两个视频均先scan、读取聚合图和时间索引，再inspect相关区间：

- `client/Library/GameCLI/GrowthCapability/acceptance/media-candidate01-exploration-upgrade/`：61帧，8.704132秒；观看SHA `1ecc2311e5a18aadc3dac86b7b6c0cc2f8e10af6e3e3eeab1a44d6391159038b`。
- `client/Library/GameCLI/GrowthCapability/acceptance/media-candidate01-blacksmith-blocked/`：641帧，41.70288秒；观看SHA `82c4688b905b1e0e90101f90e00a9ebe7afcf26f21e038edcf2697dd9bef5727`。
- 分析索引：`D:/sv_client/game-cli/.ai-debug/video-analysis/growth-c01-upgrade/quick/`和`growth-c01-blacksmith/quick/`。读取3张timeline聚合图及索引；细查升级3.8～5.6秒、入店9.4～11.4秒。
- 可见探索地图进入、等级页手动操作、成功等级/品质/奖励、关闭返回；铁匠自然行走后入店，内容约10.2秒加载完成、升级持续灰。视频不承担精确扣费时点证明，以同帧pointer/实体数据为准。

## 原用户档及交接

`r-candidate01-return.json`记录：测试开始时1740本次完整namespace7逐值恢复exact=true；无activeBackup；Stopped、unpaused、无Play切换。候选6725文件changed=[]，manifest SHA不变。已正式归还M租约；R没有修改产品代码。下一步只修复并复验阻断及其影响，然后继续剩余矩阵；功能/UI动态/规范总体均incomplete。
