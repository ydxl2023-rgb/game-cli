# MW-024 编队编辑只读审查

本轮禁止Play，未修改交付代码、预制或存档。审核的是candidate-read.json所列源码读取版本；root仍在修改开发，不将该版本称为最终验收。

## 已核对的机制

- BattleDeploymentEntity拷贝初始阵容而不直接暴露数组，保存原stage和attempt，接受交换才减少动作数，耗尽或无效选中不变。当前3次动作策略来源原片可见3次，表中作为本地离线策略，未伪称已取得原服目标选择算法。
- FightRuntime只有屏幕已装配、尚未进入Ready、页面ready且未departure才接受交换。交换没有HomeVillage.SettleFight/TaskProgress等持久化调用，不会直接发通关、金币或掉落。
- ChangeDeployment按旧/新instanceId映射已有SkeletonAnimation和血条，没有再创建参战模型；更新头像、名字、等级、战力、职业和结果肖像。统计按钮从deployedReport取当前阵容，未遗留初始path闭包。portal已存在时不重复施法建门。
- 点击头像显示的实际数据来源当前冻结participant；替换按钮由于本地无reserve未启用。操作plate只是原界面的一部分，缺少完整HeroDetailCom的职业星级、装备、技能和属性展示，不得称原服弹窗完整还原。

## 交回开发的缺陷

**failed：交换重新读取当前配置，破坏冻结match快照。** BattleDeploymentEntity复制了初始FightParticipant的level/power/tradeType/displayHeight/instanceId等，Swap却把它们转回只有modelId/health的临时HeroEntity，再调用当前Config的FightResolver.Resolve。Resolve重新读fightModel、fightRule、fightLane、fightWave及play config，participant级别/战力/职业/显示高度和战斗规则、敌阵、动作ID均可能变化。结果只覆盖attemptId。因此同配置测试通过不证明冻结不变；需要使用本场冻结规则、名单和初始属性重算。只把结果hero属性补回也不能防止动作/敌人/版本漂移。

**可见行为差异：未交换的第三名也被设置run、arrived=false。** ChangeDeployment循环三路都SetGatheringRoute/SetAnimation(run)，即便该instanceId原地不动。原BuildingGameMode SwapHero按两名参与者变更目标。应让未换位者保持idle与arrived，以免出现多余短促跑姿。

**异常边界待定：** entity已成功Swap及扣减动作后才执行ChangeDeployment。若导航采样/资源映射在ChangeDeployment抛错，报告字段尚未赋next，而entity已变；UI回调也无统一退场。这是部分提交路径，需要验证原作者场景/资源输入已足够阻止它，或提供恢复/退出路径。

## 证据边界

开发dev-party-actions-1显示3间房内model映射133/129/125、无通关、金币19000、收据空；这属于开发证据，本轮没有独立实际点击或运行。独立验收仍须观察三次真实Swap后2/1/0、第四次不消费、同attempt、模型身份/异初血量与统计一致、退出后相机/房间基线，以及存档原生双备份校验。原村庄原指纹尚未找回。
