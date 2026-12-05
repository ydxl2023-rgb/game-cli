# 角色与战斗配置迁移

目标源表在项目 config 目录。21 张表包含 3,583 条旧客户端有效记录，场景表另保留当前主城记录。逐表行数见 runs/20261201-combat-config/export-comparison.txt。300 多条技能和角色描述使用的旧语言数字 ID 由 propLegacyLanguage 关联 CN、EN、KR、CNTC，中文内容由项目 e2cs 自动提取到 propLanguage。保持原有 Login/Home 入口和现有本地化键。

旧表共享数字 ID 的记录按旧客户端最终生效的数据迁移，其他符号名保存在 LegacyAliases 列。旧 SCENE_HOME 的数字 ID 10002 使用 SCENE_HOME_V0 别名，与本项目 SCENE_HOME（1）指向同一个 Home.unity。其余旧场景保留原路径。关卡场景和战斗资源的加载随玩法模块接入验证。

数值列表使用 List<int> 或 List<double>。嵌套结构、稀疏天赋槽和混合类型列使用 JSON 文本。MissingFields 保存原 Lua 行中缺省字段的名字，便于还原缺省值以及显式零值、空字符串的区别。接入战斗逻辑时应按列结构读取这些数据。

## 导表和核验

1. read-xls.ps1 用项目随附的 ExcelDataReader 只读读取旧 .xls 的全部工作表。snapshot.lua 通过旧工程自带的 Lua 5.1 解释符号 ID、枚举和嵌套数据，得到旧客户端实际值。
2. convert.py build 生成 Excel 源表。此次在临时副本批量生成后执行项目 config/bin/Release/net8.0/e2cs.exe，参数为 -i <配置源目录> -o <导出目录> -f Config -l propLanguage.xlsx。经验证的输出同步到 config/data、client/Assets/Scripts/Config 和 client/Assets/Data/Jsons/Excels。
3. convert.py source 与 snapshot.lua 的 RPG3X_XLS_CHECK 校验比较旧工作簿和旧客户端的 67,028 个字段，6 个浮点尾差详见 source-comparison.txt，均保留客户端实际倍率。convert.py verify 逐行检查导出主键、字段值、缺省标记、列表、JSON 结构及语言文本。旧 LoginServer、FunctionSystem、CommonText 与原 28 个 Language 键均逐条一致。
4. references.py 对部署后的 bytes 检查 639 处直接引用，明细见 references.json。Unity 编译通过。Play Mode 通过 GamePlugin 实际启动后从 Config.Excel 回读角色、属性、技能、怪物因子、副本、章节、关卡和场景。结果见 play-mode.json，本轮 Console 错误数为 0。

本轮验证范围为 Unity Editor 本地配置。复杂效果的战斗执行、关卡资源及 Player 打包仍待对应模块验收。
