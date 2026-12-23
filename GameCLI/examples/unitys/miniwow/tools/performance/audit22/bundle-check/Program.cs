using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;
using Oathx.Bundle.Editor;

static void Require(bool result)
{
    if (!result) throw new InvalidDataException("Dependency check regression.");
}
string sample=Path.GetTempFileName();
try {
    string Run(params string[][] edges) => BundleDependencyCheck.WriteReport(
        Enumerable.Range(0,edges.Length).Select(x=>x.ToString()).ToArray(),
        key=>edges[int.Parse(key)], key=>10, sample);
    Require(Run(new[]{"1","2"},new[]{"3"},new[]{"3"},Array.Empty<string>())==null);
    Require(File.ReadAllLines(sample)[1]=="\"0\",10,40,\"1 | 2\",\"3\",\"\"");
    Require(Run(new[]{"0"})=="0 -> 0");
    Require(Run(new[]{"1"},new[]{"2"},new[]{"0"})=="0 -> 1 -> 2 -> 0");
    Require(Run(Array.Empty<string>(),new[]{"2"},new[]{"1"})=="1 -> 2 -> 1");
    try {Run(new[]{"9"});throw new Exception("Missing edge accepted");}
    catch(InvalidDataException) {}
} finally {File.Delete(sample);}
using var direct=JsonDocument.Parse(File.ReadAllText(Path.Combine(args[0],"direct-win.json")));
using var expanded=JsonDocument.Parse(File.ReadAllText(Path.Combine(args[0],"graph-win.json")));
var graph=expanded.RootElement.GetProperty("graph");
Require(direct.RootElement.GetProperty("sheetSha256").GetString()==expanded.RootElement.GetProperty("sha256").GetString());
var edges=direct.RootElement.GetProperty("direct").Deserialize<Dictionary<string,string[]>>();
string cycle=BundleDependencyCheck.WriteReport(edges.Keys.ToArray(),name=>edges[name],
    name=>graph.GetProperty(name).GetProperty("fileBytes").GetInt64(),args[1]);
Require(cycle!=null);
Console.WriteLine("PASS synthetic checks. Captured graph rejected: "+cycle);
