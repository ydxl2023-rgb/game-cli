# early02 观察工具修复与合法续档复核

R `/root/reviewer`，2026-12-10。仅操作外部验收工具、只读证据和新 Library 归档；没有 Unity 调用、产品修改或用户 namespace 写入。early02 是 M 开发运行，不是 R 独立签收。

## 观察工具问题

`ExploreReviewObserver.ExploreState` 曾对 detail.current 使用 `JToken.FromObject(ExploreMapHeroSnapshot)`，Json.NET 递归进入 Unity `Vector2.normalized`。这是观察工具错误，不能记作产品流程失败。原始失败仍保留于 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261210-114013-party-explore-early`。

现在仅将该对象显式投影：全部 snapshot 字段保留，position 复制为 `[x,y]`，state/phase 为枚举名称，hunting 保留完整冻结输入和报告。没有设置忽略循环、忽略错误或隐去真实结果。外部 Roslyn 编译 exit 0，输出 `client/Library/GameCLI/ExploreSystem/development/observer-early02-vector-fix-r01/ExploreIndependentReview.dll`；同目录 `compile.json/source-at-compile` 保留来源、引用和 SHA。尚未由 R 在运行时验证修复。

## 原档恢复

只读重新核验当前完整 Registry、native 7/typed 3、双备份镜像及合法输入，全部匹配本轮保护，canonical SHA 仍为 `d178954ffc8a07005ee1f177930c5b2886963179f27dfebc243eab754252e83c`。证据 `client/Library/GameCLI/ExploreSystem/acceptance/preparation/protection-and-lawful-input-audit-r03-after-M-early02.json`。early02 归档状态为 Stopped/unpaused/无转换，activeBackup=false。

## 24 批食物与合法续档

逐份核对 early02 的 24 个 `actual-recipe-pointer-Inn-77111.json`：实际 pointer accepted、最上层射线归属正确、前后同帧。每笔整 saved 仅有四个精确变化：77011 −1、77111 +1、inn.crafts[77111] +1、兼容 innCrafts +1；所有其他字段完全一致。旧合法输入生产计数 6，续档为 30。额外的本人用餐与探索来自该次实际运行；没有补钱料、改 HP/能量、挑 seed 或造到达的 CLI 调用。

合法续档直接使用原字节，不重新序列化：

- 来源：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261210-114013-party-explore-early/failure-state-preserved-preferences.json`。
- SHA256：`7e683de0c376780b946f78f3349568f73fa3a4b03abb8d6d5c8c3277dbf138b0`。
- 原始合法输入 SHA：`b342170e7cbfb864fb0c4967573ad6bf242d218e25d76accb906e458020f7b54`。
- 24 笔的逐文件 SHA、帧和库存前后值保留于 `client/Library/GameCLI/ExploreSystem/acceptance/preparation/early02-lawful-food-checkpoint-audit-r01.json`。

失败时捕获与后续恢复前 `fixture-preferences.json` 有探索自然推进差异，不能混称同一字节或替换指定输入 SHA。可以令下一轮 `--food-batches 0 --medicine-batches 0` 继续，不必再制作 24 批。该复核只确认合法来源，不把工具失败前的观察当完整核心链通过。

## 声明二区边界

已准备 `client/Library/GameCLI/ExploreSystem/acceptance/preparation/declared-area2-from-early02-r01/declared-passed101012-preferences.json`，SHA256 `0e78ca0f685db154ff1800fbeddec75626a56623ad1568f3ac7b58d13a9a13a7`。同目录 `origin.json` 记录完整谱系和精确声明。

仅在解码后的 village.passedStages 追加 101012；其余 village 字段和其他两个 preference 完全不变。二区实际 RequiredServerDay=0，因此没有更改日期。当前地区仍为1，仍须通过真实大地图按钮选择2，不直接写选择、解锁或到达。实际怪40002原值 attack1965/health113/armor94，之后实际 v3 冻结结果决定受伤/死亡，不能先写 HP。

最终必须分别执行并签收：同最终候选、合法主/非主产出及耗能→本人付费旅店→再出发；声明二区前置的真实狩猎伤亡→实际世界返回→本人医院或灵魂圣所→再出发。不能把声明前置称自然通关，也不能把各候选局部观察拼成完整通过。

静态路线复核已检查 Explore/Graveyard 的 attachment 释放、旧身份到达拒绝、服务路线 Retire 次序和 detail renderer/camera/RT 释放；这些源机制仍需最终候选卸载、取消、重进和迟到回调实跑。独立运行签收仍为 0。
