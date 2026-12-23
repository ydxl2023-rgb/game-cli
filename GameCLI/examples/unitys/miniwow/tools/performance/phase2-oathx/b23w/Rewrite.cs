using System;
using System.IO;
using System.Text;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

if (Path.GetFullPath(".") != @"D:\mwb23w\client") throw new Exception();
string dir="../rewritten/";
Directory.CreateDirectory(dir);
using var map=new StreamWriter(dir+"map.tsv");
int id=0;
foreach (string file in args)
{
    var lines=File.ReadAllLines(file);
    var options=new CSharpParseOptions(preprocessorSymbols:lines.Where(x=>x.StartsWith("-define:")).Select(x=>x.Substring(8)));
    foreach(var line in lines.Where(x=>x.EndsWith(".cs\"")))
    {
        string path=line.Trim('"');
        if(!(path.StartsWith("Assets/Scripts/") || path.StartsWith("LocalPackages/com.oathx.")) ||
            path.Contains("AuditProbe") || path.Contains("/Config/") || path.Contains("ThirdParty"))continue;
        var candidate = Path.Combine("../Y6/changes", path);
        var src=File.ReadAllText(File.Exists(candidate) ? candidate : path);
        var tree=CSharpSyntaxTree.ParseText(src,options);
        var dst=new StringBuilder(src);
        foreach(var method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Reverse())
        {
            var body=method.Body;
            if(body==null || body.Statements.Count==0 || method.Modifiers.Any(SyntaxKind.AsyncKeyword) ||
                body.DescendantNodes().OfType<YieldStatementSyntax>().Any())continue;
            int start=body.OpenBraceToken.Span.End, end=body.CloseBraceToken.Span.Start;
            var name=method.Ancestors().OfType<TypeDeclarationSyntax>().First().Identifier.Text;
            map.WriteLine($"{++id}\t{path}\t{method.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line+1}\t{name}\t{method.Identifier.Text}");
            dst.Insert(end,"}").Insert(start,"using(var __audit=global::AuditScope.Enter("+id+")){");
        }
        Directory.CreateDirectory(Path.GetDirectoryName(dir+path)!);
        File.WriteAllText(dir+path,dst.ToString());
    }
}
Console.WriteLine(id);
