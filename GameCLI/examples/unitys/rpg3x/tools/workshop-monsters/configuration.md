# 工坊生物配置

`roster.json` 按美术目录的排列顺序登记原始 30 个生物。后续调整平衡时，以 `config/propCharacter.xlsx` 和 `config/propAI.xlsx` 为准。配置工具只为初次登记和同版本复核设计，若已有 ID 的内容不同，会报出冲突并保留现场。

- 28024 至 28053 为怪物 ID，并各自引用同号 AI。类型为 128。沿用三个同职业的整模模板，分别为兽人步兵 28016、狂战士 28014、幼龙 28015。
- 15 个力量近战使用 11001，11 个敏捷近战使用 13001。三首水怪、彩翎风蛇、翡翠鹰身女妖和熔火元素使用远程技能 14001。按职业读取已有 Attr 加等级的 1 至 100 级数据。
- `height` 是目标视觉高度，`scale` 是目标高度除以预制体基准高度 1.7，`radius` 是地面身体半径，按躯干设定，飞行生物不计翼展。属性倍率及奖励是首版平衡值，现有掉落组 1001、1002、1003、1004 分别对应属性系数尾号 3 至 5、6 至 7、8、9。
- 名称使用 `propLegacyLanguage` 的 61012 至 61041，由 e2cs 生成语言键。工具检查英文名、中文解析、技能引用、掉落组和 100 级属性链。不会向已有刷怪组、时间轴事件或关卡自动追加角色。

## 重现

在 rpg3x 路径下使用 PowerShell 7。工具需要项目内 e2cs 和带有 @oai/artifact-tool 的本地 Node 运行环境。以下命令仅对暂存副本导表。初次登记确定要同步时可在最后一行加 `--apply`。

```powershell
$node = Join-Path $HOME '.cache/codex-runtimes/codex-primary-runtime/dependencies/node'
$work = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
New-Item -ItemType Junction -Path "$work/node_modules" -Target "$node/node_modules" | Out-Null
Copy-Item -LiteralPath 'tools/workshop-monsters/configure.mjs' -Destination $work
& "$node/bin/node.exe" "$work/configure.mjs"
```

控制台的 STAGE 目录包含变更前副本、暂存工作簿、导表日志与待发布清单。已有配置全部匹配时再次执行应显示 `Staged []`。发布只同步四张表和它们对应的生成物，Unity 中刷新后再做模型及动作验收。

