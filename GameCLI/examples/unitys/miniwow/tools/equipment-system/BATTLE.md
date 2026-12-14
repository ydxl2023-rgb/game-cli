# MW-077 战斗与柜台接入记录

2026-12-14。仅开发记录。未操作 Unity、玩家档或正式验收，未刷新 development 的漂移基线。运行 index_sources.py 结果为 stale，559 个文件中 196 项原始哈希差异。核对 development 的 FightManager.TryCreateFight、DestroyFight 和目标 XEntityManager.QueryEntity、XEntity 布尔转换。沿用产品现有战斗与场景生命周期。

## 战斗输入和消费者

- 原始来源为 research/code-study/managed/decompiled 的 HeroProxy.GroupMatchRequest、HeroData.GetEquipmentAttr、BattleUtility.BattleMetaToData。原客户端由战报驱动，GetEquipmentAttr 只返回首项。产品按批准规则汇总三槽，不推断原服务器伤害公式。
- propBlacksmith 的 BlacksmithAttribute.ID → TypeID 对应 tbattribute → tbtotalattribute。BlacksmithEntity.CaptureAttributes 负责 4100、4101、4107 与 4112、4113、4114 的原单位叠加。FightResolver.NormalizeHero 按实际 FightRule 转为战斗数值。FightRuleSnapshot.FreezeLearnedSkills 跳过这六项，其他非零修正映射为 FightAttribute，随 Capture 独立复制。v3 在存在额外修正时复用已实现的技能效果计算，v4 沿用该计算，v2 的 101001 保留原固定伤害。版本 2 不具备标准换算参数，不能把它当作 42 属性实战证明。
- BattleEntryEntity.Gather、BattleDeploymentEntity.Swap 和 FightResolver.ResolveHunting 共用实际输入。FightParticipant.attributes 保留原单位、装备实例、强化、词条及属性规则版本，旧战报缺字段时保持为空。狩猎保存已脱离村庄对象的输入。换位沿用同一 attempt、冻结模型和奖励，回放与结算不调用新制造或重抽。
- 小数按当前基点整数运算向下取整。下列差异中，多目标抵抗、抑制乘区及嘲讽冲突顺序是本地实现选择，原服务端顺序无证据。

|属性 ID|实际消费|
|---|---|
|4103、4104、4729、4730|MechanicsDamage 闪避概率为闪避百分比加评分，扣命中百分比和评分|
|4106|MechanicsBasic 对单目标普攻按存活槽序检查嘲讽，首个确定性触发者获得目标。原技能 Buff 的 10003 仍是格挡|
|4111、4116、4117、4727、4728、4731、4732|暴击和抵抗评分先合成各自百分比，一点评分折一个万分点，沿用 Chance 累计及原暴伤增减|
|4118、4119、4120、4121|命中后实际反击资格、抵抗、反击专属伤害增减|
|4122、4123、4124、4125|连击机会扣实际目标中的最高连击抵抗，禁止递归连击，连击专属伤害增减|
|4126、4127、4136|实际扣血量乘吸血率，再按承伤方抑制比例降低，MechanicsHeal 合入受治疗和生命上限|
|4129、4130、4131、4132、4133、4134|最终增减及普通攻击、技能各自的直接伤害增减|
|4737|OrderParticipants 在已启用版本 5 速度顺序的回合开头合算，保留原相同速度排序|
|4756、4757、4758、4759|对应格挡减对应破防的正差每点降低一个万分点，比例最低 60%，周期伤害不走此段|
|4790、4791|周期伤害来源与承受者的独立增减，沿用原触发与状态清理|

## 柜台

原 BuildingHeroStateBuyEquipment.OnEnter、FlyGoldAnim、PopupMoneyCom、BuyEquipmentProcess 以及 BuildingHero.ShowGotoBuyEquipmentBubble 的 Type 控制器对应 tools/equipment-system/resources/world-points.json 和 source-ui.json。BlacksmithRecipe.BuildingID、Slot 经 HomeEquipmentPurchaseRuntime.Tick 选择 Point_60002、Point_60016、Point_60003 和原 resident.titleAnchor。原 NPC 分别是 NPC_forgingtable_2、NPC_tailor、NPC_diningcar_2。MiniwowEquipmentPurchaseSetup.BindCounters 复用 MiniwowTownSetup.ImportSkeleton 补空挂点，并按 3 个气泡页、原图标画布、品质框和 1～3 星绑定结果模板。

复用 CalculateActorRoute 的现有 NavMesh 过滤及完整路线检查。英雄到达后启动飞币，按 BlacksmithSetting.PurchaseCommitSeconds 到达 0.5 秒时仍由 HomeVillageEntity.CompleteEquipmentPurchase 提交，随后等待 PurchaseWaitSeconds 2 秒。反馈自行计时，取消与服务中断仅释放对应动作。死亡先于路线创建时不会访问不存在的路线。

## 隔离开发检查

在 client 执行以下命令。诊断源码随工具保存，编译产物及原始输出留在忽略目录。

```powershell
dotnet run --project ../tools/equipment-system/isolated/battle/Probe.csproj
```

Probe.cs 直接编译产品 FightResolver、FightRuleSnapshot、FightReport、正式导出表与对应类型。Context.cs 提供隔离英雄、村庄、文案和输入，未读取玩家档。check.log 的 23 个断言通过，覆盖上表 36 个额外属性的独立或组合计算、狩猎脱钩、9007199254741001 实例 ID、零值兼容及同场同输入再算一致。该检查没有验证真实三槽制造、升星合算、角色移动、原生绑定、界面和播放，没有使用正式整体验收轮次。先前离线全量试编时存在并行开发中 UIHero 方法未完成的错误，最终编译以主工程统一证据为准。
