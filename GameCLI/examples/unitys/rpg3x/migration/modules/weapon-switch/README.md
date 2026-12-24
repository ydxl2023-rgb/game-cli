# 武器快捷预览（2026-12-09）

用户确认先用快捷键验证角色表现，不接正式装备界面、不保存装备。

进入Home后，Q选择上一个、E选择下一个方案；数字1–0仍为技能快捷键。方案由现有Item配置与当前Hero外观生成，当前装备在首位，包含SwordShield、Bow、DoubleSword、MagicWand、NoWeapon、TwoHandSword。双手方案目前配置选择的是双手斧，其控制器名称为TwoHandSword。外观覆盖不修改HeroEntity.equipment、属性、职业或SQL，重进Home恢复正式装备。

HeroEntity.GetAvatar(weaponIds)生成独立外观：null保留装备，空数组徒手。HomeWeaponPreview从表中按controller和主副手分组，选择现有最低ID模板，不新造道具。HomeWorld.RequestWeaponSwitch负责加载；HomeDisplayWorld拥有新模型；旧技能结束命令先交给旧shape消费，再于frameProduced边界替换模型、控制器、技能时间线与相机跟随对象。位置、朝向、逻辑Actor和输入对象保持。加载期间拒绝新的预览及技能请求，加载失败回调释放请求，关闭时释放待装模型并拒绝迟到回调。

ActorShapeFactory始终创建去除AnimationEvent的运行时clip副本；初始持武器直接进Fight，徒手进Idle。更换后的逻辑时间线来自对应武器原始动画，不复用剑盾时长。当前实际覆盖34条：Bow5、DoubleSword8、MagicWand6、SwordShield8、TwoHandSword7。NoWeapon没有这些技能的实际override，未映射动作明确拒绝，避免旧动作或空打击；这不是新增其他职业技能/战斗规则。

资源保留原目录及GUID，新增24项。既有AlphaBlend/AlphaBlend_2Pass已适配SRPDefaultUnlit，无需本次再改shader。原工程一项OnAnimationEvent("Hide")没有接收实现，明确审计后跳过；既有材质缺失纹理保持原始问题记录，未造替代资源。资源、事件与运行证据位于runs/20261209-weapon-switch，外观资源审计位于runs/20261209-weapon-preview。

验收：真实登录Home，物理E键切换及逐方案循环，六方案模型/控制器/实际Attack1片段/逻辑时长一致，旧模型释放，位置不变，正确回Fight或Idle；物理Q键在攻击中反向切换，旧执行终止且输入对象/朝向保持；准备阶段异常送达失败回调；Hero.Capture前后一致；加载中关闭无遗留。Unity PASS ALL，Console 0 error，CodeVerify 0 error。未做Player构建；不是正式装备穿戴或其他职业技能业务。临时探针归档后移除。

## Home 巡逻英雄拔武器

加伦等配置 peaceful 的剑盾英雄巡逻时将原剑盾挂在 Boy01 的 backpackShield01 上，其他驻村英雄仍隐藏手持武器。接敌后停止巡逻，播放旧工程的 EquipChange，在动作进度达到 45% 时将剑盾移回原手部挂点并恢复握持姿势。逻辑层按对应动画片段长度换算等待帧数，等待结束才允许攻击。连续换目标无需反复拔武器。恢复巡逻或死亡时收起武器。村长手动切换和关卡战斗沿用原流程。

原始动画来自 Art/Controller/Animations 和 Art/Heros/Boy01/Animations。双手剑时长约 1.33 秒，其余形态约 1.17 秒。无武器形态保留动画资源，空手角色跳过拔武器等待。
