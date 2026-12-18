# 固定战原始依据与复算

在本目录运行 `python input.py`，需 openpyxl。读取 research/config-study/tables，按 tbbattlearea.Boss 顺序取地区 6 的第 17 项起及 7～10 全部。input.json 中 sourceSha256 固定原始文件，missing 和 missingNative 按 a2c0e8ac4 的导出和原生目录计算，stages 保留各关组内全候选、实际本地波次、前置、推荐和独立奖励字段。当前工作簿以只读模式重新扫实际行，并核正式 bytes 的交接字段。最终 804 个原始 ID 与正式固定入口、规则取交集得到 304 个，剩余地区 11～20 各 50 个。

## 机制与差异

- 原始 HotUpdate/Zombie/UIBossListView.SelectLatestBattle 按 Boss 和 passedFixBoss 找最新位置。UIExploreMapView 结合当地首通和区域 RewardPreview 刷新。PlayerProxy.cs 693～694 分开检查 ServerDay 和 PassedBoss，LevelProxy.cs 230 恢复首通，DungeonProxy.cs 297～309 仅对固定战胜利写入，随后分流结算页面。
- 本地沿用 BattleEntryEntity.Check、UIBattleEntry.InvalidateStages 和 BattleSystem.RefreshEntry。固定 Mode 过滤后的全局前序与原数组实核一致。战斗采用前批固定规则，原表两轮 Normal、NormalAndElite 各有候选范围，按本地确定性规则取前三普通、首普通加两精英，再打首领，各路相同，需三胜。服务端抽取及掉落概率未推断。
- 348 组含 1392 个数值身份（含首领），42 种模型，基线缺 43、65、66、69、179、183 六套 Skeleton、Atlas 和材质。49 个播放 ID 含 12 个缺口，7 种技能均为 ImmediateDamageBase，重复效果保持原次序，未见委托或 Buff。10 个投射配置已有，原粒子路径去重 40 个，全部身份引用声音组 30002，音量和原名见 input.json。上述为输入差集，实际资源检查见资源台账。
- [交接矩阵](MAINLINE-HANDOFF.csv) 按 tbchaptertask、tbtask 和正式 Task、TaskChapter 顺序核 425 项。consumer 沿用 future-425 的定位提示，feature 重查 tbfeatureunlock。inAreaChain 记录目标所在地区内前序，gate 记录当前地区上游终关。firstGapNow 仅列该行关卡缺口，前行阻断沿主线传递。当前静态固定战依赖支持第 41～63 章共 137 项，63-7 还需第 15 日。64-1 任务 63952 目标 111005，缺前驱 111001。无新增固定战基础机制需求，另需联验打造基线、塔、建筑、领地及选区引导。第 114 章 64221 的集结与历史胜次口径、末章计数及结束规则留待专项核验。第 40 章末 63825、NextChapterID=0 保持不变。静态依赖不证明已派发或自然通关。

