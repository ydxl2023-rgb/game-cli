# R1 集中修复 · Excel 服务隔离复做

2026-12-16，在冻结候选之外，使用 Miniwow 已安装的 UnityCLI Excel 服务，对三张工作簿的业务行重新执行逐行预检和应用，并逐格比对。正式源表、原生成工具、Unity 工程和存档均未改写。此记录补充 [配置记录](README.md) 中的初次制作方法，不改变该次制作的事实。

## 原件与复现

本机产品目录下的 `client/Library/GameCLI/TowerSystem/provider/` 存放隔离宿主和原始回执。执行 `python -X utf8 client/Library/GameCLI/TowerSystem/provider/validate.py` 会新建一次本机隔离记录。宿主只接受本轮三个输入表及其原有表头，且校验共享表尾确为本轮行。它没有通用写回功能。

- `Provider.cs`、`validate.py`、`Provider.csproj`、`ExcelData.cs` 保存调用器、预检与比对过程、构建文件和服务所需 DTO。
- `20261216-180144/plan.json` 是按原配置重新投影、由项目 prepare_regions.encode 编码的业务输入。
- `20261216-180144/*.jsonl` 共 379 份，每条含输入、原服务返回的数据和消息，操作顺序为单行 dry-run 后紧跟同一行 apply。
- `20261216-180144/summary.json` 记录 10 页逐格比对、原件和隔离文件哈希、服务及宿主哈希。该目录还保留分片与合成后的完整工作簿供复查。

## 调用机制

项目 `tools/tower-system/chapter/issue.py` 引用 `tools/explore-system/configuration/prepare_regions.py` 中的 apply_plan。后者按差异调用 UnityCLI.exe。目标包 `client/LocalPackages/com.oathx.unitycli/UnityCLI~/UnityCLI/command/ExcelCommand.cs` 的 ExecuteAsync 实际经 CLIClient.SendAsync 将请求发给 Editor 的 /excel 路由。为保持本次 Editor 独占，隔离宿主用 .NET 10 直接编译原包 `Editor/Services/UnityCliExcelService.cs` 和 `Editor/Bridge/UnityCliBridgeRequest.cs`，使用原 BridgeDtos 中的 Excel 数据结构，仅为路径解析提供 Application.dataPath。此处没有启动 Editor 或发送 HTTP 请求。

原服务 DoInsert 只解析一个 JObject，DoSet 一次一格，DoDelete 可按条件删除多行。没有一次请求批量插入多行的接口。宿主对每一行分别调用原 UnityCliExcelService.Execute 两次，要求干跑未修改、实写已修改、行号与字段数量准确、无 issues。没有修改服务实现。

为避免重复解压逐渐增大的整表，塔表在隔离区按每片最多 32 行处理。临时页保留原工作簿结构，使用表头 ID 的临时副本定位首行，避免空表 insert 覆盖第三行类型。临时定位行不进入最终工作簿。C# 宿主按原行号拼接服务实际写出的完整行，使用同一服务 LoadWorkbook 和 SaveSheet 读写隔离文件。两张共享表在确认本轮新增行确为末尾且内容相同后，仅在隔离副本移走这部分并重新逐行插入。Python 未写入单元格或合并行，仅准备计划、复制输入、运行宿主及回读核对。

## 结果

|范围|实际预检行数|实际应用行数|
|---|---:|---:|
|propTower 八页|11,913|11,913|
|propCommonText 新文案|20|20|
|propFunctionSystem 注册行|1|1|
|合计|11,934|11,934|

三张表 10 页共 118,553 个回读单元格位置的值逐格相同，包含原表头、字段类型、既有行、其他人的新增文案和本次所有业务数据。按原表文件 SHA-256 前后核对无变化。隔离文件重新压缩后的文件字节与原件不同，保留原件供冻结候选继续使用。本次验证只覆盖 Excel 服务写入与单元格语义，不代替正式安装、Unity 编译、业务实跑或独立验收。
