# 圣印属性与战斗核算

## 依据和边界

原包研究目录为 `research/code-study/managed/decompiled/HotUpdate`。下列文件列出本次读取时的 SHA-256 前 16 位。

| 原方法 | 核查结果 |
| --- | --- |
| Zombie/StatueProxy.cs 1F30052270DF44DD，RequestStatueInit、RequestTotemReplace、RequestStatuePartUpGrade、RequestStatuePartQuick | 成功回包按定义 Part−1 维护装备与部位。替换使用实例 ID，交换原实例和新实例。错误码未通过 CatchError 时无成功更新，空快速结果仅提示。 |
| Zombie/UIStatueDetailCom.cs 10BDF491D899CC5F，Refresh | 仅已装备状态展示当前部位强化属性，另列定义和实例 attrList。UIStatueStrengthenCom.OnShow 跳过空位。 |
| Zombie/UIAttributeCheckView.cs 4217F1F5BAC7DEE3，ChangePage、RefreshTotalAttributes、SetAttrs | 调用 RequestStatueTotalAttribute，读取 zfoocs/StatueTotalAttributeResponse 的 baseAttributes、addAttributes，按 AttributeID → AttributeType → DataType 区分绝对值与百分比。RefreshRuneTotalAttributes 另接符文响应，当前 ChangePage 未调用。 |
| Zombie/HeroProxy.cs 4C6E02CFFE120FBE，OnHeroAttributeUpdateNotice、GetHeroesByTrade | 收取服务器逐英雄属性、战力与当前生命，HeroData.UpdateAttribute 替换相应值。职业用原 TradeType。 |
| Zombie/DungeonProxy.cs 00AADED4481C61EF，EnterGroupBattle、RecordProgress | 以 ack.battleMeta 转为战报，收集参战者 ID，另行记录进度。以上方法未暴露服务器属性叠加或战力换算公式。 |

核对 `research/config-study/tables` 中 tbtotem、tbstatuepart、tbtotemattributelib 的全部属性引用，关联 tbattribute 与 tbtotalattribute。仅涉及 15 个 Absolute 类型。盾战、盗贼、法师、猎人、牧师依次对应 Trade 0、1、3、2、4，分别为 43xx、47xx、45xx、46xx、44xx 组的攻击、生命、护甲。产品通过 StatueAttribute.Trade、BaseID 匹配 BlacksmithHero.Trade 和 4100、4101、4107。词条可能与宿主职业不同，按词条自身 ID 归属。

development 的 Fight/Actors/ActorEntity.InitAttrs 通过 XNumerical.ApplyAttrs(Dictionary<int,int>) 为本地演员初始化连续属性位。目标包该重载按条目数创建数组再写索引，未提供职业映射或结算公式。保留 Miniwow 的离散 Excel ID 和既有战斗快照，不向演员写入第二套数值。源码漂移检查为 stale，未刷新参考基线。目标 XEntityManager.QueryEntity 缺失会抛异常，当前属性投影直接使用调用方已获取的村庄，既支持事务副本也支持预览，无新增管理器查询、事件、异步回调和清理责任。

## 产品接入

HomeVillageEntity.StatueAttributes 逐个读取 inStatue 实例、当前部位和已存词条。ReadStatueAttributes 为总览输出独立字典，基础组为定义和部位，附加组为词条。服务器分组算法不可见，按原详情的来源分组。每次从原数据投影，取消、未装配和已替换实例不贡献。旧档恢复、去重和词条补齐由村庄事务负责。

BlacksmithEntity.CaptureAttributes 复用现有固定值层，职业匹配后合入对应原单位值，按 checked 检查溢出。HeroEntity.ReadBase 计算 `floor((等级固定值 + 装备固定值 + 装备固定词条 + 圣印固定值) × (10000 + 星级加成 + 装备加成) / 10000)`。沿用本项目离线公式。未再向 modifiers 写入圣印，避免触发第二次技能加成。原战报字段 equipmentAttack、equipmentHealth、equipmentArmor 表示相对未装配基值的总增量，equipmentIds 仍仅为铁匠装备。

HeroCard.Totals、HeroStat.Capture、HeroEntity.ReadMaxHealth、编队战力排序和战前输入共享结果。Commit → MigrateHealth 保留真实当前生命并在上限下降时封顶，装备不会凭空治疗。BattleEntryEntity.Gather、ResolveHunting、HomeVillageEntity 的塔及竞技场入口用本次 CaptureAttributes 冻结输入。FightResolver.CreateAlly → NormalizeHero 以生命向上取整、攻击和护甲向下取整后求和作为战力。ResolveTeams 对塔及竞技场己方按上限满血开战，敌方 CreateGuard 读取敌方配置。旧首关 101001 保留 v2 预设伤害和百分比生命规则，冻结装备与战力，未将旧固定伤害改为 v3 攻防算法。历史战报和已冻结出战数据均不回写。

## 开发隔离验证

在产品目录运行 `python tools/statue-system/battle/check.py`，复用 equipment-system/isolated/battle 的 .NET 项目和 DTO，直接编入生产战报解算器及属性枚举，按函数边界抽取生产 CaptureAttributes、ReadBase、ReadSkills、StatuePartId 及实例类型，读取正式 bytes。夹具提供独立库存、等级、星级、装备和英雄生命。初跑夹具自身 blacksmith 属性循环序列化，增加 JsonIgnore 后通过，后续加测固定 v3、狩猎和全职业。原始日志、15 份战报与输入哈希保存在 `client/Library/GameCLI/StatueSystem/battle/{raw.log,reports.json,results.json}`。本目录 results.json 为本次结果副本。仅两份产品源码本地 CodeVerify oathx-code/13 检查 0 项，正式全量和 Unity 由集成记录覆盖。

同一组 20 级 1 星、无铁匠装备的 125、129、133、139、143。下表为 125 的原单位和实算战报。狩猎仅使用 125。伤害统计按该角色施放动作的负生命变化求和，受目标剩余生命与可出手次数影响。固定场次身份由产品产生，各次随机事件有差异时以当前原片和战报为准。

| 指标 | 仅持有 | 装配 10102，部位 10001 | 强化至 10002 |
| --- | ---: | ---: | ---: |
| 攻击 / 最大生命 / 护甲 | 94 / 850 / 84 | 322 / 1764 / 198 | 327 / 1784 / 201 |
| 战报攻击 / 最大生命 / 护甲 | 31 / 148 / 14 | 107 / 307 / 34 | 109 / 310 / 34 |
| 战力 | 193 | 448 | 453 |
| 固定 101002 v3 伤害 | 103 | 149 | 150 |
| 固定 101005 v4 伤害 | 179 | 328 | 328 |
| 塔 10001 伤害 | 0 | 35 | 38 |
| 竞技场机器人 1 伤害 | 0 | 81 | 82 |
| 狩猎 1 伤害 | 1 | 1 | 1 |

另核 57 名英雄各自配置上限与五个绿色部位交叉的 285 组归属、同职业 127 同步生效、卸下后清零、换回保留强化、10104 的跨职业 4700 词条 11 点仅给盗贼、JSON 重读和战报深拷贝。升至二星并叠加装备词条 41，攻击按 `floor(327 × 10800 / 10000) = 353`。没有使用玩家数据，未验证自然获取、真实操作、整档重启或 Unity 动画，不能据此签署独立验收。
