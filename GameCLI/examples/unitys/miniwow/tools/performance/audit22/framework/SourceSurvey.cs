using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Security.Cryptography;
using System.Text.Json;

string output = Path.GetFullPath(args[0]);
Directory.SetCurrentDirectory(Path.GetFullPath(args[1]));
var rsp = File.ReadAllLines("Library/Bee/artifacts/1300b0aE.dag/Assembly-CSharp.rsp");
var refs = rsp.Where(x => x.StartsWith("-r:")).Select(x => x[3..].Trim('"')).ToArray();
var symbols = rsp.Where(x => x.StartsWith("-define:")).Select(x => x[8..]).ToArray();
var opt = new CSharpParseOptions(preprocessorSymbols: symbols);
var files = Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories)
    .Concat(Directory.GetFiles("LocalPackages/com.oathx.sql/Runtime", "*.cs", SearchOption.AllDirectories))
    .Order().ToArray();
var trees = files.Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), opt, path)).ToArray();
var compilation = CSharpCompilation.Create("SourceSurvey", trees, refs.Select(x => MetadataReference.CreateFromFile(x)),
    new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
var generators = System.Reflection.Assembly.LoadFrom("Assets/WidgetGenerator.dll").GetTypes()
    .Where(t => typeof(ISourceGenerator).IsAssignableFrom(t) && !t.IsAbstract)
    .Select(t => (ISourceGenerator)Activator.CreateInstance(t));
GeneratorDriver driver = CSharpGeneratorDriver.Create(generators, parseOptions:opt);
driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var generated, out var generatorDiagnostics);
compilation = (CSharpCompilation)generated;
Console.WriteLine($"Generated files: {driver.GetRunResult().GeneratedTrees.Length}");
var errors = compilation.GetDiagnostics().Where(x => x.Severity == DiagnosticSeverity.Error).ToArray();
File.WriteAllLines(Path.Combine(output, "binding.txt"), new[] { $"Errors: {errors.Length}" }
    .Concat(errors.Select(x => x.ToString())));
var graph = new Dictionary<string, HashSet<string>>();
var pathTo = new Dictionary<string,string>();
var sites = new List<(string method, string file, int line, string category, string detail)>();
var memberLine = new Dictionary<string,(string file,int line)>();
var subscriptions = new List<string>();
var rootQueue = new Queue<string>();
var methodNames = new Dictionary<string,string>();
var hash = new List<string>();
int Line(SyntaxNode node) => node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
string Key(IMethodSymbol method) => (method.ReducedFrom ?? method).OriginalDefinition.ToDisplayString();
string Quote(string x) => "\"" + x.Replace("\"", "\"\"") + "\"";
string Csv(params object[] cells) => string.Join(",", cells.Select(x => Quote(x.ToString())));
foreach (var tree in trees)
{
    var file = tree.FilePath.Replace('\\', '/');
    hash.Add(Csv(file, Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)))));
    if (file.StartsWith("Assets/Scripts/Config/"))
        continue;

    var model = compilation.GetSemanticModel(tree);
    foreach (var declaration in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
    {
        var method = model.GetDeclaredSymbol(declaration);
        string id = Key(method);
        memberLine[id] = (file, Line(declaration));
        graph[id] = new HashSet<string>();
        methodNames[id] = method.ContainingType + "." + method.Name;
        if (method.Name is "Update" or "FixedUpdate" or "LateUpdate" or "OnReadyUpdate"
            or "OnLoadUpdate" or "OnUnloadUpdate")
        {
            pathTo[id] = methodNames[id];
            rootQueue.Enqueue(id);
        }

        foreach (var node in declaration.DescendantNodes())
        {
            void Add(string category, string detail = "") => sites.Add((id,file,Line(node),category,detail));
            if (node is YieldStatementSyntax)
                Add("yield");

            if (node is not ExpressionSyntax expr)
                continue;

            if (model.GetConversion(expr).IsBoxing)
                Add("boxing", model.GetTypeInfo(expr).Type?.ToDisplayString() ?? "");

            if (expr is InvocationExpressionSyntax call && model.GetSymbolInfo(call).Symbol is IMethodSymbol target)
            {
                var name = target.Name;
                if (target.Locations.Any(x => x.IsInSource))
                    graph[id].Add(Key(target));

                if (name is "Subscribe" or "Unsubscribe" or "UnsubscribeAll")
                    subscriptions.Add(Csv(method.ContainingType, method.Name, file, Line(node), name,
                        string.Join(",", target.TypeArguments), call.ArgumentList.ToString().ReplaceLineEndings(" ")));

                var category = name switch
                {
                    "QueryEntity" or "TryGetEntity" or "QueryRuntime" or "TryGetWidget" => name,
                    "FireEvent" or "PostEvent" or "Send" or "Post" => "event",
                    "ToArray" or "ToList" or "ToDictionary" or "ToHashSet" => name,
                    "Log" or "LogError" or "LogWarning" or "LogException" => "log",
                    "GetField" or "GetFields" or "GetMethod" or "GetMethods" or "GetCustomAttributes" => "reflection",
                    "GetComponent" or "GetComponents" or "GetComponentsInChildren" or "GetComponentInChildren"
                        or "GetComponentInParent" => "componentLookup",
                    "ToString" or "Format" or "Concat" or "Join" => "format",
                    "DeserializeObject" or "SerializeObject" or "FromObject" or "ToObject" => "json",
                    "Snapshot" or "Candidate" or "Copy" => "copy",
                    "Instantiate" or "Destroy" or "Load" or "LoadAsset" or "LoadAsync" => "lifecycle",
                    "Raycast" or "RaycastAll" or "CalculatePath" or "SamplePosition" => "physicsOrNav",
                    _ when name.StartsWith("Capture") => "capture",
                    _ when target.ContainingNamespace.ToString() == "System.Linq" => "linq",
                    _ => null
                };
                if (category != null)
                    Add(category, target.ToDisplayString());
            }

            if (expr is BaseObjectCreationExpressionSyntax && model.GetTypeInfo(expr).Type is { IsReferenceType:true } type)
                Add("newReference", type.ToDisplayString());

            if (expr is ArrayCreationExpressionSyntax or ImplicitArrayCreationExpressionSyntax)
                Add("newArray", model.GetTypeInfo(expr).Type?.ToDisplayString() ?? "");

            if (expr is AnonymousFunctionExpressionSyntax)
                Add("lambdaOrAnonymous");

            if (expr is InterpolatedStringExpressionSyntax)
                Add("interpolation");

            if (expr.IsKind(SyntaxKind.AddExpression) && model.GetTypeInfo(expr).Type?.SpecialType == SpecialType.System_String)
                Add("stringPlus");
        }
    }
}
int roots = rootQueue.Count;
while (rootQueue.Count != 0)
{
    string parent = rootQueue.Dequeue();
    foreach (var child in graph[parent])
    {
        if (graph.ContainsKey(child) && !pathTo.ContainsKey(child))
        {
            pathTo[child] = pathTo[parent] + " > " + methodNames[child];
            rootQueue.Enqueue(child);
        }
    }
}
void Write(string path, string header, IEnumerable<string> lines) =>
    File.WriteAllLines(Path.Combine(output, path), new[] { header }.Concat(lines));
Write("sources.csv", "file,sha256", hash);
Write("subscriptions.csv", "type,method,file,line,operation,event,args", subscriptions);
Write("update_sites.csv", "method,file,line,category,detail,possible_path",
    sites.Where(s => pathTo.ContainsKey(s.method)).Select(s =>
        Csv(s.method,s.file,s.line,s.category,s.detail,pathTo[s.method])));
Write("update_methods.csv","file,line,method,possible_path", pathTo.Select(p =>
    Csv(memberLine[p.Key].file,memberLine[p.Key].line,p.Key,p.Value)));
Write("categories.csv", "category,all_sites,sites_on_possible_update_path",
    sites.GroupBy(s => s.category).OrderBy(g => g.Key).Select(g =>
        Csv(g.Key, g.Count(), g.Count(s => pathTo.ContainsKey(s.method)))));
Console.WriteLine(JsonSerializer.Serialize(new { files = files.Length, errors = errors.Length, roots,
    scannedMethods = graph.Count, reached = pathTo.Count, sites = sites.Count }));
