# 英雄成长进入战斗

本页记录开发核对与隔离自测。整体验收、原档及媒体结论归英雄系统统一台账。

| 依据 | 产品入口与时点 | 保留边界 |
| --- | --- | --- |
| 原 HeroData.SetData、GetAttribute 与 tbherolevel.Attribute、tbherostar.Attribute、tbattribute.AttributeType、tbtotalattribute.Addition | HeroEntity.ReadBase、BlacksmithEntity.CaptureAttributes 在读取同一村落快照时合并等级和装备原值，再按星级加成取整。裸值与装备增量相加等于合计值，装备增量为两次取整结果之差。 | 沿已批准的战斗生命、攻击、防御三项。最大生命和当前生命分开，读取成长不回血。服务端完整战力公式未恢复，本地展示沿 FightResolver 的归一化满血、攻击与护甲之和，部署排序共用此值。 |
| 原 HeroProxy.GetHeroStarAndTier、GetSkillUnlockStar 以及 tbherostarmaptoskilllist.StarMapToSkillList | HeroEntity.ReadSkills 在获取当前或预览星级时按原顺序取版本。BattleDeploymentEntity.FastDeploy 与 UIBattleDeployment 使用实际战力。BattleMapRosterView 按三小星分阶。 | 旧部署和铁匠页仅有三颗星的显隐绑定，使用阶内星数和原固定图色。地图已有八阶图标。 |
| 原 GroupBattleController.CreateHero、BattleCharacterEntity.GetSkillPlayCfg，tbheroskill.Target、Effects、PlayId 以及 tbheroskilleffect、tbheroskillbuff | BattleEntryEntity.Gather 与 FightResolver.ResolveHunting 在开始时冻结属性和技能。FightRuleSnapshot.FreezeLearnedSkills 只更新本次深复制的技能列表。PrepareMechanics 按实际技能处理开场被动，TakeMechanicsTurn 按冷却使用主动。 | v4 沿用通用效果。v3 单技能仍走已交付模型，已学技能集超出旧模型的线路及狩猎复用通用效果，保持 v3 归一化、回合上限、结算和奖励，带通用效果的报告使用格式 6。v2 首关仍为历史固定伤害。 |
| 现有 FightReport.Capture、CapturePlayback、BattleDeploymentEntity.Swap | 新参与者随战报写入星级、等级、技能版本和开场属性。换位仍按相同 attemptId 与冻结输入重算。 | 星级和技能数组允许历史记录缺失，不从现时英雄回填旧报。副本不扣持久生命，狩猎仍由探索交易在事件处理时提交。 |

## 配置与资源

运行 [build_battle_growth.py](build_battle_growth.py) 默认只核对。加 `--apply` 只向 propFight.xlsx 追加缺行，正式导出走项目原流程。生成器核对已有相关行的全部字段，沿 NextLevelId 和同名校验复用首版本语言 ID，保留重复效果顺序。

- 原 57 人 × 24 星的 1368 组映射包含 570 个直接技能、689 个直接效果。计入委托技能和递归 Buff 后为 582 个技能、729 个效果、575 个 Buff。新增 408、498、365 行。
- 既有模型 125、127、129、133、138、139、143 覆盖 70 技能、84 效果、78 Buff。涉及的非零技能播放、Buff 播放与展示行均已存在。本次未扩充可部署模型或其他 50 人战斗美术。旧部署资格仍要求有战斗模型。
- 集成后再次干跑新增均为 0。逐字段比对 propFight.xlsx 与导出的 FightSkill、FightSkillEffect、FightBuff，含历史怪物行共 614、765、578 行。HeroSkillMap 1368 行顺序与原映射一致。

## 开发自测

本机忽略目录 `client/Library/GameCLI/HeroSystem/dev-battle` 的 Check.cs、Forge.cs、Check.csproj、result.log 为数值自测。直接编译实际战斗解算、战报、成长读取及抽出的 CaptureAttributes 方法，使用正式导出 bytes，村落、满血英雄与文本接口用隔离输入代替。首次编译缺 CommonText，以纯文本 ID 桩隔离后运行。

七名可参战英雄取 1、2、3、4、5、7、10、13、16、19、22、24 星，在 101002、101005 与狩猎检查 252 个参与者投影。比较参战技能和实际动作所用版本，修改外部星级和技能数组后以冻结输入和同场身份重算，formation 逐值一致。示例 125 的二星技能为 1250101 和 1250102，三星加入 1250103，四星第二技能换为 1250202，五星不变，战力依次为 135、143、158、166。此测试未操作用户存档，未验证自然取得、画面或独立签收。

## 第 1 轮集中修复中的投射物核对

原 BattleCharacterEntity.FireBullets 使用 actionData.selectors 和效果列表决定按角色或整队发射。BattleLaneView.Tick 对带 projectile 的非 Buff 动作要求已保存目标；旧 v3 单发动作则由 AdvanceSourceProjectiles 读取原有命中记录。

第 1 轮原始目录 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-093821-party-hero-batch` 中，224-member-identity 确认 139 四星已用 1390202。101003 的第一路需要通用技能，第二、三路仍用 v3 单技能模型。共用 CreateAction 误把全场已加载的投射物写入不带选择序列的旧动作，227-settled-report 中有 13 次，对应 replace-console 的 13 条异常。065-settled-report 中 127 二星同样混合了两套动作，共 20 个不合约动作；natural-console 当次读数为 0，不能将 20 个动作等同于观察到 20 条异常。

将通用投射物快照从 CreateAction 移至 FightResolver.FreezeSelectors。技能委托完成或普攻选定实际目标后，按最终 playId 同时保存目标与投射物。旧动作保持原单发路径，Buff 无弹道。QueueFrozenProjectiles 的目标校验保留，不回写历史战报。

开发离线验证见 `client/Library/GameCLI/HeroSystem/dev-battle/projectile-replay.log` 与该目录下 `obj/projectile/Replay.cs`。按 061/223 属性及 065/227 各自的原编队和场次 ID 重算后，缺目标弹道分别为 0、0，通用弹道分别为 3、8，旧单发分别为 20、13。两份战报的施法者、技能、播放 ID、目标选择、命中顺序、各目标生命与变化值、胜路数均一致。开发自测另覆盖上述 252 个参与者投影并断言通用投射物对应真实线路身份。两个改动文件 CodeVerify oathx-code/13 无问题。实际 Unity 播放与 Console 留待整批复验。
