# 101001 集结独立复验

**三位参战者显示归属、职业筛选、取消重进、回城恢复 passed；战前战后精确复刻仍为 failed。** 本次在隔离玩家档记录 82.154 秒、1612 个原始画面，Restore 前后指纹一致，退出码 0，Unity Console error 为 0。 [录像](unity-playthrough.mp4) · [原始 CLI](unity.jsonl) · [原始帧](raw-capture.zip) · [SHA-256](raw-capture.sha256)

- 8.055–10.324 秒，三名参战者从右上城门位置向左下三个队位行进。首次到位、额外等待 5 秒、四次筛选和重新进入时，世界英雄 20025、20029、20033 的 renderer 全为 false，UI 三个 HeroAnchor 各有一个活动英雄。传送门施法者 npc_mage 持续活动。 [入场连续帧](arrival.jpg) · [齐员](arrived.json) · [等待后](late.json) · [重进](reentered.json)
- 坦克筛选将第一队凯的头像色值从 RGB 1 降至 0.25，反选恢复为 1；输出筛选维持 1。选中按钮由 expl_bg_64 变为 expl_bg_65，再点击后恢复。三名场上英雄持续可见。 [选坦克](filter0.json) · [反选](filter1.json) · [选输出](filter2.json) · [反选](filter3.json)
- 点击 GatherBack 后三个世界英雄均恢复绘制，集结 UI 英雄清空。二次集结再次只有三个 UI 英雄；三路战斗结束回城后三个世界英雄恢复。[取消](cancelled.json) · [回城](returned.json)
- 17.788 秒右下仍可见金发玩家角色 role_01，8.055 秒入场时已在原地，位置在三队阵位之外。它使画面额外出现一人；须结合原片镜头及真实玩家位置独立核实。 [齐员后的全屏画面](late-view.jpg)
- 8.055–9.324 秒空阵位已显示红色血条，未随走动中的英雄移动。队卡战力 508、522、499 仍被金色高光压淡。其余 exact4 几何差异本轮未关闭。
