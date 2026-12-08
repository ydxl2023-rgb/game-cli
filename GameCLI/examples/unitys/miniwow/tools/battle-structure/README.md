# Battle 完整目录迁移

已完成用户指定的Battle结构整理：唯一迁移子Agent实现，主会话独立最终审查。基线 `9e0ac109`，本轮不提交、推送、发布或启动其他系统。

- 源码 `Systems/BattleEntry/` 整体迁到 `Systems/Battle/`，统筹类型改为 `BattleSystem`。
- 资源 `Widgets/BattleEntry/` 整体迁到 `Widgets/Battle/`，全部518个既有GUID保留。
- 入口实体、入口Widget/VM、入口事件及BattleEntry配置表职责准确，名称保留。
- Report中的Resolver实现归入 `FightResolver.Legacy.cs`，最终40份C#（原39份加1份职责提取）。
- Excel、正式导出、Editor作者、可复跑脚本及当前规范同步；旧存档、JSON、VM/Metadata契约保持。
- 原生保存本产品原缺失的WidgetSettings扩展程序集配置，解决实选Inspector复验发现的缺口。

最终交付见 [DELIVERY.md](DELIVERY.md)、依据见 [MECHANISMS.md](MECHANISMS.md)。[MIGRATION-VALIDATION.json](MIGRATION-VALIDATION.json) 与 [FINAL-FILE-MAPPING.csv](FINAL-FILE-MAPPING.csv) 覆盖1016个迁移文件；[FINAL-CANDIDATE.json](FINAL-CANDIDATE.json)冻结最终正式输入。[INVENTORY.json](INVENTORY.json)和[FILE-MAPPING.csv](FILE-MAPPING.csv)是开工盘点历史，不是未实施的当前状态。

[EVIDENCE-INDEX.json](EVIDENCE-INDEX.json)列当前原始CLI/业务快照/真实指针/五段录像，[USER-PROTECTION.json](USER-PROTECTION.json)与[USER-RESTORATION.json](USER-RESTORATION.json)列本轮最新双保护及逐值恢复。原档、录像、DLL/PDB/RSP和缓存均在被忽略的Library内。
