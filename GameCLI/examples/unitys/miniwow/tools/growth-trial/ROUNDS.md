# MW-040 唯一轮次台账

2026-12-15，以下时间为 UTC。开工工单 planned，未发现既有本单轮次。上限 3，已用 1。MW-054 仍 blocked 3/3，MW-076 保持原结论。两项都没有新轮次。证据基准 client/Library/GameCLI/MW040。用户档仅留本地双镜像。

## 开发与预检

- 02:25 左右首份工作簿就绪。首次 e2cs 缺少 .NET 8，沿用进程级 DOTNET_ROLL_FORWARD=Major。新增头像、原碎片途径后完成最后一次导表，export4.log、config4.log。Task 表保持 1397 行，只有 70005、70008 名称语言键因去重变化，分别核对仍为成长试炼、竞技场。43 个既有 TaskRewardDisplay 值不变，追加 8 条。
- 02:32～02:40 编译、原生制作与开发期集中修正。compile1、console1 暴露 VList.Any 不支持，改下标。code1 修正文档和排版，code4 末个 OX010 已修复。home-dry、home 完成两份公共预制。ui2 初次保存拒绝无主贴图的粒子，核原 UVModule 后按 Sprite 引用校验。dry4、apply4 完成原生页面、行和材质。compile5、console5 无错误。没有手写 Unity YAML、生成表类或 bytes。
- code5.log 为全工程 oathx-code/13，417 个手写文件，错误 0、review 11。OX017 为 GamePlugin 未启用条件分支。OX020 逐处复核，GamePlugin 拒绝缺表，ActorEntity 和 HomeEntity 检查出生配置，BattleEntryEntity、BattleRandomMapCellView 与 ExploreEntity.RandomEvent 检查可空事件和池化数据，UIBlacksmith.Deal 和 UIHero 对无物品、技能拒绝操作，HomeScene 检查装配，TaskEntity 缺奖励接收方返回 MissingRewardReceiver。均非本单新增分支。arch5.log 覆盖 518 文件、18 系统，问题 0。架构静态扫描不解析所有生成代码、反射、接口间接调用、未激活预处理分支及 Systems 外装配。另核 Master 登录激活和卸载、实际导表、Unity 编译。
- cases.log 隔离运行 CalendarCases.csproj，真实导出表，日期边界、重复日期、空收据往返、进度 ID、五档分数阈值、重复位和无权益、空封存。没有调用玩家经济和真实发奖，不能签署正向领取、失败回滚或跨期实玩。
- 02:40:32～02:42:46，20261215-024032-preflight，133.730 秒。复用 MW-036 共用历史待领检查点及原受保护脚本。005～013 真按钮领取 61194、共用奖励、功能提示和自动预览，014 受控异常完成封片。手领命中 3.171368 秒，关闭 5.424368 秒。017～020 入口 104 重开。完整停止重启后 022～024 保留原结果。003、016、024 查 85 行、Int64、61422 未领取、试炼路由 Invalid、收据零。未将 61194 当作试炼收据。
- 初查状态时根 CLI 不支持 run，改用 client/Library/UnityCLI/UnityCLI.exe。域重载期间已有重试处理连接超时与端点切换，未改工具。仅一次受保护预检。命令行只读跟踪大日志一次卡住，已结束该读取进程，不涉及录制或 Unity。

## R1 整体候选

02:43 交接。candidate01.json 共 12537 项，SHA256 b4b4311cf7569a65d2a8362654026aa3e89ea4e270b75d1748e6af4c8c5f87bc。覆盖 client/Assets、ProjectSettings、Packages、LocalPackages、源表、本单和共用验收脚本、导表入口。原工具 freeze.py 沿用原排除规则，增加本单目录，文档不在产品哈希内。

- 02:43:44～02:45:15，20261215-024344-R1，90.617 秒。独立验收者独占启动和恢复。历史 61194 领取后原档，仅核共用活动布局、射线和锁定。1080×2160、2340 几何，2400、2400 模拟安全区和 1920 点击真实共用活动日签，命中点见 shared-pts.json。027 无失败用例。此处不是试炼的日签。入口 104 由既有 ClickEntry 调用，无独立入口顶层射线证明。
- 预检及 R1 的 restoration.json 均为 exactNamespace、exactTyped 真，备份未激活、无录制 PID、Unity 停止且未暂停，Console 错误零。原生命名空间 SHA256 dae9e06543a8a7996d12fc23f583c242b635dee682b706b157027b85b28d31ee，类型化值 SHA256 1d69c251efa05cb84fa58d982fed1aebd0948b84393502546f62fd0dc66e0f93。每次独立创建保护，不复用前一轮镜像。

## R1 结论及集中修复

共用可达项通过。未发现已实证的试炼产品运行失败。正式脚本 027 失败清单为空。独立审片确认三段原片与哈希，短屏首充锤顶裁切但标题和关键输入完整，未改无关页面。独立规范退回两项，固定任务状态不应以整数流转，关闭数组应按共享规范逐行声明。业务未验和缺证另列。02:47 至 02:49 集中改为 TaskStatus，按实际奖励层持有关系合并关闭，离线用例引用 Unity 编译的枚举，矩阵明确招募与集结的真实计数位置。

## R2 独立差异复核

02:49:40 左右冻结，约 02:50:40 完成，约 1 分钟。candidate02.json 共 12537 项，SHA256 3339981259dc50613bce97a639b12eea4068f7a4ef274cb5ca31564d0dd72f29。变化为四个产品源文件、两份隔离检查文件、矩阵脚本及 CSV。code6、arch6、compile6、console6 和 config-final 通过。独立复核 12537 项无漂移，audit-r2.log 与 cases-final.log 的 23 项一致。修复项均通过。未改预制、入口门槛或历史档受保护操作，沿用 R1 的共用范围，没有再次 Play。stop-final.json 与 no-active.json 确认停止、未暂停、无备份和录制。

**已用 2/3，保留 1 轮，blocked。** 试炼正向业务、拒绝与恢复、四档及安全区实际页面、动态和原片仍缺，详见 INDEPENDENT.md 第 3 项。只有在获准的后续章节自然抵达 61422、具备真实消费者和相应期次后才恢复本单联验。无授权调整前不重复相同阻断，不计为自然通关。
