# 怪物目录整理（2026-12-29）

按用户要求统一怪物资源为每角色一个目录；Treant 保持原状，其余 8 个 Warband 角色从旧单数 Monster 目录迁入 Monsters。

```text
Assets/Data/Monsters/
  Treant/                         原树人包不变
  Bandwagon/                      战车主 FBX 保留源文件名 BandWagon.fbx
  Berserker/
  Drake/
  Grunt/
    Grunt.fbx
    Grunt.prefab                  原 Battle/Grunt.prefab，仍是实际玩法入口
    Grunt.OverrideController
    Animations/Default/           原动作和源 controller，保留文件名与片段名
    Prefabs/Grunt Standard.prefab 原始外观预制
  HeadHunter/
  HogRider/
  Minion/
  Warlock/
  Shared/
    Materials/Standard.mat
    Texture/RegularTexture.png
```

`MonsterDirectoryMigration.cs` 位于客户端 Assets/Editor，沿用已读的 TreantAssetSetup/OrcMaleAssetSetup 的显式 Library 请求机制，以及 AssetDatabase、PrefabUtility 和隔离 PreviewScene。差异仅为资源移动和只读验证，不制作新模型、不改变动画或创建业务状态机。

`prepare.py` 在移动前记录 42 次目录/文件操作、107 个文件的 GUID 和 SHA256，备份配置源与时间轴；已迁移后禁止重新运行准备阶段覆盖原计划。原动画文件名和主模型文件名保留，避免默认片段名或 FBX 子资源标识发生变化。

Unity 空闲编辑模式下，`Library/MonsterDirectoryMigration.request` 内容 `move` 表示一次性迁移，`validate` 表示重新验证。迁移使用 AssetDatabase.MoveAsset，清空后通过 AssetDatabase.DeleteAsset 删除旧目录。文件夹创建也使用 AssetDatabase。没有对旧源工程或购买资源工程进行写入。

`update_configuration.py` 将 propCharacter.xlsx 的副本中 22 个路径单元格改为新路径，先以 e2cs 导出到暂存目录。比较整个 CharacterConfig JSON，确认除路径映射之外没有语义差异后，使用 `--apply` 同步源 Excel 和相关生成类、bytes、JS；同时更新当前技能时间轴。源表中没有改动角色数值、技能、AI 或动作设计。原配置副本始终保留在证据目录。

相关导入/矿工制作工具和 SkillTimelineExporter 已更新。历史 runs 中当时的配置与路径保留，活动资源、当前表格生成物与制作入口不再使用旧路径。没有重建发布 AssetBundle 或执行 Player 构建；下次发布需按正常流程重新生成资源索引与资源包。

证据目录：`../../runs/20261229-monsters-layout`。

- `asset-migration.json`：107 个资源、42 次移动，旧目录已移除。
- `subassets-before.json`：移动前的所有 GUID/local fileID/类型/名称签名，移动后全量核对一致。
- `excel-cell-changes.json`：22 个源单元格修改。
- `configuration-semantic-differences.json`：空数组，除路径之外无配置变化。
- `unity-report.json`：8 个实际战斗 Prefab 的材质、蒙皮骨骼、Avatar、控制器和脚本引用；22 处角色路径及 8 处时间轴路径可解析。
- `editor-code.json`、`editor-architecture.json`：本次新增 Editor 工具的定向静态检查。全工程检查不覆盖已有代码问题的修复，本次没有修改运行时代码。

本次资源内容 SHA256、GUID 和 Unity 子资源标识全部不变，因此不重复设计或逐帧重新审核已有动作；不启动用户存档或更改当前场景。
