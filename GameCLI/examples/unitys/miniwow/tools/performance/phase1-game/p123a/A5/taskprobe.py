"""Insert a read-only command in an isolated AuditProbe. Does not publish observations."""
import argparse
from pathlib import Path

HERE = Path(__file__).resolve().parent

METHODS = r'''
    /// <summary>Checks one frozen selection against the previous full scan, without executing Apply.</summary>
    /// <param name="collection">Live collection resolved for this command only.</param>
    /// <param name="all">One reference snapshot in the original order.</param>
    /// <param name="observation">Identity and condition to test.</param>
    /// <param name="log">Machine-readable per-query evidence.</param>
    private static void CheckTaskSelection(TaskCollectionEntity collection, IReadOnlyList<TaskEntity> all,
        TaskProgressReported observation, StreamWriter log)
    {
        var expected = new List<TaskEntity>();
        foreach (var task in all)
        {
            if (task.status == TaskStatus.Active && task.configuration.TaskConditionType == observation.condition
                && (observation.taskId == 0 || observation.taskId == task.configuration.ID))
                expected.Add(task);
        }

        int matched = 0;
        int scanned = 0;
        foreach (var task in SELECTION)
        {
            scanned++;
            BASELINE_FILTER
            if (matched >= expected.Count || !ReferenceEquals(task, expected[matched]))
                throw new InvalidOperationException("Unexpected task candidate or order.");

            matched++;
        }

        if (matched != expected.Count)
            throw new InvalidOperationException("Missing task candidate.");

        log.WriteLine(observation.taskId + "\t" + (int)observation.condition + "\t" + scanned
            + "\t" + matched + "\t" + string.Join(",", expected.ConvertAll(task => task.configuration.ID)));
    }

#if AUDIT_ALLOC
    /// <summary>Measures the selection and leading Apply predicates with a warmed Mono counter.</summary>
    /// <param name="collection">Live owner of issued tasks.</param>
    /// <param name="observation">Read-only routing input.</param>
    /// <param name="iterations">Number of independent selections.</param>
    /// <param name="log">Output for one aggregate sample.</param>
    private static void MeasureTaskSelection(TaskCollectionEntity collection, TaskProgressReported observation,
        int iterations, StreamWriter log)
    {
        int scanned = 0;
        int matched = 0;
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        long startBytes = Bytes();
        for (int i = 0; i < iterations; i++)
        {
            foreach (var task in SELECTION)
            {
                scanned++;
                if (task.status == TaskStatus.Active && task.configuration.TaskConditionType == observation.condition
                    && (observation.taskId == 0 || observation.taskId == task.configuration.ID))
                    matched++;
            }
        }

        long allocated = Bytes() - startBytes;
        long elapsed = System.Diagnostics.Stopwatch.GetTimestamp() - start;
        log.WriteLine(observation.taskId + "\t" + (int)observation.condition + "\t" + iterations
            + "\t" + scanned + "\t" + matched + "\t" + allocated + "\t" + elapsed
            + "\t" + System.Diagnostics.Stopwatch.Frequency);
    }
#endif

    /// <summary>Checks real issued identities and all broadcast conditions without changing a receipt.</summary>
    private void ProbeTasks()
    {
        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var all = collection.GetTasks();
        var observation = new TaskProgressReported();
        TaskEntity activeTask = null;
        using (var log = new StreamWriter(root + "taskprobe" + step + ".tsv"))
        {
            log.WriteLine("target\tcondition\tscanned\tmatched\torderedIds");
            foreach (Config.ETaskConditionType condition in Enum.GetValues(typeof(Config.ETaskConditionType)))
            {
                observation.condition = condition;
                CheckTaskSelection(collection, all, observation, log);
            }

            foreach (var task in all)
            {
                observation.condition = task.configuration.TaskConditionType;
                observation.taskId = task.configuration.ID;
                CheckTaskSelection(collection, all, observation, log);
                observation.condition = (Config.ETaskConditionType)(-1);
                CheckTaskSelection(collection, all, observation, log);
                if (task.status == TaskStatus.Active)
                    activeTask = task;
            }

            observation.taskId = -1;
            observation.condition = Config.ETaskConditionType.Login;
            CheckTaskSelection(collection, all, observation, log);
        }

        notes.WriteLine("taskprobe\t" + step + "\t" + collection.chapterId + "\t" + all.Count + "\tMODE");
#if AUDIT_ALLOC
        using (var log = new StreamWriter(root + "taskbench" + step + ".tsv"))
        {
            log.WriteLine("target\tcondition\titerations\tscanned\tmatched\tbytes\tticks\tfrequency");
            if (activeTask != null)
                observation.condition = activeTask.configuration.TaskConditionType;

            int[] targets = activeTask == null ? new[] { -1, 0 } : new[] { -1, 0, activeTask.configuration.ID };
            foreach (int target in targets)
            {
                observation.taskId = target;
                MeasureTaskSelection(collection, observation, 10, log);
                MeasureTaskSelection(collection, observation, 10000, log);
            }
        }
#endif
    }

'''

def patch(source, indexed=False):
    if 'MWPhase123a' not in source or 'MiniwowStore.isolated' not in source:
        raise ValueError('Expected guarded phase 1 probe')
    marker = '    private void Act(string cmd)'
    command = 'case "wait":return;'
    if source.count(marker) != 1 or source.count(command) != 1 or 'ProbeTasks()' in source:
        raise ValueError('Unexpected AuditProbe')
    methods = METHODS.replace('MODE', 'indexed' if indexed else 'scan')
    methods = methods.replace('SELECTION', 'collection.GetProgressCandidates(observation)' if indexed else 'collection.GetTasks()')
    methods = methods.replace('BASELINE_FILTER', '' if indexed else '''if (task.status != TaskStatus.Active || task.configuration.TaskConditionType != observation.condition
                || (observation.taskId != 0 && observation.taskId != task.configuration.ID))
                continue;
''')
    return source.replace(marker, methods + marker).replace(command, 'case "taskprobe":ProbeTasks();return;\n            ' + command)

if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('source', type=Path)
    parser.add_argument('destination', type=Path)
    parser.add_argument('--indexed', action='store_true')
    args = parser.parse_args()
    result = patch(args.source.read_text(encoding='utf-8-sig'), args.indexed)
    with args.destination.open('x', encoding='utf-8') as out:
        out.write(result)


def trace(lines, project, target):
    """Substitute diagnostic copies in a Player response only. No Unity inputs are written."""
    source = 'Assets/Scripts/Systems/Task/TaskSystem.cs'
    if not target.is_dir() or target.resolve().parent != Path('D:/mwp123a') or not target.name.startswith('M'):
        raise ValueError('Expected isolated diagnostic directory')
    original = (project / source).read_text(encoding='utf-8-sig')
    for marker, prefix in [
        ('    private void OnProgress(TaskProgressReported message)\n    {\n', '        AuditProbe.TaskNotification(message.taskId);\n'),
        ('            if (!task.Apply(message))', '            AuditProbe.TaskCandidate();\n'),
        ('            changed.Add(task);', '            AuditProbe.TaskChange();\n'),
    ]:
        if original.count(marker) != 1:
            raise ValueError('Review OnProgress before tracing')
        original = original.replace(marker, marker + prefix if 'OnProgress' in marker else prefix + marker)
    destination = target / 'TaskSystem.cs'
    destination.write_text(original, encoding='utf8')
    lines[lines.index('"' + source + '"')] = str(destination)
    probe = target / 'probe.cs'
    text = probe.read_text(encoding='utf8')
    body = 'public sealed class AuditProbe : MonoBehaviour\n{'
    exit_marker = '                notes.Close();'
    if text.count(body) != 1 or text.count(exit_marker) != 1:
        raise ValueError('Review probe lifetime')
    probe.write_text(text.replace(body, body + r'''
    /// <summary>Observed TaskSystem notifications, direct targets, Apply calls and accepted mutations.</summary>
    private static long notifications;
    /// <summary>Reports carrying a specific identity.</summary>
    private static long targets;
    /// <summary>Apply calls across reports.</summary>
    private static long candidates;
    /// <summary>Accepted changes across reports.</summary>
    private static long changes;

''').replace('    private void Act(string cmd)', r'''
    /// <summary>Counts an incoming report without subscribing or publishing.</summary>
    /// <param name="id">Optional task identity.</param>
    internal static void TaskNotification(int id)
    {
        notifications++;
        if (id != 0)
            targets++;
    }

    /// <summary>Counts each call to Apply before it runs.</summary>
    internal static void TaskCandidate()
    {
        candidates++;
    }

    /// <summary>Counts accepted Apply calls.</summary>
    internal static void TaskChange()
    {
        changes++;
    }
    private void Act(string cmd)''').replace(exit_marker, r'''                notes.WriteLine("taskEvents\t" + notifications + "\t" + targets + "\t" + candidates + "\t" + changes);
''' + exit_marker), encoding='utf8')
