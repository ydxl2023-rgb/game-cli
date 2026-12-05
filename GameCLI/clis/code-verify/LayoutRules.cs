using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

// Layout is checked from syntax tokens, never by matching braces inside strings/comments.
static class LayoutRules
{
    public static void Analyze(SyntaxNode root, SourceText source, Action<SyntaxNode, string, string> report)
    {
        int Line(int position) => source.Lines.GetLineFromPosition(position).LineNumber;
        bool BlankBetween(StatementSyntax first, StatementSyntax second)
        {
            int start = Line(first.Span.End - 1) + 1;
            int end = Line(second.SpanStart);
            return Enumerable.Range(start, Math.Max(0, end - start))
                .Any(index => string.IsNullOrWhiteSpace(source.Lines[index].ToString()));
        }

        foreach (var node in root.DescendantNodes())
        {
            if (node is BlockSyntax callback && callback.Parent is AnonymousFunctionExpressionSyntax)
            {
                var brace = callback.OpenBraceToken;
                if (!brace.IsMissing && brace.GetPreviousToken().Span.Length > 0 &&
                    Line(brace.GetPreviousToken().Span.End - 1) == Line(brace.SpanStart))
                    report(callback, "OX032", "Put the block callback opening brace on its own line.");
            }

            StatementSyntax? body = node switch
            {
                IfStatementSyntax value => value.Statement,
                ElseClauseSyntax value when value.Statement is not IfStatementSyntax => value.Statement,
                ForStatementSyntax value => value.Statement,
                CommonForEachStatementSyntax value => value.Statement,
                WhileStatementSyntax value => value.Statement,
                DoStatementSyntax value => value.Statement,
                UsingStatementSyntax value => value.Statement,
                LockStatementSyntax value => value.Statement,
                _ => null
            };
            if (body != null)
            {
                var first = body.GetFirstToken();
                if (!first.IsMissing && first.GetPreviousToken().Span.Length > 0 &&
                    Line(first.GetPreviousToken().Span.End - 1) == Line(first.SpanStart))
                    report(body, "OX033", "Put the control statement body on the next line.");
            }

            if (node is not BlockSyntax block)
                continue;

            for (int index = 0; index < block.Statements.Count; index++)
            {
                var statement = block.Statements[index];
                if (statement is not ExpressionStatementSyntax expression ||
                    expression.Expression is not InvocationExpressionSyntax call ||
                    !call.ArgumentList.Arguments.Any(argument =>
                        argument.Expression is AnonymousFunctionExpressionSyntax function && function.Body is BlockSyntax))
                    continue;

                if (index > 0 && !BlankBetween(block.Statements[index - 1], statement))
                    report(statement, "OX034", "Separate the block callback call from preceding work with a blank line.");
                if (index + 1 < block.Statements.Count && !BlankBetween(statement, block.Statements[index + 1]))
                    report(block.Statements[index + 1], "OX034", "Separate the block callback call from following work with a blank line.");
            }
        }
    }
}
