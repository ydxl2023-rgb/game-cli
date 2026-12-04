using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text.Json;

var evidence = Path.GetFullPath(args[0]);
var scripts = Path.GetFullPath(Path.Combine(evidence, "../../client/Assets/Scripts/Systems"));
var files = Directory.GetFiles(Path.Combine(evidence, "before"), "*.cs", SearchOption.AllDirectories);
var result = new List<object>();
var failures = new List<string>();
int fixtures = 0;
foreach (var (source, expected) in new[] {
    ("class A { public int x { get; } }", true),
    ("class A {\npublic int x\n{ get; }\n}", false),
    ("class A { int x { get { return 1; } } }", true),
    ("class A { int x\n{\nget\n{\nreturn 1;\n}\n}\n}", false),
    ("class A { void M() { if(true) return; } }", true),
    ("class A { void M() { if(true)\nreturn;\n} }", false)
}) { if (Check(CSharpSyntaxTree.ParseText(source).GetRoot()).Any() != expected) throw new Exception("Audit fixture mismatch"); fixtures++; }
foreach (string before in files) {
    string relative = Path.GetRelativePath(Path.Combine(evidence,"before"),before);
    string mapped = relative.StartsWith("Battle") ? Path.Combine("Fight",relative) : relative;
    string after = Path.Combine(scripts,mapped);
    var previous = CSharpSyntaxTree.ParseText(File.ReadAllText(before)).GetRoot();
    var current = CSharpSyntaxTree.ParseText(File.ReadAllText(after)).GetRoot();
    var issues = Check(current).ToArray();
    bool exact = Tokens(previous) == Tokens(current);
    bool reorderedOnly = Tokens(new MethodOrder().Visit(previous)) == Tokens(new MethodOrder().Visit(current));
    if (!reorderedOnly || issues.Length > 0) failures.Add(mapped);
    result.Add(new {file=mapped, unchangedCodeTokens=exact, equivalentAfterMethodOrderNormalization=reorderedOnly,issues});
}
Console.WriteLine(JsonSerializer.Serialize(new {passed=failures.Count==0,files=result.Count,fixtures,failures,result}, new JsonSerializerOptions { WriteIndented=true }));
return failures.Count==0 ? 0:1;

static string Tokens(SyntaxNode root) => string.Join("\u001f",root.DescendantTokens().Select(t=>t.RawKind+":"+t.Text));
static IEnumerable<string> Check(SyntaxNode root) {
    int Line(SyntaxToken token) => token.GetLocation().GetLineSpan().StartLinePosition.Line;
    foreach(var property in root.DescendantNodes().OfType<PropertyDeclarationSyntax>()) {
        if(property.ExpressionBody!=null) yield return "Expression property: "+property.Identifier;
        if(property.AccessorList!=null && Line(property.Identifier)==Line(property.AccessorList.OpenBraceToken)) yield return "Inline property accessor list: "+property.Identifier;
    }
    foreach(var accessor in root.DescendantNodes().OfType<AccessorDeclarationSyntax>()) {
        if(accessor.ExpressionBody!=null) yield return "Expression accessor";
        if(accessor.Body!=null && (Line(accessor.Keyword)==Line(accessor.Body.OpenBraceToken) || Line(accessor.Body.OpenBraceToken)==Line(accessor.Body.CloseBraceToken))) yield return "Inline accessor body";
    }
    foreach(var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>()) {
        if(method.ExpressionBody!=null) yield return "Expression method: "+method.Identifier;
        if(method.ReturnType.ToString()=="void" && method.GetLeadingTrivia().ToFullString().Contains("<returns>")) yield return "Void returns doc: "+method.Identifier;
    }
    foreach(var node in root.DescendantNodes()) {
        (SyntaxToken header,StatementSyntax body) pair = node switch {
            IfStatementSyntax n => (n.CloseParenToken,n.Statement),
            ForStatementSyntax n => (n.CloseParenToken,n.Statement),
            ForEachStatementSyntax n => (n.CloseParenToken,n.Statement),
            WhileStatementSyntax n => (n.CloseParenToken,n.Statement),
            ElseClauseSyntax n when n.Statement is not IfStatementSyntax => (n.ElseKeyword,n.Statement),
            _ => default
        };
        if(pair.body!=null && Line(pair.header)==Line(pair.body.GetFirstToken())) yield return "Inline control body at "+(Line(pair.header)+1);
    }
}
class MethodOrder : CSharpSyntaxRewriter {
    public override SyntaxNode VisitClassDeclaration(ClassDeclarationSyntax node) {
        node=(ClassDeclarationSyntax)base.VisitClassDeclaration(node);
        var methods=new Queue<MethodDeclarationSyntax>(node.Members.OfType<MethodDeclarationSyntax>().OrderBy(m=>m.Identifier.Text+m.ParameterList.ToString()));
        return node.WithMembers(SyntaxFactory.List(node.Members.Select(m=>m is MethodDeclarationSyntax ? methods.Dequeue() : m)));
    }
}
