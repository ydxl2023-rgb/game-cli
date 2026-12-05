using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Oathx.Behavior;
class RegistryAcceptance
{
    static void Check(bool ok, string label)
    {
        if (!ok)
            throw new Exception(label);
        Console.WriteLine("PASS " + label);
    }
    static BehaviorDefinition Make()
    {
        return new BehaviorDefinition { treeId = "registry", domain = BehaviorDomain.Actor, rootId = "a", nodes = new List<BehaviorNodeDefinition> { new BehaviorNodeDefinition { id = "a", kind = BehaviorNodeKind.Action, type = "move", parameters = new List<BehaviorParameter> { new BehaviorParameter { name = "distance", literal = new BehaviorValue { kind = BehaviorValueKind.Fixed, value = "2" } } } } } };
    }
    public static void Run()
    {
        var s = new BehaviorService();
        var schema = new BehaviorLeafDescriptor { type = "move", kind = BehaviorNodeKind.Action, domain = BehaviorDomain.Actor, parameters = new List<BehaviorParameterDescriptor> { new BehaviorParameterDescriptor { name = "distance", kind = BehaviorValueKind.Fixed, required = true } } };
        s.RegisterLeaf(schema);
        Check(s.Validate(Make()).Count == 0, "registered typed leaf valid");
        schema.domain = BehaviorDomain.Group;
        schema.parameters[0].kind = BehaviorValueKind.Boolean;
        Check(s.Validate(Make()).Count == 0, "registration copies descriptor deeply");
        var copy = s.GetLeafCatalog()[0];
        copy.domain = BehaviorDomain.Group;
        copy.parameters[0].kind = BehaviorValueKind.Boolean;
        Check(s.Validate(Make()).Count == 0, "catalog returns detached deep copies");
        var d = Make();
        d.nodes[0].type = "unknown";
        Check(s.Validate(d).Count > 0, "unknown leaf rejected");
        d = Make();
        d.domain = BehaviorDomain.Group;
        Check(s.Validate(d).Count > 0, "cross-domain leaf rejected");
        d = Make();
        d.nodes[0].parameters.Clear();
        Check(s.Validate(d).Count > 0, "missing required parameter rejected");
        d = Make();
        d.nodes[0].parameters.Add(new BehaviorParameter { name = "extra", literal = new BehaviorValue { kind = BehaviorValueKind.Integer, value = "1" } });
        Check(s.Validate(d).Count > 0, "extra parameter rejected");
        d = Make();
        d.blackboard.Add(new BehaviorVariable { key = "distance", initial = new BehaviorValue { kind = BehaviorValueKind.Fixed, value = "1" } });
        d.nodes[0].parameters[0].key = "distance";
        Check(s.Validate(d).Count > 0, "literal plus key rejected");
        d.nodes[0].parameters[0].literal = null;
        d.blackboard[0].initial = new BehaviorValue { kind = BehaviorValueKind.Boolean, value = "true" };
        Check(s.Validate(d).Count > 0, "blackboard parameter type mismatch rejected");
        string json = s.Export(Make());
        string noDomain = Regex.Replace(json, "\"domain\"\\s*:\\s*0\\s*,", "");
        Check(noDomain != json && !s.TryImport(noDomain, out _, out _), "JSON missing domain rejected");
        string noKind = Regex.Replace(json, "\"kind\"\\s*:\\s*4\\s*,", "");
        Check(noKind != json && !s.TryImport(noKind, out _, out _), "JSON missing node kind rejected");
    }
}
