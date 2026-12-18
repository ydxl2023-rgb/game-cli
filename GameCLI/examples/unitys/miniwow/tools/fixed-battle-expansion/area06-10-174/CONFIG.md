# 正式配置与重算

产品目录下使用 pwsh.exe 7，DOTNET_ROLL_FORWARD=Major。原表按 tbbattlearea.Boss 展开，地区 6 跳过已有 16 关，地区 7～10 全取。输入见 [input.json](input.json)。174 个入口同时覆盖 522 路及 522 组三路共享的波次，普通与精英保留 8 个候选身份，正式消费者按 [来源规则](SOURCE.md) 选取。

|源表|工作表增量|
|---|---|
|propRecruit|BattleEntry 174|
|propFight|FightRule 174，FightWave 522，FightLane 522，FightSettlement 130，复用 44|
|propFight|FightModel、FightModelSkill 各 1392，FightPlay 12，沿用现有技能和全部 10 种弹道|
|propCommonText|CommonText 134，含四区说明|
|propLanguage|官方导表产物，保留本次开发前 9370 行|

复现顺序如下。先按 [资源步骤](ASSETS.md) 取得实测 bindings。工作簿写入命令仅在制作时执行，复核只需 verify 和报告脚本。Library/GameCLI/Fixed174/before 保存写入前的四个工作簿。正式导表前比对 input/propLanguage.xlsx 与用户修改版本哈希一致。未编辑生成代码和 bytes。

```pwsh
$env:DOTNET_ROLL_FORWARD='Major'
$d='tools/fixed-battle-expansion/area06-10-174'
python -X utf8 $d/config.py --apply
& ./tools/town/export-scene-config.ps1
python -X utf8 $d/config.py --verify --staged
python -X utf8 $d/config.py --verify
python -X utf8 $d/input.py
python -X utf8 $d/report/build.py
```

复用 fight_config.stage 和 append_text 的 Excel 服务试写、追加、逐行回读。recruit/verify.py 从原始数组获取地区 3～10 期望集合，沿用精确集合比较。e2cs 正式生成并经项目脚本安装。暂存与正式回读均通过，旧随机战 223 项保留。独立复核见 Fixed174/review/excel.json、R1-config.json。任务止于 63825，TaskChapter[40].NextChapterID 仍为 0。

源码漂移检查为 stale，559 文件。保留 Fixed174/drift.json。参考工程 XPluginManager 泛型与类型装卸、事件派发和目标 GamePlugin.ReadConfigFiles、TryGetExcelFields 仍由现有配置机制负责。产品按 TextAsset 和 IConfigData 的名字及数据类型查找 Excel 字段，拒绝缺表、重复和类型不符。未扩展插件、运行时系统或刷新共享基线。原生制作采用 InstallFixedBattles 增量入口、CreateScenery 原包地形和 BindPage 并行数组，保留前批工具入口。
