using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Naming checks also cover editor tooling and assets outside the runtime style scope.
static class AssetNamingAnalyzer
{
    private static readonly Regex ticketPrefix = new(
        @"^(?:[A-Z]{2,}-\d+|(?i:MW|TASK|ISSUE|BUG|TICKET)[-_]?\d+)(?=$|[A-Za-z_.-])",
        RegexOptions.CultureInvariant);

    public static IEnumerable<Issue> Analyze(Source[] files)
    {
        foreach (var file in files)
        {
            string name = file.Path.Replace('\\', '/').Split('/').Last();
            if (ticketPrefix.IsMatch(name))
                yield return new Issue(file.Path, 1, "OX031", "error",
                    "Name project-owned asset files by responsibility, without a work-item ID prefix.");
            if (!name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                continue;

            var tree = CSharpSyntaxTree.ParseText(file.Content,
                new CSharpParseOptions(preprocessorSymbols: new[] { "UNITY_EDITOR" }));
            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                string? identifier = node switch
                {
                    BaseTypeDeclarationSyntax type => type.Identifier.ValueText,
                    DelegateDeclarationSyntax type => type.Identifier.ValueText,
                    _ => null
                };
                if (identifier != null && ticketPrefix.IsMatch(identifier))
                    yield return new Issue(file.Path, tree.GetLineSpan(node.Span).StartLinePosition.Line + 1,
                        "OX031", "error", "Name C# types by responsibility, without a work-item ID prefix.");
            }
        }
    }
}
