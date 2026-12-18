# 后续内容使用契约

固定战、随机房间、塔和竞技场共用正式 HeroID、FightModel、HeroSkillMap 和含委托的 FightPlay 闭包。主城 ActorID 不是英雄 ID，125 为特殊入口。详情与战斗可有不同原生副本，按各消费者 GUID 回查源载荷。使用 [模型表](models.csv) 和 [技能表](skills.csv) 确定挂点、动作、原施法名、命中、弹道和音量。不要按数组位置推算英雄或删掉原名称尾空格。

新房间须同时核英雄身份、模型、mesh、血条挂点、技能及按名施法、Buff 和声音。重新生成竞技场时先更新 arena-system/battle/prepare.py 的现行输入，避免使用早期 29 人缓存。必要时通过 MiniwowHeroResourcesSetup 的 preview-arena 和 apply-arena 在停止的目标 Editor 按现有机制补齐，再按源表校验。保留既有 .meta。原生工具仅对已复核的 UIFight 和 Tower 房间契约适用。

正式主线仍止于 63825。未改固定战或 223 个已启用随机副本，未开放 41 章。现有英雄身份可以继续作为内容输入，158 自制采矿及声音实测、逃跑事件和动态未签范围见 [BLOCKERS](BLOCKERS.md)。测试副本不作为后续主线接续档。
