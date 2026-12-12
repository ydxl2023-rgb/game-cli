# Buff 粒子生命周期对应

本记录为开发者实际源码复核及待验边界，不是 Unity 或独立验收签收。主工程实际冻结与原档保护按 A/R 租约进行；以下离线包不修改冻结候选。

| 实读原方法 | 目标方法 | 沿用机制与必要差异 | 检查与提交点 |
| --- | --- | --- | --- |
| `BattleBuff.OnDestroy`、`LoadParticle` | `BattleLaneEffects.ChangeBuff/ClearBuffs`、`AttachBuff` | 原 `IsLoop` 才随 Buff 移除立即回收，非循环效果留到自己的期限；目标用已有 `liveEffects` 和 `BattleEffectView.Tick` 管理，不另建粒子池或计时器。 | `buff-particle-lifecycle-01` 缓存已有 `ParticleSystem.main.loop` 结果，修复已挂接一次性粒子被截断。 |
| `BattleEntity.Destroy` → `SetActive(false)` → `KillCurStateSeq` | `ChangeBuff`、`ClearBuffs` | 原调用 `DOTween.Kill(seq,true)`。独立审查进一步反编译目标 DOTween，发现其 Complete 默认 Goto 不执行 Sequence 内部 AppendCallback；不能只看 Kill 参数就推导延迟 Attach 会执行。 | 02 对这一点的推论错误，已撤回，不进入主工程。最终产品恢复 01 已核 payload；原 DLL 未取得时不声称延迟边界完全复原。 |
| `ParticleObject.Initialize`、`Update`、`Speed` | `AttachBuff`、`BattleEffectView.Initialize/Tick/SetPlaybackSpeed` | 原遍历包含 inactive 的 PS，任一 loop 决定持续所有权；非 loop 有自身期限。目标沿已有一次倍速转换的 lane 时钟；Animator 与原生 PS 仍使用既有目标实现。 | 没有新增框架 API、配置字段或序列化引用；复用原已编译的 `GetComponentsInChildren<ParticleSystem>(true)`、`main.loop`、`Destroy` 调用。 |
| `BattleCharacterEntity.RemoveBuff/ClearBuffs/Die` | `ChangeBuff`、`ClearBuffs` | 移除逻辑状态后，循环立即回收，非循环继续现有时钟。模型/房间真正销毁时由 Unity 父子所有权一起释放。 | 死亡、换波、场景退出分别核对；不能把逻辑 Buff 生命周期等同于所有一次性粒子的生命周期。 |
| `FreezeBuff.Attach/OnDisable`、`SpriteBuff.Trigger` | `BattleLaneView.Apply`、`ChangeBuff` | Freeze 移除后的 idle/倍速恢复沿 state04；Sprite 使用原 attack，普通 Buff 使用 trigger。原 Sprite 没有单独 Attach 重载。 | 当前正式 11 个 BuffPlay 的 Delay 全为 0；合成的延迟 Freeze、延迟 Trigger 均须声明专项核原顺序，不据此声称已实跑。 |
| `BattleScene` / `ParticleObject` 所属场景释放 | `BattleLaneEffects.Close` | 退出统一销毁所有 lane 所有的表现，不在退出时制造新的暂存粒子。原池回收与目标 Unity 销毁的实现差异不改变经济或战报。 | Close 保持全清；房间/相机/材质/父对象释放在独立 R 实测。 |

有效机制来自 01 payload `89dd1213328a33f825e47071e418080244b275c05cd5514060854cfdca365eb8`，该精确字节的离线 496 源、151 个实际安装程序集及 WidgetGenerator 编译零错误。独立源审又要求仅新增 looping 属性的声明后换行，单独 format03 后最终源码为 `2d5cc61fd032f4dd24017a4f7ee456b00ae5b52f576b9ddfa3ead3ec6963bee3`，机器核对唯一空白差且 CodeVerify 零 issue；后续 A 统一正式编译。02 的 `2a97…` 源码及其封存证据保留为退回版本，禁止集成。没有修改计算、随机流、配置、战报、收据或经济提交。源码漂移仍为 stale 559 文件/196 变化，未刷新基线。

待实际验证：90001、20140 原非循环粒子的 Add→Trigger→Remove 同一次命中仍可见并自然结束；循环移除、死亡清理、倍速、结果页继续计时、Close 全清。90001/20140 属高星技能的声明机制夹具，不冒充当前七名一星英雄自然拥有。全部本轮 11 个 BuffPlay 的 Delay 为 0；不将未证明的正延迟早移除行为纳为已通过或伪称本次自然失败。每项以实际候选、原生对象/时钟与媒体证据签署。

## 晕眩与冻结的独立表现语义

原 Buff10005 与10012 的数字 EffectType 都是2，但10005为 Dizzy4、BuffPlay10005 Type Normal0；10012为 Frozen6、BuffPlay20081 Type Freeze2。实际 `BattleCharacterEntity.AddBuff` 只按 CfgBuffPlay.Type 选择 FreezeBuff，普通 BattleBuff 不改 LocalTimeScale。故数字禁止行动与暂停 Spine 不是同一判断。

独立 R 已按原方法/两条原配置确认 PLAY-R07。`handoff/stun-animation-01.json` 最小移除 IsFrozen 中 effectType2 的表现 fallback，保留原 PlayType2；最终 LaneEffects SHA `fb9d7bdbf200a7cb6afc6318bbfe0c44125f34b5759310fccd06159fbfeaf5e3`，497源/151实际引用编译及CodeVerify通过，数字解算未修改。A当前冻结候选仍为2d5，本修在其R归还后排队，不提前声明已集成。实际1倍/2倍下，Normal晕眩仍禁止数值行动但动画继续；Freeze暂停动画，移除最后Freeze后 idle/当前倍速恢复；留下Normal晕眩不应阻止该视觉恢复。上述原生过程尚待独立验收。
