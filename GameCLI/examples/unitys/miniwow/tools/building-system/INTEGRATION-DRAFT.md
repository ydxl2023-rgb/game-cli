# MW-067 集成范围与证据（验收中）

本页由A集成者维护，只记录已完成的正式制作与待验范围。MW-067仍in_progress，B的完整投射扩展及结算原生页面尚在集成队列；不能将当前早期候选当两系统最终交付。

|范围|原机制与产品所有权|当前证据及待验|
|---|---|---|
|39级村落|原tbguildlevel/PlayerProxy升级；唯一HomeVillage Snapshot/Commit、expectedLevel及同档收据|正式源表/e2cs，全部参数独立6778字段审计；实际村落升级/DeployHero/Tax共存回归待验|
|五主线建筑454级，墓地复用10级|原tbbuilding/tbbuildinglevel，4类条件、聚合成本、0秒业务、首级/跨档/最高级、过期防重|正式464行、成本/条件逐值校验通过；R隔离规则与真实链进行中|
|126图纸解锁|ForgeEffect.NormalFormula原序列及升级差集，tbitem.Icon原7种paper图；既有武器制造消费者保留|正式HomeBuildingFormula、7源Sprite原生导入；泛用页及结果几何正式制作；自然结果待验|
|旅店/医院CostEffect|原200级各1050商品，价格/减时/容量沿既有服务消费者，不复制服务框架|历史配置验证保留批准150+150映射；本轮相关在途、升级和恢复回归待验|
|122主线参数|84 BuildingUpLevelTo及38 GuildLevelTo通用观察，实际TaskEntity.Apply，绝不按任务ID完成任务|独立原参数清单已准备；真实发出观察及隔离规则待验|
|世界与原修复流程|真实导航→原五币0.75秒提交→3秒模型切换，业务与表现分离；医院既有流保留|两新建成模型/五views/六effects原生制作成功，Metadata/引用无缺失；原program1/2/24/122独立shader主正式编译及native-r02 preview/repairEffectMaterials成功；当前动态表现仍待R，不能凭制作成功签可见表现|
|页面/生命周期|原FGUI/EquipmentShop skin、升级条件/最高级/缺配置、原函数确认契约；Widget/VM/事件沿目标框架|六Widget Metadata dry/apply/validate及递归Inspector通过；未建只原world opBubble，无未经证实的附近自动repair按钮|
|保存与旧档|新收据默认空，旧字段保留；同事务扣费/级别/收据，Task观察重放|真实原档完整namespace与typed双保护；旧字段/重启/服务中断矩阵待最终R|

未来英雄初始/上限等级、供给、冒险队数、商品输出由CaptureSettlementParameters提供 detached 契约，未实施这些后继业务。完整装备制造、高塔/竞技场等未扩进本轮。

A本次文档收口与当前39/464/126稳定接口、未来消费者边界、原生shader完成状态及当前A/主精确源码哈希见 [DELIVERY.md](DELIVERY.md)。本页后续保留的8412文件早期候选和未修shader叙述是历史阶段，不是当前native-r02结果；早期210行规则/15项事务证据仍不作为最终三签。

正式集成的主证据：

- A配置1702动作、B首批1300动作、修复文案/图标3动作；主Library/BuildingSystem/configuration/combined-export-r03.log通过并安装。
- B结算690动作及原guide NextID=-1单格修正；主Library/BattleSystem/configuration/settlement-r02-export.log整链通过，18表三plan逐原行/字段、全部生成const及语言校验；旧15验证器仍严格，16个污染反例拒绝。
- 主Library/BuildingSystem/integration/source-r01、source-r02及BattleSystem/integration/settlement-source-r01记录最小patch、逐SHA和共享HomeVillage语义合并。B只独占文件允许输入等价换行，已记录实际候选SHA。
- 主Library/BuildingSystem/native-r01记录page/repair/world preview/apply、先前原始失败和正式Metadata/Inspector；BattleSystem/native-r01记录几何、Buff及full24FX的原生制作与新Shader native错误检查。
- source-r01/formal-code.json为全项目oathx-code/13 passed（人工review另核），formal-architecture.json为356源/14系统零问题；后续源变化需最终复验。

当前独立R早期候选8412文件，SHA90318064875a5fb7cc86a1bd92e92250af853e7595cf78bdc666fb58731cc640，主Library/BuildingSystem/acceptance/early-growth-r01/manifest.json。只验A自然链及隔离规则；不签B未完成原生页面，也不签已知Shader缺口。R持有期间主工程全部写入暂停。最新用户保护033513Z完整native7项/typed双镜像canonical9efc1a2ddad11f445a1be2fe989562ec0609e4c70ffcecaf5e7bf149b937a8ed。
