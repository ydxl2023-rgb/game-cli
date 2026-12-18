# 唯一整批轮次台账

2026-12-18。候选清单位于 client/Library/GameCLI/HeroRollout，耗时取 Continuous 每段 duration.json，不含离线审查。开工 0/3，收尾 **3/3 blocked**。各轮由同一独立审查者整批审查，Unity 单人操作。

|批次|冻结清单 SHA256|运行与判定|
|---|---|---|
|预检|产品编译及原生装配后|HeroCheckA 132.186 秒。两人切换、快速上阵、106016 正常战斗、结算回城和完整重启。保留既有辅助来源|
|R1|freeze.json 2a90e1690830f764dfa113c653ba3b4bacdd43f6722c2b19f4420f841a987328|HeroBatch1 38.567 秒，HeroBatch1Draw 81.773 秒。第 13 人 145 双路径导致工具误判。169 切 132 缺图一帧。独立单哨分支和恢复通过。集中修正详情 GUID 比较、缓存预取，并把竞技场与详情运行隔离|
|R2|freeze2.json 1fb0a55216a472a7cebeee7384219bf12cbc127cf9a742be435f46bfb673dacd|HeroBatch2 85.424 秒，HeroBatch2Arena 45.863 秒。详情与切换复验、四高度和竞技场阵容通过。退出工具参数 125 超过 120 秒上限，已提交记录 8 尚未关闭，用户档恢复。保留 accept-r2.py，集中修正为 115 秒|
|R3|freeze3.json f4324f4c789adcbcf205a0e5ee2c81a1816c2131a9ca509695c7337fb3933b2c|HeroBatch3 60.317 秒。沿用 R2 产品，从已提交的中断档回放、关闭、回城和重启。无新挑战，券 9、参与 8、积分 1240 保持。工具缺陷闭合，整单仍不通过|

独立审查见 [REVIEW](REVIEW.md)。首轮中断导致其余详情和竞技场推迟，第二轮中断只在第三轮续接。各段均计入所属轮次。未借用或变更其他工单轮次。
