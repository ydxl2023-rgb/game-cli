# MW-071 技能与派发核查

在产品根运行 `python -B tools/hero-resource-rollout/skills.py`。依赖 openpyxl、UnityPy、imageio_ffmpeg、rg 和本机原包。脚本只更新 [技能行](skills.csv)、[去重媒体键与绑定](skill-resources.csv)、[断言和摘要](skill-validation.json)。运行列保留未逐技能验收，任何静态行均不能证明实际播放。

## 数据口径

- 从 research/config-study/tables/tbhero.json 原序和 tbherostarmaptoskilllist 逐星展开，保留技能顺序、父技能、星级和效果顺序。tbheroskill.Target.Type 20 递归委托，tbheroskilleffect 与 tbheroskillbuff 的 BuffId、ShieldId、数字 Id、TargetBuffId、AddBuffId、Ids 递归去重。Attack 和 Rebirth 单列，其 ID 取 tbhero。无 PlayId 的被动和委托父技能保留空播放引用。
- 对照 propHero 与 propFight 相关 11 张工作表、LanguageConfig 及正式导出，沿用 tools/hero-system/build_battle_growth.py、completion/prepare_playback_config.py 和 playback_projection.py 的投影。校对直接技能槽位、技能/效果/Buff 字段、触发目标、动画和声音数组、隐藏和施法偏移、命中、弹道参数。旧 CastDelay 和本地文字 ID 只比较工作簿与导出，源施法时间另核 SourceCastDelay 和 CastDelays。模型仅比技能相关字段。
- 57 人 1368 映射、570 直接和 12 委托技能、729 效果、575 Buff、105 SkillPlay、50 弹道、10 BuffPlay、22 BuffShow。十组枚举有 93 类，加五种属性修饰效果中的 18 种属性共 111 项，逐类原 ID 集与 MW-070 的 MECHANISM-COVERAGE-TOTAL06.json 相同。治疗系数等非修饰属性不重计。历史 7 组代表播放证据见该文件 playback，适用原候选，未上推到本批全员。
- 原版 HotUpdate/Battle/BattleCharacterEntity 按时间轴调用 AudioManager.PlayAudio、读取 BulletParam.FireTime。现行 FightResolver.Mechanics.CastMechanicsSkill、MechanicsTargets 决定业务技能及目标，BattleLaneView 的动作、施法、声音时钟分别消费 AnimationClips、CastParticleKeys、SoundKeys，排队弹道并在命中处理反馈与 Buff。BattleLaneEffects 通过预制直接引用 PlayCastParticle、PlayHit、QueueProjectiles、ChangeBuff、PlaySound、PlayReaction，EndAction 与 ClearEncounter 清理，Close 停止音源。无新增执行器、加载器或数值变化。

## 原生房间及音频

首次全量核查发现竞技场缺 157 委托播放 2005703、2005704、2005705 及其三个施法键。原生装配后核 39 地图、竞技场、塔的 4305 项英雄播放键及并行数组，并核施法、命中、投射物、Buff、声音及 0.5 反馈增益。未发现其余缺键。143 种粒子键有 144 个实际预制 GUID，ef_yx_1_attack_hit 分别使用 FirstBattle 和 RecoveredSkills 原有版本，按引用分列。原 20065、20066 的 attack_hit 末尾空格保留。146 个原包按 asset-bundles.csv 路径重新计算 MD5、SHA256，并核粒子和声音容器。技能与 Buff 图标核原 URI、图集包、正式路径和 GUID，未重做图集像素比对。原包和正式预制哈希分别保留，未宣称二进制等价或全粒子像素复现。

37 个声音键中，时间轴 A_Sfx_Tree_Impact_01 与受击六声已绑定。UnityPy 读取原 AudioClip，imageio_ffmpeg 解码后六声 PCM 一致，时间轴 WAV 多一个末尾全零的 16 位样本，其余字节一致。格挡、闪避、未命中、暴击按既有分支，MW-073 运行范围见其 AUDIO.md，未重跑。

- 原 BattleHeroEntity.cs 第 131、177 行触发 death、flee，Zombie/BuildingHero.cs 第 565 行读取 ClickSound 随机以 0.5 播放。57 人实际引用五组共 20 个 bark 键，加前两种共 22 个，均从原声音包取得。现行房间声音与主城未查到这些分支的对应派发。需反馈共用战斗和主城基础机制，不能向无关时间轴塞入声音。
- 另八个键只见 AttackSound 配置，无该字段独立触发依据。不可因此补放。共同声音既有时间轴消费另计。
