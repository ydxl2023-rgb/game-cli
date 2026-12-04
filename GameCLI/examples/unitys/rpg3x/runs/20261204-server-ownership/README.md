# LocalServer 数据库所有权修正

GamePlugin 只保留 LocalServer 字段，构造时传 Application.persistentDataPath 与 Application.version。LocalServer 读取 CONST_LOCAL_DATABASE_FILE 并创建私有 DataBaseService；Dispose 清理授权并释放数据库，重复调用安全。数据库路径、schema 和业务协议保持不变。

acceptance 复用上一阶段19项真实生成/RPC/SQLite测试。测试构造时临时替换文件名常量以使用独立数据库，随后恢复；每次服务器关闭后额外验证数据库已被释放，并执行第二次 Dispose。产品没有新增注入数据库的旁路构造。

运行：在 acceptance 目录执行 dotnet run --project Acceptance.csproj。结果 results.txt。Unity 编译和 Console 另行检查；本轮为所有权调整，不重复场景表现测试。

规范更新：skills/oathx/rpc-protocol/SKILL.md 的“本地服务器所有权”是当前明确规则，rpg3x-migration/SKILL.md 主入口引用。长期执行依靠这些持久文件，不把聊天记忆当作可靠约束。
