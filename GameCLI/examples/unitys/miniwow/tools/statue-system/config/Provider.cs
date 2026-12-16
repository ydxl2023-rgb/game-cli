using System.Globalization;
using System.Reflection;
using System.Xml.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.UnityCLI.Editor;

// The provider only reads Application.dataPath to resolve paths and format response paths.
namespace UnityEngine
{
    public static class Application
    {
        public static string dataPath => Path.Combine(Environment.CurrentDirectory, "Assets");
    }
}

internal static class Provider
{
    private static readonly XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly MethodInfo load = GetProviderMethod("LoadWorkbook");
    private static readonly MethodInfo save = GetProviderMethod("SaveSheet");

    private static MethodInfo GetProviderMethod(string name) =>
        typeof(UnityCliExcelService).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new MissingMethodException(name);

    private static object Open(string file, string sheet) => load.Invoke(null, new object[] {
        new UnityCliBridgeRequest { excelFilePath = file, excelSheet = sheet }
    });

    private static XElement SheetData(object book)
    {
        var doc = (XDocument)book.GetType().GetField("SheetDocument").GetValue(book);
        return doc.Root.Element(ns + "sheetData");
    }

    private static void Save(object book) => save.Invoke(null, new[] { book });

    private static void Execute(string file, string sheet, JArray rows, int first, string log)
    {
        using var writer = new StreamWriter(log);
        foreach (var row in rows)
        {
            var request = new UnityCliBridgeRequest
            {
                action = "insert",
                excelHeaderRowSet = true,
                excelHeaderRow = 2,
                excelFilePath = file,
                excelSheet = sheet,
                excelValuesJson = row.ToString(Formatting.None)
            };
            foreach (bool dry in new[] { true, false })
            {
                request.dryRun = dry;
                var (data, message) = UnityCliExcelService.Execute(request);
                writer.WriteLine(JsonConvert.SerializeObject(new { request.excelValuesJson, data, message }));
                if (data.dryRun != dry || data.modified == dry || data.rows.Single().excelRow != first ||
                    data.rows.Single().cells.Length != ((JObject)row).Count || data.issues.Length != 0)
                    throw new InvalidDataException($"{sheet} row {first}, dry={dry}");
            }
            first++;
        }
    }

    private static void ReplaceRows(string work, string path, string sheet, JArray rows)
    {
        // Preserve the schema. Only complete rows returned by the original provider enter the result.
        var target = Open(path, sheet);
        var table = SheetData(target);
        table.Elements(ns + "row").Skip(3).Remove();
        var batches = rows.Chunk(32).ToArray();
        var output = new XElement[batches.Length][];
        Parallel.For(0, batches.Length, new ParallelOptions { MaxDegreeOfParallelism = 5 }, index =>
        {
            int first = 4 + 32 * index;
            string batch = Path.Combine(work, sheet + "-" + first);
            var file = batch + ".xlsx";
            File.Copy(Path.Combine(work, "schema.xlsx"), file);
            var scratch = Open(file, sheet);
            var grid = SheetData(scratch);
            // DoInsert uses header+1 for an empty sheet, even with e2cs types at row 3.
            // Position a disposable copy of the ID heading immediately above this batch.
            var anchor = new XElement(grid.Elements(ns + "row").ElementAt(1));
            anchor.SetAttributeValue("r", first - 1);
            anchor.Elements(ns + "c").Skip(1).Remove();
            anchor.Element(ns + "c").SetAttributeValue("r", "A" + (first - 1));
            grid.Elements(ns + "row").Skip(2).Remove();
            grid.Add(anchor);
            Save(scratch);
            Execute(file, sheet, new JArray(batches[index]), first, batch + ".jsonl");
            output[index] = SheetData(Open(file, sheet)).Elements(ns + "row").Skip(3).ToArray();
            if (output[index].Length != batches[index].Length)
                throw new InvalidDataException(file);
        });
        table.Add(output.SelectMany(x => x));
        Save(target);
    }

    public static void Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        var root = args[0];
        var plan = JObject.Parse(File.ReadAllText(Path.Combine(root, "plan.json")));
        foreach (var item in plan["sheets"].Children<JProperty>())
        {
            string path = Path.Combine(root, item.Value["file"].ToString());
            string name = item.Name;
            var rows = (JArray)item.Value["rows"];
            if ((bool)item.Value["replace"])
                ReplaceRows(root, path, name, rows);
            else
                Execute(path, name, rows, (int)item.Value["first"], Path.Combine(root, name + ".jsonl"));

            Console.WriteLine($"{name} {rows.Count} dry-run/apply");
        }

        if (plan["chapter"] == null)
            return;

        var request = new UnityCliBridgeRequest
        {
            action = "set",
            excelFilePath = Path.Combine(root, "propTask.xlsx"),
            excelSheet = "TaskChapter",
            excelHeaderRowSet = true,
            excelHeaderRow = 2,
            excelKeyField = "ID",
            excelKey = "15",
            excelField = "TaskIDs",
            value = plan["chapter"].ToString()
        };

        using var writer = new StreamWriter(Path.Combine(root, "TaskChapter.jsonl"));
        foreach (bool dry in new[] { true, false })
        {
            request.dryRun = dry;
            var (data, message) = UnityCliExcelService.Execute(request);
            writer.WriteLine(JsonConvert.SerializeObject(new { data, message }));
            if (data.dryRun != dry || data.modified == dry || data.issues.Length != 0 ||
                data.rows.Single().cells.Last().value != request.value)
                throw new InvalidDataException("TaskChapter");
        }
    }
}
