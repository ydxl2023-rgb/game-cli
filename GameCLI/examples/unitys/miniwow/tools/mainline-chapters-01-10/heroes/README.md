# 第九章八人入驻所需的最小英雄资源补齐

归属 MW-071，本批仅纳入 137、141 两名同类英雄。没有修改招募权重、角色获得条件、初始资产、奖励、交易、伤害或任务判断。MW-070 的原有验证范围与轮次不变。其余角色保持各自已有资源状态。

## 真实使用路径

原 `Zombie/HeroProxy.UpdateCallPool`、`RequestCallHero` 消费服务端候选及结果，`UIDeployHeroView.OnClickHero` 比较当前上阵人数和 `TbGuildLevel.DeployHero`，`RequestDeployHero` 在集结中拒绝，成功后采用返回名单。客户端没有给出服务端抽取算法。批准的离线契约仍见 [MW-070 招募](../../hero-system/completion/RECRUIT.md)。本地 `RecruitEntity.GenerateCallPool` 按等级池权重，再按池内 Probability 生成三个不同候选。实际 Call 走候选品质权重，扣费、归属或碎片、交易收据和随机流一起提交。三倍只产生一位英雄的三份价值。失败无新增抽取。入驻由 `BattleDeploymentEntity.HasResources` 调用 `HeroResources.BattleReady`，还检查所有权、健康、容量、服务占用、资源和战斗配置。成功后 `BattleSystem` 按有效部署槽数报告 EquipHeroTimes。角色页面、阵容、服务和战斗引用同一原 ID。

- 已交付的六人和第六章 60753 所给 30138 对应七人。已有资源的 145 只在招募第四池，一级权重为 0，二级为 300 / 10000，另需考虑池内九人。正式表未查到本批 31145 × 10 的直接发放途径，不把旧隔离用例视为自然来源。
- 一级的第一池权重 7800 / 10000，五名成员 125、129、133、137、141 各 20。既有三人都有重复转片用途。补入该池其余两名，避免第八人依赖四池罕见抽取。第 4 级村庄容量 9，任务需 8。按正常候选刷新和续招，不选种子或强制分配。仍有随机性。
- 八章末之前 60218、60325 各 1 哨，60540、60543、60651、60644、60869 各 3 哨，共 17。前三次新手招募需 3 哨。一级星组 1 的首升需 20 片，重复 1 倍给 10 片，3 倍新英雄除英雄外再给 20 片。对应专属可直接用于升星。60981 和 61194 的后置奖励未计入来源。405 商品 500 钻换 5 哨。411 商品需村庄 5 级和 4000 金币换 2 哨，不能将其算作村庄 4 级无条件补给。上述为配置和代码核查，实际随机、资源余额和领取证据以自然链为准。

## 来源与复现

使用同版 `research/chapter-two-original/DefaultPackage_106.202611191278.bytes` 清单，复用 `prebattle-fidelity/recover-assets.py` 的包名、大小、MD5 与 CRC 校验、MW-070 的原生 Transform 读取、技能投影、原 FGUI HeroHead 遮罩和品质 Gear。原始两套骨骼 hero_20037、hero_20041，补齐法师施放和弹道两个粒子原包，其余 5 个技能粒子和音效按已安装原件复用。原导表机制沿用 development GamePlugin.ReadConfigFiles 和产品 GamePlugin 的 Excel 字段绑定。源码漂移检查 stale，559 文件，未刷新基线。本次沿用既有编辑器 `MiniwowHeroResourcesSetup` 的 `ImportModel`、`Key`、`BindWorld`、`ReadConsumerBindings`。仅增加显式主线输入和对 UIHero、UIRecruitCall、UIHeroReward 的追加绑定，保持旧入口。用 PrefabUtility.LoadPrefabContents / SaveAsPrefabAsset / finally UnloadPrefabContents 保留已有界面。失败返回 Editor 异常，必须完成原生回读才能写入战斗就绪。位置沿用既有离线村庄原生 NavMesh 采样，新增 Actor 14、15 的 X 为 -20.8、-23.2，Y 为 35.3，Z 为 -5.33，回村与入村一致，个人金币均保留 0。

以下命令从产品目录执行。前两步为针对首次导入基线的原件提取和暂存。已有导入不重复执行。中间状态不得启动游戏。

```pwsh
$h='tools/mainline-chapters-01-10/heroes'
$w='client/Library/GameCLI/MW054/heroes'
$r='client/Library/GameCLI/HeroSystem/completion/resources'
python -B -X utf8 "$h/recover.py"
python -B -X utf8 "$h/prepare.py"
python -B -X utf8 "$h/plan.py"
python -B -X utf8 tools/hero-system/completion/apply_cli_plan.py "$w/world.json" --apply
pwsh.exe -File tools/town/export-scene-config.ps1
```

由唯一 Unity 操作者在已停止的编辑器依次写入 `preview-mainline` 与 `apply-mainline` 至 `$r.request`，每次等待该请求被消费和 `$r.response` 更新，并逐次核对 ok，分别保留为 `$w/preview.json` 和 `$w/native.json`。不得读取原 MW-070 的旧响应代替。核验原生几何和所有消费者后执行剩余步骤。

```pwsh
python -B -X utf8 "$h/plan.py" --native "$w/native.json"
python -B -X utf8 tools/hero-system/completion/apply_cli_plan.py "$w/ready.json" --apply
pwsh.exe -File tools/town/export-scene-config.ps1
python -B -X utf8 "$h/verify.py"
```

## 实际记录

`client/Library/GameCLI/MW054/heroes` 保留输入、原件、导出计划与原生响应。首次 world-original.json 缺 WorldReady，导表在检测派遣名单一致性时按预期拒绝。主操作者在 world-flags.json 同步两人的 WorldReady，后续已并入 world.json。中间操作只在编辑状态进行。export3.log 因旧校验要求第六章停在 0 而中止，修正后 export4.log 成功。三次源表写入由 MW070 apply_cli_plan 的 UnityCLI 按条 dry-run 后写入，见 `client/Library/GameCLI/HeroSystem/completion/cli-apply` 目录下相应时间的 requests.json 和 unity-excel.jsonl。

preview.json 校验 20 个导入项，native.json 原生回读 5 个战斗地图和 39 组消费者记录。137 高度 1.12350047，141 高度 1.34074152，来自原生 Skeleton.GetBounds 和源 Mesh 比例。不能用此结果代替实际召唤、上阵、战斗、回村、重启和独立验收。

export5.log 显示 e2cs 成功。实际写入记录分别为 20261214-174506、20261214-174548、20261214-174721。[verify.py](verify.py) 回读正式表与原生记录，通过两人目标字段比对、20 项资源哈希及 7 项粒子路径检查，三处页面骨骼数组分别精确映射本人的 Skeleton.asset。见 [核对结果](verified.json)。仍需在自然链确认原始操作、候选抽取、使用成本和升级、部署、挂点与服务导航。随机招募仍可能出现其余尚无战斗表现资源的英雄，不能将其当作可上阵人数。
