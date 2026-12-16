# 2026-12-16 招募场景、上阵与副本显示核对

## 狮鹫管理员

原作 BuildingGameMode.InitNPCs 和 CreateNPC 将 NPC_doghouse 的 Spine 挂到同名场景节点。GuideStoryController.Story5 在救援结束后显示居民。离线工程用 MiniwowRecruitSetup 装配原节点，MiniwowPrebattleSetup 保留 villageResidents 绑定，显示时机沿用 HomeOpeningScene.ShowVillage。Horn_60004 保留原吹哨交互。未新增逻辑演员。

源目录为 extracted-resources/assets/data/spines/npc_doghouse，产品目录为 client/Assets/Data/Scenes/Town/Spine/npc_doghouse。下表是导入前后逐文件相同的 SHA-256。纹理名称依图集页名保留大小写，Skeleton 缩放来自原资源 0.01，动画为循环 idle。

| 原文件 | SHA-256 |
|---|---|
| npc_doghouse.skel.bytes | eefa8b8c9f3efaba764fc211ac16da65e84d11cd63fdba660db6d7dde0646cfb |
| npc_doghouse.atlas.txt | d9a99f4c1c9291183c3fb7123763705b34f8a658f736cc083a499ef81f7203d9 |
| npc_doghouse.png | e4f40656248ff5a348b14376afdc617a7e6c9affa8bf6221a66ffb5331de6a80 |

## 战斗与上阵

原作 Dungeon/GroupBattleController.PreLoad 把三个 rooms 子层中排序为 0 的渲染器调至 -100。MiniwowDungeonTaxSetup 在生成 map_11 时执行这一步，保留前景 15。影响 201001、201002、201003。同列双人上排英雄可能被 Object007 地面遮挡。建议用 129 和 133 同路观察上下两排。不据此推断其他战斗消失的原因。

原 CommonPageTabButton 的 title 有居中枢轴、左对齐和自动尺寸规则。产品将文字放入固定宽度区域，改用 MiddleCenter 适配，保留原矩形和图标。同步 prepare_deployment_ui 和 prepare_deployment_v6，冻结的 v4 输入不改动。

## 数量核对

原 tbguildlevel 的 DeployHero 在村庄一级为 4，二级为 6，二级条件为任务 60220 和 1100 金币。原 tbbattle 101001 与 101002 的 81001 各为 3，tbtask 60218 给 1，tbglobal.HeroCallBase 每次用 1。首抽前 4、首抽后 3 见 tools/chapter-two/acceptance/candidate04/fresh-final-01 中 first-call-unpaid 和 first-call-committed-unacknowledged 存档。保留奖励与容量，升级后的已拥有英雄仍可一键上阵。

独立静态检查通过，已核对引用、导入文件、生成输入和场景排序。未执行本次手机实跑。按用户要求暂停排查探索等级点击后卡死，未对该路径作修复声明。
