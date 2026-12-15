# 新手招募首次获得英雄

## 差异、原作和当前改动

上批 [C3 独立复核](../../mainline-chapters-11-14/independent/c3-media.md) 记录 60219 首抽 139 与 60327 补 127、143 有新英雄结果却无独立奖励页。此前的 137、141 是动态池证据，不能代签本次新手池。

原作 `research/code-study/managed/decompiled/HotUpdate/Zombie/` 中，`HeroProxy.UpdateHeroData` 在新所有权分支将英雄加入 `NewHeroPopQueue`，`EnablePopNewHero` 在可展示且队列非空时开页。`UIHeroCallingView.OnHide` 先开 `Hero/HeroCallResultPage`，再恢复新英雄展示。`UINewHeroView.Refresh` 取出队首、显示职业、Spine 和三技能，`CloseView` 有下一项时刷新，否则关页通知。此处用的是普通呼唤，`UIHeroDrawView.OnDrawHero` 的另一抽取流程没有移植到呼唤。

参照 development 的 `CharacterSystem.OnActive/ClosePage` 和当前 `UISystem.OpenWidget<T>`、`CloseWidget(Type[],…,immediate)`，保留系统管理 Widget 和就绪回调。产品 `client/Assets/Scripts/Systems/Recruit/` 的 `CallStarter` 和动态 `Call` 现在共用 `AddCallHero`，在同一村庄候选快照写入新所有权和同一交易编号的待展示收据。沿用原随机流、版本号、扣哨、转片、成长和任务进度规则。独立层的确认不发奖。原生 `client/Assets/Data/Widgets/Recruit/UIHeroReward.prefab` 的 heroIds 和 skeletons 已包含 127、139、143 和 141，其中 127 第二槽 GUID 与 `Town/Spine/hero_20027/Skeleton.asset.meta` 相同。

`UIRecruitCall.CompleteCalling` 与重进的 `RecruitSystem.OnCallOpened` 都走 `ShowCallHeroReward`。该方法和 `AcknowledgeCall` 共用 `HasPendingCallReward`，待展示时不能提前确认底层。关闭独立页只移除匹配队首，`OnHeroRewardClose` 随后恢复呼唤结果。关闭结果才清空 pendingCall、按原有逻辑准备下一池。旧档空交易编号、已确认或旧 v2 无队列的结果不补写收据，避免重启重复展示或改变旧账。新 v2 与 v3 存在匹配收据时继续展示，不重抽。

## 历史专项

[来源索引](../../recruit-starter-fix/acceptance/INPUT-PROVENANCE.json) 和 [旧独立入口](../../recruit-starter-fix/acceptance/run_current.py) 可追溯。原生源件 SHA256 为 `65d232fc2fc434950abc93dbda811719bb35d9015cacdfdf7ec6d5ac354dcfc1`，输入为 `client/Library/GameCLI/RecruitStarterFix/acceptance/current-native-derived-input-135844.json`，SHA256 为 `10f409aefde2df54f94918a77538315bac224f043cc507e42caf4007076746fe`。只使用既有专项副本。本次用户全档与原生命名空间由 T1 的 execute 在实跑当时另行保护、恢复及校验。

唯一 Unity 操作者在候选冻结且已重编同源探针后，从产品目录运行下列命令。省略 `--execute` 只校验本地输入、探针源和 DLL。

```powershell
python -B tools/continuous-01-14/product/starter.py --observer productANew --execute
```

1. T1 的晚章断点要求第 6 章起且已领前 41 项。此专项单独核第 5 章原 34 项已领和 30 条奖励回执完全一致。输入须为 125、129、133、139、143，3 次普通招募，5 哨，待结算和待展示均空。
2. 从实际号角进入，离屏时沿旧独立路线真实行走至 60004。只派发一次 `UIRecruitCall.DrawClick`。核实 81001 从 5 至 4、其余物品不变、计数 4、唯一新收据、v2 新增缺少的 127 且无碎片。等待真实演出，`UIHeroReward` 和底层结果须同名铁壁格伦，结果关闭键不能取得射线。
3. 保留未确认状态，正常返回、完整 Stop/Play、再进入。复核同一待展示收据和经济。只点击奖励层的 `CloseClick`，确认仅队列清空、结果恢复。再点结果的 `ResultCloseClick`，回到招募主界面并关页，复查所有权、收据和库存。实跑受 T1 单次 360 秒预算保护，奖励层等待最多 55 秒，消费异常禁止补点。
4. 本机 `client/Library/GameCLI/Continuous/starter/<运行目录>/` 保留完整断点、交易、操作、录制和恢复证据。该专项不计入同一自然档，不代表首抽 139、另一缺位 143 或动态 141 已在新候选通过。

## 开发检查

使用 Unity 2022.3.61f1 所带 Roslyn 按现有 `1300b0aE.dag/Assembly-CSharp.rsp` 离线编译，两个输出路径均改至独立 TEMP 目录，退出码 0。现有 `RecruitCallingView.light` 和 `UIGrowthTrial.setting` 各有一条 CS0108。Recruit 目录 `git diff --check` 通过，Git 提示 Dynamic.cs 的 LF 下次可能转换。用冻结 T1 标签 safetyANew 离线校验输入和脚本通过。产品运行表现、重启和媒体结论由正式运行与独立验收另记。
