"""Apply a reviewed plan through the installed UnityCLI client without a process per cell.

This calls the exact CLIClient.SendAsync used by ExcelCommand.ExecuteAsync. It does
not modify that client, the Editor Excel service, or the framework. Each mutation
still receives the original service's dry-run and apply validation and raw evidence.
"""
import argparse
import datetime
import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / 'tools/explore-system/configuration'))
from prepare_regions import ensure_schema, read_sheet, encode

CLIENT_SOURCE = r'''
using System.Reflection;
using System.Text.Json;
var data = JsonDocument.Parse(File.ReadAllText(args[0])).RootElement;
var assembly = Assembly.LoadFrom(data.GetProperty("client").GetString()!);
var method = assembly.GetType("UnityCLI.CLIClient")!.GetMethod("SendAsync", BindingFlags.Public | BindingFlags.Static)!;
var project = data.GetProperty("project").GetString()!;
using var log = new StreamWriter(data.GetProperty("log").GetString()!, false);
int count = 0;
foreach (var operation in data.GetProperty("operations").EnumerateArray())
{
    foreach (bool dry in new[] { true, false })
    {
        var payload = JsonSerializer.Deserialize<Dictionary<string, object>>(operation.GetRawText())!;
        payload["dryRun"] = dry;
        for (int attempt = 0; ; attempt++)
        {
            var task = (Task<string>)method.Invoke(null, new object[] { project, "/excel", payload, "POST" })!;
            var raw = await task;
            log.WriteLine(JsonSerializer.Serialize(new { index = count, dryRun = dry, attempt,
                request = payload, response = raw }));
            log.Flush();
            var response = JsonDocument.Parse(raw).RootElement;
            if (response.GetProperty("ok").GetBoolean())
                break;
            if (attempt >= 5 || !raw.Contains("Sharing violation", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(raw);
            // This service fails opening the exclusive ZIP stream before changing a cell.
            // Retry only this explicit failure; timeout and unknown responses remain fatal.
            Console.WriteLine(JsonSerializer.Serialize(new { index = count, sharingRetry = attempt + 1 }));
            await Task.Delay(500 * (attempt + 1));
        }
    }
    count++;
    if (count % 100 == 0)
        Console.WriteLine(JsonSerializer.Serialize(new { applied = count }));
}
Console.WriteLine(JsonSerializer.Serialize(new { applied = count, completed = true }));
'''


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('plan', type=Path)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    plan = json.loads(args.plan.read_bytes())
    output = ROOT / 'client/Library/GameCLI/HeroSystem/completion/cli-apply' / datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    output.mkdir(parents=True, exist_ok=False)
    operations = []
    for entry in plan['sheets']:
        if not entry['rows']:
            continue
        if args.apply:
            ensure_schema(entry)
        current = {row['ID']: row for row in read_sheet(entry['file'], entry['sheet'])}
        common = dict(excelFilePath=str(ROOT / 'config' / entry['file']), excelSheet=entry['sheet'],
                      excelHeaderRow=2, excelHeaderRowSet=True)
        for row in entry['rows']:
            values = {key: encode(value) for key, value in row.items()}
            if row['ID'] not in current:
                operations.append(dict(common, action='insert', excelValuesJson=json.dumps(values, ensure_ascii=False)))
            else:
                for field, value in values.items():
                    if current[row['ID']].get(field) != value:
                        operations.append(dict(common, action='set', excelKeyField='ID', excelKey=str(row['ID']),
                                               excelField=field, value=str(value)))
    request = dict(project=str(ROOT / 'client'), client=str(ROOT / 'client/Library/UnityCLI/UnityCLI.dll'),
                   log=str(output / 'unity-excel.jsonl'), operations=operations)
    (output / 'requests.json').write_text(json.dumps(request, ensure_ascii=False, indent=2), encoding='utf8')
    if args.apply:
        (output / 'Apply.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>'
            '<OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework>'
            '<ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup></Project>')
        (output / 'Program.cs').write_text(CLIENT_SOURCE, encoding='utf8')
        subprocess.run(['dotnet', 'run', '--project', str(output / 'Apply.csproj'), '--', str(output / 'requests.json')],
                       check=True, cwd=ROOT)
    print(json.dumps(dict(output=str(output), actions=len(operations), applied=args.apply)))


if __name__ == '__main__':
    main()
