using Microsoft.Data.Sqlite;

namespace GameCLI.Tasks;

internal sealed record TaskPlan(string Plan, Spec[] Tasks);

internal sealed record Spec(string Id, string Title, string Description = "", string Acceptance = "",
    int Priority = 0, string[]? DependsOn = null);

internal sealed record Ticket(string Id, string Plan, string Title, string Description, string Acceptance,
    int Priority, string Status, string? Agent, string? BlockedReason, string? Evidence,
    string UpdatedAt, string[] DependsOn, string[] WaitingFor)
{
    public bool Ready => Status == Board.Pending && BlockedReason == null && WaitingFor.Length == 0;
}

internal sealed record Change(string At, string Action, string? Agent, string? Previous, string Status, string Note);

/// <summary>One project per file. Each invocation reads a snapshot or owns a single SQLite write transaction.</summary>
internal sealed class Board : IDisposable
{
    internal const string Pending = "未开发";
    internal const string Working = "开发中";
    internal const string Testing = "测试中";
    internal const string Done = "完成";
    internal const string FileName = "tasks.sqlite3";

    private const int ApplicationId = 0x47544B31;
    private readonly SqliteConnection connection;
    private readonly SqliteTransaction transaction;

    public Board(string path, bool init, bool write)
    {
        if (init)
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        else if (!File.Exists(path))
            throw new InvalidOperationException($"未找到任务库 {path}，请先在项目根目录执行 init。");

        connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = init ? SqliteOpenMode.ReadWriteCreate : SqliteOpenMode.ReadWrite,
            DefaultTimeout = 10,
            Pooling = false,
            ForeignKeys = true
        }.ToString());

        connection.Open();
        transaction = connection.BeginTransaction(deferred: !write);
        var app = Scalar("PRAGMA application_id");
        var version = Scalar("PRAGMA user_version");

        if (init && app == 0 && version == 0 && Scalar("SELECT count(*) FROM sqlite_schema") == 0)
            Create();
        else if (app != ApplicationId || version != 1)
            throw new InvalidOperationException($"任务库标识或版本不匹配，未修改 {path}。");
    }

    public void Dispose()
    {
        transaction.Dispose();
        connection.Dispose();
    }

    public void Commit() => transaction.Commit();

    public List<Ticket> List(string? plan = null, string? status = null, string? agent = null)
    {
        if (status != null && status is not (Pending or Working or Testing or Done))
            throw new ArgumentException("状态仅支持未开发、开发中、测试中、完成。");

        return Query("""
            SELECT * FROM board
            WHERE (@plan IS NULL OR plan=@plan) AND (@status IS NULL OR status=@status)
              AND (@agent IS NULL OR agent=@agent)
            ORDER BY priority DESC,seq
            """, Read, ("plan", plan), ("status", status), ("agent", agent));
    }

    public Ticket Show(string id)
    {
        return Find(id) ?? throw new ArgumentException($"任务不存在：{id}");
    }

    public List<Change> History(string id)
    {
        Show(id);

        return Query("""
            SELECT at,action,agent,previous,status,note FROM history WHERE task_id=@id ORDER BY seq
            """, row => new Change(row.GetString(0), row.GetString(1), Text(row, 2), Text(row, 3),
                row.GetString(4), row.GetString(5)), ("id", id));
    }

    public Ticket? Next(string? plan)
    {
        return Query("""
            SELECT * FROM board
            WHERE status='未开发' AND blocked_reason IS NULL AND waiting IS NULL
              AND (@plan IS NULL OR plan=@plan)
            ORDER BY priority DESC,seq LIMIT 1
            """, Read, ("plan", plan)).SingleOrDefault();
    }

    public object Import(TaskPlan plan, bool update)
    {
        if (string.IsNullOrWhiteSpace(plan.Plan) || plan.Tasks is not { Length: > 0 })
            throw new ArgumentException("计划需要名称和至少一个任务。");

        plan = plan with { Plan = plan.Plan.Trim() };
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var changes = new List<(Spec Spec, bool New)>();

        foreach (var spec in plan.Tasks)
        {
            Validate(spec);
            if (!ids.Add(spec.Id))
                throw new ArgumentException($"计划内重复的任务编号：{spec.Id}");

            var old = Find(spec.Id);
            if (old != null)
            {
                if (old.Plan != plan.Plan)
                    throw new ArgumentException($"任务 {spec.Id} 已属于计划 {old.Plan}。");

                if (old.Title == spec.Title && old.Description == spec.Description && old.Acceptance == spec.Acceptance
                    && old.Priority == spec.Priority && old.DependsOn.ToHashSet().SetEquals(spec.DependsOn ?? []))
                    continue;

                if (old.Status != Pending || !update)
                    throw new ArgumentException($"任务 {spec.Id} 内容冲突。仅未开发任务允许通过 import --update 修改。");
            }

            changes.Add((spec, old == null));
        }

        // Insert all nodes before linking them so the file may use forward references.
        foreach (var (spec, created) in changes)
        {
            Execute("""
                INSERT INTO tasks(id,plan,title,description,acceptance,priority)
                VALUES(@id,@plan,@title,@description,@acceptance,@priority)
                ON CONFLICT(id) DO UPDATE SET title=excluded.title,description=excluded.description,
                    acceptance=excluded.acceptance,priority=excluded.priority,updated_at=CURRENT_TIMESTAMP
                """, ("id", spec.Id), ("plan", plan.Plan), ("title", spec.Title),
                ("description", spec.Description), ("acceptance", spec.Acceptance), ("priority", spec.Priority));
            if (!created)
                Execute("DELETE FROM dependencies WHERE task_id=@id", ("id", spec.Id));

            Log(spec.Id, created ? "add" : "update", null, created ? null : Pending, Pending, spec.Title);
        }

        foreach (var (spec, _) in changes)
        {
            foreach (string other in spec.DependsOn ?? [])
            {
                if (Scalar("SELECT count(*) FROM tasks WHERE id=@id", ("id", other)) == 0)
                    throw new ArgumentException($"{spec.Id} 缺少前置任务 {other}。");

                Execute("INSERT INTO dependencies(task_id,required_id) VALUES(@id,@other)",
                    ("id", spec.Id), ("other", other));
            }
        }

        if (changes.Count > 0)
            ValidateGraph();

        int added = changes.Count(entry => entry.New);

        return new { plan = plan.Plan, added, updated = changes.Count - added, unchanged = ids.Count - changes.Count };
    }

    public Ticket? Claim(string? id, string? plan, string agent)
    {
        // An immediate transaction covers both the choice and the write, even across processes.
        if (id == null)
        {
            var active = Query("""
                SELECT * FROM board WHERE agent=@agent AND status IN ('开发中','测试中')
                  AND (@plan IS NULL OR plan=@plan)
                ORDER BY updated_at DESC,seq LIMIT 1
                """, Read, ("agent", agent), ("plan", plan)).SingleOrDefault();
            if (active != null)
                return active;
        }

        var ticket = id == null ? Next(plan) : Show(id);
        if (ticket == null)
            return null;

        if (plan != null && plan != ticket.Plan)
            throw new InvalidOperationException($"任务 {ticket.Id} 不属于计划 {plan}。");

        if (!ticket.Ready)
            throw new InvalidOperationException($"任务 {ticket.Id} 无法领取。{ticket.BlockedReason ?? ticket.Agent
                ?? (ticket.WaitingFor.Length > 0 ? "等待 " + string.Join(", ", ticket.WaitingFor) : ticket.Status)}");

        return Save(ticket, "claim", Working, agent, agent, "");
    }

    public Ticket Move(string action, string id, string agent, string? note, string? evidence, string? from)
    {
        var item = Show(id);
        if (item.Status == Done)
            throw new InvalidOperationException($"任务 {id} 已完成。");

        if (action == "takeover")
        {
            if (item.Agent == null || item.Agent != from || agent == from)
                throw new InvalidOperationException("接手时 --from 必须是当前负责人，且与新负责人不同。");

            return Save(item, action, item.Status, agent, agent, RequiredNote(note));
        }

        if (item.Agent != null && item.Agent != agent)
            throw new InvalidOperationException($"任务 {id} 由 {item.Agent} 负责。");

        return action switch
        {
            "test" when item.Status == Working => Save(item, action, Testing, agent, agent, note ?? ""),
            "rework" when item.Status == Testing => Save(item, action, Working, agent, agent, RequiredNote(note)),
            "done" when item.Status == Testing && !string.IsNullOrWhiteSpace(evidence) =>
                Save(item, action, Done, agent, agent, evidence, evidence: evidence),
            "done" when item.Status == Testing => throw new ArgumentException("完成任务需要 --evidence 验收记录。"),
            "release" when item.Agent != null => Save(item, action, Pending, agent, null, RequiredNote(note)),
            "block" when item.BlockedReason == null =>
                Save(item, action, Pending, agent, null, RequiredNote(note), blocked: note),
            "unblock" when item.BlockedReason != null => Save(item, action, Pending, agent, null, note ?? ""),
            "note" => Save(item, action, item.Status, agent, item.Agent, RequiredNote(note), blocked: item.BlockedReason),
            _ => throw new InvalidOperationException($"任务 {id} 当前为{item.Status}，无法执行 {action}。")
        };
    }

    private void Create()
    {
        Execute($"""
            PRAGMA application_id={ApplicationId};
            PRAGMA user_version=1;
            CREATE TABLE tasks(
                seq INTEGER PRIMARY KEY,
                id TEXT UNIQUE NOT NULL, plan TEXT NOT NULL, title TEXT NOT NULL,
                description TEXT NOT NULL, acceptance TEXT NOT NULL, priority INTEGER NOT NULL,
                status TEXT NOT NULL DEFAULT '未开发' CHECK(status IN ('未开发','开发中','测试中','完成')),
                agent TEXT, blocked_reason TEXT, evidence TEXT,
                created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                CHECK((status='未开发')=(agent IS NULL)),
                CHECK(blocked_reason IS NULL OR status='未开发'),
                CHECK((status='完成')=(evidence IS NOT NULL))
            );
            CREATE INDEX queue ON tasks(status,priority DESC,seq);
            CREATE TABLE dependencies(
                task_id TEXT NOT NULL REFERENCES tasks(id),
                required_id TEXT NOT NULL REFERENCES tasks(id),
                PRIMARY KEY(task_id,required_id), CHECK(task_id<>required_id)
            );
            CREATE TABLE history(
                seq INTEGER PRIMARY KEY,task_id TEXT NOT NULL REFERENCES tasks(id),
                at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,action TEXT NOT NULL,agent TEXT,
                previous TEXT,status TEXT NOT NULL,note TEXT NOT NULL
            );
            CREATE INDEX history_by_task ON history(task_id,seq);
            CREATE VIEW board AS
            SELECT t.*,
              (SELECT group_concat(required_id) FROM dependencies WHERE task_id=t.id) AS dependencies,
              (SELECT group_concat(d.required_id) FROM dependencies d JOIN tasks r ON r.id=d.required_id
                 WHERE d.task_id=t.id AND r.status<>'完成') AS waiting
            FROM tasks t;
            """);
    }

    private static void Validate(Spec spec)
    {
        if (spec == null || string.IsNullOrWhiteSpace(spec.Id) || spec.Id.StartsWith('-')
            || spec.Id.Any(c => !char.IsLetterOrDigit(c) && c is not ('-' or '_' or '.')))
            throw new ArgumentException("任务编号可使用字母、数字、中文、点、下划线和短横线，不能以短横线开头。");

        if (string.IsNullOrWhiteSpace(spec.Title) || spec.Description == null || spec.Acceptance == null)
            throw new ArgumentException($"任务 {spec.Id} 需要标题，说明和验收标准不能为 null。");

        var links = spec.DependsOn ?? [];
        if (links.Contains(spec.Id) || links.Any(string.IsNullOrWhiteSpace) || links.Distinct().Count() != links.Length)
            throw new ArgumentException($"任务 {spec.Id} 存在自身、空白或重复依赖。");
    }

    private void ValidateGraph()
    {
        // Remove satisfied edges in memory. This stays linear even for long chains.
        var links = Query("SELECT task_id,required_id FROM dependencies", r => (Id: r.GetString(0), Parent: r.GetString(1)));
        var children = links.ToLookup(edge => edge.Parent, edge => edge.Id);
        var incoming = links.GroupBy(edge => edge.Id).ToDictionary(group => group.Key, group => group.Count());
        var queue = new Queue<string>(children.Select(group => group.Key).Where(id => !incoming.ContainsKey(id)));

        while (queue.TryDequeue(out var parent))
        {
            foreach (var child in children[parent])
            {
                if (--incoming[child] == 0)
                    queue.Enqueue(child);
            }
        }

        var waiting = incoming.FirstOrDefault(pair => pair.Value > 0);
        if (waiting.Key != null)
            throw new ArgumentException($"循环依赖阻止了任务 {waiting.Key}，整批变更已取消。");
    }

    private Ticket Save(Ticket item, string action, string status, string agent, string? owner, string note,
        string? blocked = null, string? evidence = null)
    {
        Execute("""
            UPDATE tasks SET status=@status,agent=@owner,blocked_reason=@reason,evidence=@evidence,
                updated_at=CURRENT_TIMESTAMP WHERE id=@id
            """, ("status", status), ("owner", owner), ("reason", blocked), ("evidence", evidence), ("id", item.Id));
        Log(item.Id, action, agent, item.Status, status, note);

        return Show(item.Id);
    }

    private void Log(string id, string action, string? agent, string? previous, string status, string note)
    {
        Execute("""
            INSERT INTO history(task_id,action,agent,previous,status,note)
            VALUES(@id,@action,@agent,@previous,@status,@note)
            """, ("id", id), ("action", action), ("agent", agent), ("previous", previous), ("status", status), ("note", note));
    }

    private static string RequiredNote(string? note)
    {
        return !string.IsNullOrWhiteSpace(note) ? note : throw new ArgumentException("请用 --note 写明原因或进度。");
    }

    private Ticket? Find(string id)
    {
        return Query("SELECT * FROM board WHERE id=@id", Read, ("id", id)).SingleOrDefault();
    }

    private static string? Text(SqliteDataReader row, int i) => row.IsDBNull(i) ? null : row.GetString(i);

    private static string[] Links(SqliteDataReader row, string name) =>
        Text(row, row.GetOrdinal(name))?.Split(',') ?? [];

    private static Ticket Read(SqliteDataReader row) =>
        new((string)row["id"], (string)row["plan"], (string)row["title"], (string)row["description"],
            (string)row["acceptance"], (int)(long)row["priority"], (string)row["status"],
            row["agent"] as string, row["blocked_reason"] as string, row["evidence"] as string,
            (string)row["updated_at"], Links(row, "dependencies"), Links(row, "waiting"));

    private SqliteCommand Command(string sql, (string Key, object? Value)[] values)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (key, value) in values)
            command.Parameters.AddWithValue("@" + key, value ?? DBNull.Value);

        return command;
    }

    private void Execute(string sql, params (string Key, object? Value)[] values)
    {
        using var command = Command(sql, values);
        command.ExecuteNonQuery();
    }

    private long Scalar(string sql, params (string Key, object? Value)[] values)
    {
        using var command = Command(sql, values);

        return Convert.ToInt64(command.ExecuteScalar());
    }

    private List<T> Query<T>(string sql, Func<SqliteDataReader, T> read, params (string Key, object? Value)[] values)
    {
        using var command = Command(sql, values);
        using var rows = command.ExecuteReader();
        var result = new List<T>();

        while (rows.Read())
            result.Add(read(rows));

        return result;
    }
}

