// In-memory interfaces for dependency isolation. No game save or gameplay progress is accessed.
public class HomeVillageEntity : ITaskRewardReceiver
{
    public bool Grant(Config.Task row) { throw new NotSupportedException(); }
    public bool HasTaskReceipt(int id) { throw new NotSupportedException(); }
    public (Dictionary<int,int> forged,int other) CaptureEquipment() { throw new NotSupportedException(); }
}

static class MiniwowStore
{
    public static TaskCollectionSave committedTasks;
    public static bool reject;
    public static TaskCollectionSave LoadTasks() { return committedTasks; }
    public static void SaveTasks(TaskCollectionSave saved)
    {
        if (reject)
            throw new InvalidOperationException("test failure");
        committedTasks = saved;
    }
}

public static class TaskChecks
{
    private sealed class Receiver : ITaskRewardReceiver
    {
        public TaskEntity target;
        public int calls;
        public bool Grant(Config.Task row)
        {
            calls++;
            Check(target.Claim(this) == TaskClaimResult.InProgress, "nested claim");
            return calls > 1;
        }
    }

    private static int checkedQueries;
    private static long oldScans;
    private static long newScans;

    private static void Check(bool ok, string name)
    {
        if (!ok)
            throw new InvalidOperationException(name);
    }

    private static TaskProgressReported For(TaskEntity task)
    {
        var row = task.configuration;
        return new TaskProgressReported {
            taskId = row.ID,
            condition = row.TaskConditionType,
            param1 = row.Param1,
            param2 = row.Param2,
            param3 = row.Param3,
            value = row.FinishValue
        };
    }

    private static void Compare(TaskCollectionEntity owner, TaskProgressReported query)
    {
        var actual = owner.GetProgressCandidates(query);
        var all = owner.GetTasks();
        int index = 0;
        foreach (var task in all)
        {
            if (task.status != TaskStatus.Active || task.configuration.TaskConditionType != query.condition
                || (query.taskId != 0 && task.configuration.ID != query.taskId))
                continue;

            Check(index < actual.Length && ReferenceEquals(task, actual[index++]), "candidate identity/order");
        }
        Check(index == actual.Length, "extra candidates");
        oldScans += all.Count;
        newScans += actual.Length;
        checkedQueries++;
    }

    private static void All(TaskCollectionEntity owner)
    {
        var actual = owner.GetActiveTasks();
        int index = 0;
        foreach (var task in owner.GetTasks())
        {
            if (task.status == TaskStatus.Active)
                Check(ReferenceEquals(task, actual[index++]), "village order");
            Compare(owner, For(task));
        }
        Check(index == actual.Length, "village length");
        foreach (ETaskConditionType kind in Enum.GetValues(typeof(ETaskConditionType)))
        {
            Compare(owner, new TaskProgressReported { condition = kind });
            Compare(owner, new TaskProgressReported { condition = kind, taskId = -1 });
        }
    }

    public static void Run(string tables)
    {
        Excel.Load(tables);
        var owner = new TaskCollectionEntity();
        var negative = new TaskProgressReported { taskId = -1, value = -1 };
        Check(owner.GetProgressCandidates(negative).Length == 0, "empty task behavior");
        owner.OpenChapter(1);
        owner.Save();
        All(owner);
        try
        {
            owner.GetProgressCandidates(negative);
            throw new Exception("missing negative error");
        }
        catch (ArgumentOutOfRangeException error)
        {
            Check(error.ParamName == "value", "negative report name");
        }

        var first = owner.GetTask(60001);
        var message = For(first);
        message.taskId = 0;
        var outer = owner.GetProgressCandidates(message);
        Check(outer.Length > 1 && ReferenceEquals(outer[0], first), "broadcast");
        int count = outer.Length;
        Check(first.Apply(message) && !first.Apply(message), "repeat");
        var next = owner.GetProgressCandidates(message);
        Check(next.Length == count - 1 && ReferenceEquals(next[0], outer[1]), "nested completion");
        int side = Excel.taskConfig.Values.First(row => row.TaskConditionType == message.condition
            && !Excel.taskChapterConfig[1].TaskIDs.Contains(row.ID) && row.FinishValue > 0).ID;
        Check(owner.Dispatch(side) && !owner.Dispatch(side), "duplicate dispatch");
        var inner = owner.GetProgressCandidates(message);
        Check(inner.Length == count && inner[^1].configuration.ID == side, "nested dispatch");
        Check(outer.Length == count && outer[0] == first && outer[^1] != inner[^1], "retained outer");
        All(owner);
        first.Restore(0, TaskStatus.Active);
        All(owner);

        var guide = owner.GetTask(60101);
        Check(guide.Apply(For(guide)), "guide progress");
        Check(owner.QueueDialogue(guide) && !owner.QueueDialogue(guide), "one dialogue");
        var receiver = new Receiver { target = guide };
        Check(guide.Claim(receiver) == TaskClaimResult.Rejected, "rejected");
        Check(guide.Claim(receiver) == TaskClaimResult.Claimed, "accepted");
        Check(guide.Claim(receiver) == TaskClaimResult.AlreadyClaimed && receiver.calls == 2, "idempotent");
        Check(owner.GetProgressCandidates(For(guide)).IsEmpty, "claimed");
        MiniwowStore.reject = true;
        try
        {
            owner.Save();
            throw new Exception("missing failure");
        }
        catch (InvalidOperationException e) when (e.Message == "test failure")
        {
            Check(owner.GetTask(60001) != first && owner.GetPendingDialogues().Count == 0, "rollback");
            Check(!owner.IsActive(side) && owner.IsActive(60101), "rollback activity");
        }
        MiniwowStore.reject = false;
        first.Apply(message);
        All(owner);
        foreach (var task in owner.GetChapterTasks())
            task.Restore(task.configuration.FinishValue, TaskStatus.Claimed);
        Check(owner.AdvanceCompletedChapter() && owner.chapterId == 2, "chapter transition");
        All(owner);
        owner.Save();
        var fresh = new TaskCollectionEntity();
        fresh.Restore();
        All(fresh);
        owner.Destroy();
        Check(owner.GetProgressCandidates(message).IsEmpty && owner.GetActiveTasks().IsEmpty, "clear");

        foreach (var chapter in Excel.taskChapterConfig.Values)
        {
            var instance = new TaskCollectionEntity();
            instance.OpenChapter(chapter.ID);
            All(instance);
            instance.Destroy();
        }

        Console.WriteLine($"PASS chapters={Excel.taskChapterConfig.Count} queries={checkedQueries} oldScans={oldScans} candidates={newScans}");
        Console.WriteLine("PASS nested range, negative, repeat, activation, dialogue, claim reentry, save failure, chapter, restore, release");
    }
}
