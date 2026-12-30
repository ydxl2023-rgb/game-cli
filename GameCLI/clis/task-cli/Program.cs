using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GameCLI.Tasks;

internal static class Program
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    private const string Help = """
        项目开发任务  task-cli [--project 目录] [--json] 命令

        init                                      创建项目本地任务库，已有任务保留
        import 计划.json [--update]               导入计划，--update 仅更新未开发任务
        add ID 标题 [--plan 名称] [--priority 数字] [--depends ID,ID] [--description 说明] [--acceptance 验收标准]
        board [--plan 名称]                       按状态查看进度、负责人和阻塞原因
        list [--plan 名称] [--status 状态] [--agent 名称]
        show ID | history ID                     查看任务或变更记录
        next [--plan 名称]                        预览下一个可执行任务
        claim [ID] [--plan 名称]                  无编号时先续办本人任务，否则领取
        test ID [--note 说明]                     提交测试
        rework ID --note 原因                     测试失败，退回开发中
        done ID --evidence 验收记录               测试通过，完成任务
        note ID --note 内容                       保存进展和下一步
        release ID --note 原因                    交回待领队列
        block ID --note 原因 | unblock ID         暂停或恢复排队
        takeover ID --from 旧负责人 --note 原因   显式接手中断的任务

        领取及后续操作用 --agent 名称 指定执行者，也可设置 GAMECLI_TASK_AGENT。
        状态为 未开发 → 开发中 → 测试中 → 完成。优先级数值越大越先做。
        """;

    public static int Main(string[] args)
    {
        Console.InputEncoding = new UTF8Encoding(false);
        Console.OutputEncoding = new UTF8Encoding(false);
        bool json = args.Contains("--json");
        try
        {
            var request = new Request(args);
            object? data = Execute(request);
            if (json)
                Console.WriteLine(JsonSerializer.Serialize(new { ok = true, data }, Json));
            else
                Print(data);

            return 0;
        }
        catch (Exception e)
        {
            if (json)
                Console.WriteLine(JsonSerializer.Serialize(new { ok = false, error = e.Message }, Json));
            else
                Console.Error.WriteLine(e.Message);

            return 1;
        }
    }

    private static object? Execute(Request request)
    {
        string action = request.Action;
        if (action == "help")
            return Help;

        bool write = action is not ("board" or "list" or "next" or "show" or "history");
        string path = DatabasePath(request.Get("project"));
        var input = action == "import" ? ReadPlan(request.Args[0]) : null;
        using var board = new Board(path, action == "init", write);
        string? plan = request.Get("plan");
        string? id = request.Args.FirstOrDefault();
        string? agent = request.Get("agent");
        object? result = action switch
        {
            "init" => new { database = path },
            "import" => board.Import(input!, request.Get("update") != null),
            "add" => Add(board, request),
            "list" => board.List(plan, request.Get("status"), agent),
            "board" => Summarize(board.List(plan), path),
            "show" => board.Show(id!),
            "history" => board.History(id!),
            "next" => board.Next(plan),
            "claim" => board.Claim(id, plan, request.Owner()),
            _ => board.Move(action, id!, request.Owner(), request.Get("note"), request.Get("evidence"), request.Get("from"))
        };

        board.Commit();

        return result;
    }

    private static string DatabasePath(string? folder)
    {
        var directory = new DirectoryInfo(folder ?? Environment.CurrentDirectory);
        if (!directory.Exists)
            throw new DirectoryNotFoundException($"项目目录不存在：{directory.FullName}");

        return Path.Combine(directory.FullName, ".gamecli", Board.FileName);
    }

    private static TaskPlan ReadPlan(string path)
    {
        var text = path == "-" ? Console.In.ReadToEnd() : File.ReadAllText(path);

        return JsonSerializer.Deserialize<TaskPlan>(text, Json) ?? throw new ArgumentException("计划为空。");
    }

    private static Ticket Add(Board board, Request request)
    {
        int priority = int.Parse(request.Get("priority") ?? "0", CultureInfo.InvariantCulture);
        string[]? links = request.Get("depends")?.Split(',', StringSplitOptions.TrimEntries);
        var spec = new Spec(request.Args[0], request.Args[1], request.Get("description") ?? "",
            request.Get("acceptance") ?? "", priority, links);
        board.Import(new TaskPlan(request.Get("plan") ?? "日常开发", [spec]), false);

        return board.Show(spec.Id);
    }

    private sealed record Overview(string Database, int Total, int Ready, int Blocked,
        Dictionary<string, int> Counts, List<Ticket> Tasks);

    private static Overview Summarize(List<Ticket> items, string path)
    {
        var states = new[] { Board.Pending, Board.Working, Board.Testing, Board.Done };

        return new Overview(path, items.Count, items.Count(t => t.Ready), items.Count(t => t.BlockedReason != null),
            states.ToDictionary(state => state, state => items.Count(t => t.Status == state)), items);
    }

    private static void Print(object? data)
    {
        switch (data)
        {
            case null:
                Console.WriteLine("当前没有可领取的任务。可用 board 查看进行中、等待依赖或暂停的任务。");
                break;
            case string text:
                Console.WriteLine(text);
                break;
            case Overview board:
                Console.WriteLine($"共 {board.Total} 项    已完成 {board.Counts[Board.Done]}    可领取 {board.Ready}    暂停 {board.Blocked}");
                foreach (var (status, count) in board.Counts)
                {
                    Console.WriteLine($"\n【{status}】 {count}");
                    foreach (var item in board.Tasks.Where(t => t.Status == status))
                        PrintRow(item);
                }
                break;
            case IEnumerable<Ticket> tasks:
                foreach (var task in tasks)
                    PrintRow(task);
                break;
            case Ticket task:
                PrintRow(task);
                if (task.Description.Length > 0)
                    Console.WriteLine($"说明    {task.Description}");
                if (task.Acceptance.Length > 0)
                    Console.WriteLine($"验收    {task.Acceptance}");
                if (task.DependsOn.Length > 0)
                    Console.WriteLine($"依赖    {string.Join(", ", task.DependsOn)}");
                if (task.Evidence != null)
                    Console.WriteLine($"记录    {task.Evidence}");
                break;
            case List<Change> events:
                foreach (var e in events)
                    Console.WriteLine($"{e.At} UTC  {e.Action}  {e.Agent}  {e.Status}  {e.Note}");
                break;
            default:
                Console.WriteLine(JsonSerializer.Serialize(data, Json));
                break;
        }
    }

    private static void PrintRow(Ticket item)
    {
        string state = item.BlockedReason != null ? "暂停 · " + item.BlockedReason
            : item.WaitingFor.Length > 0 ? "等待 " + string.Join(", ", item.WaitingFor)
            : item.Ready ? "可领取" : item.Agent!;

        Console.WriteLine($"  {item.Id}  {item.Status}  {item.Title}  [{item.Plan} · 优先级 {item.Priority}]  {state}");
    }
}

internal sealed class Request
{
    private readonly Dictionary<string, string> options = new(StringComparer.Ordinal);

    public string Action { get; }
    public string[] Args { get; }

    public Request(string[] args)
    {
        var words = new List<string>();
        for (int i = 0; i < args.Length; i++)
        {
            string token = args[i];
            if (!token.StartsWith("--", StringComparison.Ordinal))
            {
                words.Add(token);
                continue;
            }

            string key = token[2..];
            string value = "true";
            if (key is not ("json" or "update" or "help"))
            {
                if (++i >= args.Length || string.IsNullOrWhiteSpace(args[i]) || args[i].StartsWith("--", StringComparison.Ordinal))
                    throw new ArgumentException($"参数 {token} 缺少值。");

                value = args[i].Trim();
            }

            if (!options.TryAdd(key, value))
                throw new ArgumentException($"参数 {token} 重复。");
        }

        Action = Get("help") != null || words.Count == 0 || words[0] == "-h" ? "help" : words[0];
        Args = words.Skip(1).ToArray();

        if (Action == "help")
            return;

        var (min, max, allowed) = Action switch
        {
            "init" => (0, 0, ""),
            "import" => (1, 1, "update"),
            "add" => (2, 2, "plan priority depends description acceptance"),
            "board" or "next" => (0, 0, "plan"),
            "list" => (0, 0, "plan status agent"),
            "show" or "history" => (1, 1, ""),
            "claim" => (0, 1, "agent plan"),
            "done" => (1, 1, "agent evidence"),
            "takeover" => (1, 1, "agent note from"),
            "test" or "rework" or "note" or "release" or "block" or "unblock" => (1, 1, "agent note"),
            _ => throw new ArgumentException($"未知命令 {Action}，请执行 --help。")
        };

        if (Args.Length < min || Args.Length > max || Args.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException($"请检查 {Action} 的参数，使用 --help 查看示例。");

        foreach (string key in options.Keys)
        {
            if (key is not ("project" or "json") && !allowed.Split(' ').Contains(key))
                throw new ArgumentException($"{Action} 不支持 --{key}。");
        }
    }

    public string? Get(string key) => options.GetValueOrDefault(key);

    public string Owner()
    {
        var owner = Get("agent") ?? Environment.GetEnvironmentVariable("GAMECLI_TASK_AGENT");
        if (string.IsNullOrWhiteSpace(owner))
            throw new ArgumentException("请指定 --agent 名称或设置 GAMECLI_TASK_AGENT。");

        return owner.Trim();
    }
}

