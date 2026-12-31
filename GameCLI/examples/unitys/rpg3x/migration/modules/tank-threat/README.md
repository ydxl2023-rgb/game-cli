# 战士坦多目标覆盖与威慑印记（2026-12-29）

用户要求：战士坦不能只盯着单个敌人。拉怪时先对自己仇恨范围内全部目标攻击一次，并通过 BUFF 持续建立巨大仇恨。

## 最终行为

- 首领和持盾同伴共享逻辑；以当前 SwordShield 武器形态和已配置 GuardPolicy 识别坦克。其他形态沿用原自动攻击。
- 先选择范围内尚未被自己有效命中过的参战怪，全部覆盖后才重复攻击已有目标；同阶段按漏怪/不稳优先级、距离和 actorId 排序。新增参战目标立即进入未覆盖优先级。
- “参战”来自真实战斗接触或同阵营存活英雄已建立的正仇恨。未参战的路过怪、超出守护半径或怪物检测范围的目标不加入轮转。仍沿用 CanEngage、技能条件和原行为树追击/施法流程。
- 成功的敌对伤害帧给存活目标添加 source-specific `TalentBuff`（30101）。未命中和闪避不算覆盖，选择目标本身不添加标记。重复命中不会叠出多份同源标记。
- 首次命中及每秒脉冲：将坦克仇恨提高至跨过当前最高存活竞争者对应的正常转火门槛，再追加 `攻击力 × 100`。已有更高仇恨也会继续追加。沿用怪物独立仇恨列表和同值 actorId 规则，不添加新的并行仇恨系统。
- 这是普通仇恨，不是不可抗拒的强制攻击状态。原有强制嘲讽、施法完成后选目标及 Boss 规则继续生效。
- 标记名义持续 8 秒，合法战斗内每次脉冲刷新；不因普通持续战斗时间超过 8 秒而丢失已覆盖状态。坦克死亡、目标死亡/移除、脱战、切换非坦克武器、超出 18 米或失去合法检测条件后停止并移除。已有累积仇恨仍按原仇恨系统处理，不回滚历史仇恨。

## 数据与源码

`config/propAI.xlsx`，AI 10001 的 GuardPolicy 增加：

|字段|值|含义|
|---|---|---|
|markBuff|30101|命中覆盖和持续仇恨的 BUFF 标识|
|markSeconds|8|刷新后的名义时长|
|markIntervalMs|1000|逻辑脉冲间隔|
|markLeadAttack|100|追平/跨过转火门槛之后追加的攻击力倍数|

`config/propBuff.xlsx` 新增 30101，单层、时长 8 秒；不额外添加图标、特效或显示层逻辑。技能伤害、冷却、怒气、角色数值及其他技能未改。

使用 UnityCLI Excel API 对源表先 dry-run 再写入，e2cs 输出至暂存目录后核对整个表格 JSON：AI 仅原 GuardPolicy 四个参数改变，Buff 仅新增一行。同步 AIConfig/BuffConfig 的相关 bytes、JS 和 `Assets/Scripts/Config/client` 生成类，未手改生成代码。

源码：`HomeVirtualWorld.Threat.cs`；在 `MonsterControl.Select` 的原选技流程中加入坦克目标优先级，在实际 `ApplyDamage` 的未命中判定之后记录接触，使用现有 `Give/Aura/UpdateTraining/EndTalent` 管理生命周期。`TakeLead` 增加可选正常转火门槛处理，既有嘲讽调用维持原语义。`GuardRisk` 支持评估实际坦克而非总是把首领当作坦克。

参考机制：MonsterBehavior 的 Select → InRange/Chase → Cast 行为树、怪物原有 AddHatred/TakeLead/GetPriorityTarget、TalentBuff 同源归属及脉冲清理。产品差异是新增用户明确要求的多目标覆盖和极高持续仇恨。development 源码漂移检查为 current（559 个文件）。

## 验证范围

`Assets/Editor/TankThreatVerification.cs` 使用全新的内存 HomeVirtualWorld，配置战斗字段后调用真实 MonsterControl.Select、ApplyDamage、UpdateTraining 和 GetPriorityTarget，不改当前场景或用户存档。

实测三个近距离参战目标按 10、11、12 各命中一次；未提前重复。以 20 Hz 固定点时间推进 241 步，覆盖 12 次脉冲和超过名义 BUFF 时长的活动战斗。竞争者仇恨提高到上亿后仍能在脉冲后获得正常转火。覆盖新参战目标、Boss 普通仇恨、未命中不标记、同源不重复、超距、武器变化、脱战、死亡、首领输出形态及持盾同伴。

这是隔离模拟验证，没有逐个游戏关卡进行长时间实战平衡审核。极大突发仇恨最多等待下一次脉冲；异常强制目标规则仍有其原优先级。

原始证据：`runs/20261229-tank-threat/combat-validation.json`、`configuration-validation.json`、Excel dry-run/write 记录、e2cs.log 及 new-code/new-architecture 检查报告。新增文件定向静态检查通过；全工程历史代码规范和架构问题另行保留，不将本次战斗验证描述为全工程规范清零。
