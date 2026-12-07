using System;
namespace Oathx.UnityCLI.Editor { public sealed class UnityCliBridgeRequest {
public string action = string.Empty;
public int count = 0;
public bool dryRun;
public string excelColumn = string.Empty;
public string excelField = string.Empty;
public string excelFilePath = string.Empty;
public int excelHeaderRow;
public bool excelHeaderRowSet;
public int excelIndex;
public bool excelIndexSet;
public string excelKey = string.Empty;
public string excelKeyField = string.Empty;
public string excelRoot = string.Empty;
public int excelRow;
public bool excelRowSet;
public string excelSheet = string.Empty;
public string excelTable = string.Empty;
public string excelValuesJson = string.Empty;
public string excelWhere = string.Empty;
public string value = string.Empty;
}
    public sealed class ExcelData
    {
        public string action = string.Empty;
        public string filePath = string.Empty;
        public string sheet = string.Empty;
        public int headerRow;
        public int totalMatched;
        public int returnedCount;
        public bool dryRun;
        public bool modified;
        public string respondedAtUtc = string.Empty;
        public ExcelTableEntry[] tables = Array.Empty<ExcelTableEntry>();
        public ExcelFieldEntry[] fields = Array.Empty<ExcelFieldEntry>();
        public ExcelRowEntry[] rows = Array.Empty<ExcelRowEntry>();
        public ExcelCellEntry cell;
        public ExcelIssueEntry[] issues = Array.Empty<ExcelIssueEntry>();
    }
    public sealed class ExcelTableEntry
    {
        public string name = string.Empty;
        public string filePath = string.Empty;
        public string sheet = string.Empty;
    }
    public sealed class ExcelFieldEntry
    {
        public string name = string.Empty;
        public string column = string.Empty;
        public int index;
    }
    public sealed class ExcelRowEntry
    {
        public int excelRow;
        public int dataIndex;
        public ExcelCellEntry[] cells = Array.Empty<ExcelCellEntry>();
    }
    public sealed class ExcelCellEntry
    {
        public string address = string.Empty;
        public string column = string.Empty;
        public string field = string.Empty;
        public string value = string.Empty;
    }
    public sealed class ExcelIssueEntry
    {
        public string severity = string.Empty;
        public string message = string.Empty;
        public int row;
        public string field = string.Empty;
    }
}
namespace UnityEngine { public static class Application { public static string dataPath; } }