# 本地开发任务 CLI

每个项目使用自己的 `.gamecli/tasks.sqlite3`。计划文件适合评审和版本管理，任务状态、负责人、历史与测试记录保存在本机。任务库和游戏存档彼此独立。工具使用 .NET 8、C# 和 Microsoft.Data.Sqlite，不需要启动 Unity。

## 在 rpg3x 查看进度

```powershell
Set-Location G:\Works\GameCLI\GameCLI\examples\unitys\rpg3x
.\tasks.ps1
.\tasks.ps1 next
.\tasks.ps1 history CLI-01
.\tasks.ps1 --json board
```

项目入口由 PowerShell 7 启动 C# 程序。缺少构建产物或源码更新时会先执行 Release 构建。首次构建需要 .NET SDK 8 或更高版本和 NuGet 依赖。在新的工作副本中先执行 `.\tasks.ps1 init`，再导入计划。初始化已有任务库不会重置进度。

## 制定计划

为一次明确的委托准备一个 UTF-8 JSON 文件。示例仅说明格式，未加入项目队列。

```json
{
  "plan": "远征回归示例",
  "tasks": [
    {
      "id": "QA-01",
      "title": "准备隔离存档",
      "priority": 10,
      "description": "准备已解锁狮鹫的本地存档副本。",
      "acceptance": "能够从副本进入关卡，原存档保持不变。"
    },
    {
      "id": "QA-02",
      "title": "检查远征期间的村庄",
      "priority": 20,
      "dependsOn": ["QA-01"],
      "acceptance": "关卡运行时村庄无新敌人，返村恢复正常。"
    }
  ]
}
```

```powershell
.\tasks.ps1 import .\plans\example.json
.\tasks.ps1 board --plan 远征回归示例
.\tasks.ps1 list --status 未开发
.\tasks.ps1 show QA-02
```

- 编号在同一项目中唯一。可以引用同批次后面的任务或已入库的其他计划任务。缺失依赖、循环依赖、重复编号和冲突都会使本批导入整体回滚。
- 重复导入相同内容保留进度。`import 文件 --update` 只允许修改未开发任务的标题、描述、验收、优先级和依赖。省略一项不会将它从数据库移除。
- 单项可用 `add ID "任务标题" --plan "计划名" --priority 10 --depends A,B --acceptance "验收条件"`。只要任一前置任务未完成，该项就不能领取。就绪任务中，优先级数字较大者排在前面，同优先级按入库顺序。
- `next` 只查询。领取时使用 `claim`，由 SQLite 事务在同一次操作中挑选并锁定任务。并行执行者应使用不同的名字。

## Agent 开发与交接

```powershell
$env:GAMECLI_TASK_AGENT = 'codex-a'
.\tasks.ps1 claim --plan 远征回归示例 --json
.\tasks.ps1 note QA-01 --note "已准备副本，下一步验证关卡入口"
.\tasks.ps1 test QA-01 --note "准备验证"
# 实际执行验收，通过后再记录结果
.\tasks.ps1 done QA-01 --evidence "填写实际检查结果和可复核的日志路径"
.\tasks.ps1 claim --plan 远征回归示例 --json
```

1. 在用户授权的计划范围内工作。无编号的 `claim` 优先返回本人的未完成工作。交接时用 `show` 和 `history` 读取要求与上次进展。显式 `claim ID` 只领取未开发且条件已满足的任务。
2. 状态依次为未开发、开发中、测试中和完成。测试失败用 `rework ID --note "失败原因"` 退回开发中。完成需要提供非空验收记录。工具保存记录，实际测试由执行者完成。
3. 暂时无法继续时用 `block ID --note "原因"`。任务回到未开发并暂停，等待它的任务也不可领取。其他独立任务仍能执行。`unblock ID` 恢复排队。`release ID --note "交接说明"` 直接交回可领取队列。
4. 负责人中断后可以使用原名恢复。更换负责人时用 `takeover ID --agent codex-b --from codex-a --note "接手续测"`，保留开发或测试状态。负责人是本地协作标识，具备文件权限的人均能操作，不能用于身份认证。
5. 自动化使用 `--json`。成功返回 `{"ok":true,"data":...}` 和退出码 0，失败返回 `{"ok":false,"error":"..."}` 和非零退出码。无可执行项时 `next` 或 `claim` 返回 `data: null`，结合 `board` 确认是否仍有阻塞或别人在处理的任务。时间以 UTC 保存。

CLI 负责排队、交接和留存验收证据。它不会启动后台 Agent、执行计划文字中的命令或自动提交代码。运行中的 Agent 可以持续按本流程领取下一项，后续会话可从数据库继续。

## 其他项目和自测

在仓库根目录运行以下命令。通用 CLI 默认使用当前目录，可用 `--project` 指向已存在的项目目录。计划文件路径相对于终端当前目录，`import -` 从标准输入读 JSON。

```powershell
dotnet build GameCLI/clis/task-cli/TaskCLI.csproj -c Release
$cli = '.\GameCLI\clis\task-cli\bin\Release\net8.0\task-cli.exe'
& $cli --help
& $cli --project 'G:\路径\已有项目' init
& $cli --project 'G:\路径\已有项目' board
.\GameCLI\clis\task-cli\tests\Smoke.ps1
.\GameCLI\clis\task-cli\tests\Recovery.ps1
```

两组测试均使用临时目录。测试覆盖跨项目隔离、并发领取、状态和证据约束、任务交接、千项依赖链与更新回滚。迁移机器时需另行备份本地任务库，单独导入 JSON 计划不会恢复个人进度。

