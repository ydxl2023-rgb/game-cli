using System;
using System.IO;
using Newtonsoft.Json.Linq;

var evidence = JObject.Parse(File.ReadAllText("native-battle-audit-before-v13.json"));
var results = new JArray();
void Check(string name, JToken actual, JToken expected, bool pass, string path = "root")
{
    var changes = new JArray();
    bool actualPass = Comparator.Compare(actual, expected, changes, path);
    results.Add(new JObject { ["name"] = name, ["actual"] = actualPass,
        ["expected"] = pass, ["normalizations"] = changes });
    if (actualPass != pass)
        throw new Exception(name + " returned " + actualPass);
}
foreach (var row in evidence["particleStreams"])
{
    Check((string)row["path"] + " actual UV", row["actualUVModule"], row["expectedUVModule"], true);
    Check((string)row["path"] + " actual custom", row["actualCustomData"], row["expectedCustomData"], true,
        (string)row["path"] + "/CustomDataModule");
}
Check("zero pointer representation", JObject.Parse("{instanceID:0}"), JObject.Parse("{m_FileID:0,m_PathID:0}"), true);
Check("nonzero native instance", JObject.Parse("{instanceID:1}"), JObject.Parse("{m_FileID:0,m_PathID:0}"), false);
Check("nonzero original path", JObject.Parse("{instanceID:0}"), JObject.Parse("{m_FileID:0,m_PathID:9}"), false);
Check("nonzero original file", JObject.Parse("{instanceID:0}"), JObject.Parse("{m_FileID:1,m_PathID:0}"), false);
Check("unexpected pointer field", JObject.Parse("{instanceID:0,extra:0}"), JObject.Parse("{m_FileID:0,m_PathID:0}"), false);
var key = JObject.Parse("{time:0,value:1,inSlope:0,outSlope:0}");
var actualKey = (JObject)key.DeepClone();
actualKey["tangentMode"] = 0;
Check("Editor zero tangent default", actualKey, key, true);
actualKey["tangentMode"] = 1;
Check("nonzero tangent rejected", actualKey, key, false);
actualKey["tangentMode"] = 0;
actualKey["unexpected"] = 0;
Check("unrelated extra default rejected", actualKey, key, false);
actualKey.Remove("unexpected");
actualKey["value"] = 2;
Check("curve value change rejected", actualKey, key, false);
Check("noncurve tangent default rejected", JObject.Parse("{value:1,tangentMode:0}"), JObject.Parse("{value:1}"), false);
Check("missing required field rejected", JObject.Parse("{a:0}"), JObject.Parse("{a:0,b:0}"), false);
Check("changed version rejected", JObject.Parse("{serializedVersion:'3'}"), JObject.Parse("{serializedVersion:'2'}"), false);
Check("exact Editor color label", JObject.Parse("{colorLabel0:'Color'}"), JObject.Parse("{}"), true,
    "root/CustomDataModule");
Check("exact Editor vector label", JObject.Parse("{vectorLabel1_3:'W'}"), JObject.Parse("{}"), true,
    "root/CustomDataModule");
Check("changed Editor color label rejected", JObject.Parse("{colorLabel0:'Other'}"), JObject.Parse("{}"), false,
    "root/CustomDataModule");
Check("changed Editor vector label rejected", JObject.Parse("{vectorLabel1_3:'X'}"), JObject.Parse("{}"), false,
    "root/CustomDataModule");
Check("unknown label field rejected", JObject.Parse("{vectorLabel2_3:'W'}"), JObject.Parse("{}"), false,
    "root/CustomDataModule");
Check("nonmodule label rejected", JObject.Parse("{colorLabel0:'Color'}"), JObject.Parse("{}"), false);
File.WriteAllText("comparator-results.json", results.ToString());
Console.WriteLine("Passed " + results.Count + " comparisons.");
