---
name: rpg3x-excel
description: RPG3X 项目中读写 RPG3X 的 prop*.xlsx、迁移旧 xls、运行 e2cs、同步语言与核对客户端 bytes。
---

# Excel 配置与导出

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

先检查工作表、列类型、主键、别名、公式和语言键。旧 xls 用 ExcelDataReader 比对 Lua 最终值。保留 MissingFields、稀疏槽、显式零和已有语言键。变更前保存源表副本，优先对临时副本预演。

## 实施

从产品根运行 `config/bin/Release/net8.0/e2cs.exe -i <源表副本目录> -o <暂存目录> -f Config -l propLanguage.xlsx`，检查 tools/e2cs/Program.cs 与实际输出。合并语言后仅同步相关产物至 config/data、client/Assets/Scripts/Config、client/Assets/Data/Jsons/Excels。禁止手改生成类或 bytes。

## 验收

逐行核对主键、类型、外键、枚举、JSON、语言与新旧差异。当前 e2cs 标量 bool 存在漏赋值，AutoCast 用 int 1/0 映射 bool。技能改动执行 [导出检查](scripts/check_skills.py)，以产品根为参数。最后在 Play Mode 读取 Config.Excel 并验证正反两类技能。

按需查阅 [combat-config](../../../examples/unitys/rpg3x/migration/modules/combat-config/README.md)、[hailstorm](../../../examples/unitys/rpg3x/migration/modules/hailstorm/README.md)。
