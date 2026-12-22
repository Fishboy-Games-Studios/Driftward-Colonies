/*
╔═ Overrides.cs ════════════════════════════════════════════════════════════════════════
║  tools · check_code
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Driftward.Tools.CheckCode
{
    /*
    ┏━ Overrides ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  applies check:allow comments to the findings they cover
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Apply(SourceFile, List<Finding>)  →  void
    */
    public static class Overrides
    {
        public const string NeedsReasonRule = "allow-needs-reason";

        private const int WholeFileGroup = 1;
        private const int RuleGroup = 2;
        private const int ReasonGroup = 3;

        private static readonly Regex Allow = new Regex(@"^//\s*check:allow(-file)?\s+([a-z-]+)\s*(.*)$", RegexOptions.Compiled);

        public static void Apply(SourceFile file, List<Finding> findings)
        {
            List<Finding> missingReasons = new List<Finding>();
            foreach (SyntaxTrivia trivia in file.Root.DescendantTrivia())
            {
                if (!trivia.IsKind(SyntaxKind.SingleLineCommentTrivia))
                {
                    continue;
                }

                Match match = Allow.Match(trivia.ToString());
                if (!match.Success)
                {
                    continue;
                }

                string rule = match.Groups[RuleGroup].Value;
                string reason = match.Groups[ReasonGroup].Value.Trim();
                int commentLine = file.GetLine(trivia);
                if (reason.Length == 0)
                {
                    missingReasons.Add(new Finding(file.Path, commentLine, NeedsReasonRule, $"say why {rule} is allowed here, after the rule name"));
                    continue;
                }

                int firstLine = commentLine;
                int lastLine = commentLine;
                if (match.Groups[WholeFileGroup].Success)
                {
                    firstLine = 1;
                    lastLine = file.Lines.Length;
                }
                else if (trivia.Token.LeadingTrivia.Span.Contains(trivia.Span))
                {
                    SyntaxNode target = FindTarget(trivia.Token);
                    firstLine = file.GetLine(trivia.Token);
                    lastLine = target == null ? firstLine : GetLastCoveredLine(file, target);
                }

                foreach (Finding finding in findings)
                {
                    if (finding.File == file.Path && finding.Rule == rule && finding.Line >= firstLine && finding.Line <= lastLine)
                    {
                        finding.AllowReason = reason;
                    }
                }
            }

            findings.AddRange(missingReasons);
        }

        /*
        ┌─ Overrides ─────────────────────────────────────
        │  finds the statement or member a comment sits above
        ├─ example ───────────────────────────────────────
        │      comment above a method  →  the whole method
        */
        private static SyntaxNode FindTarget(SyntaxToken token)
        {
            SyntaxNode target = null;
            for (SyntaxNode node = token.Parent; node != null; node = node.Parent)
            {
                bool isCandidate = node is StatementSyntax || node is MemberDeclarationSyntax;
                if (isCandidate && node.GetFirstToken() == token)
                {
                    target = node;
                }
            }

            return target;
        }

        private static int GetLastCoveredLine(SourceFile file, SyntaxNode target)
        {
            if (target is BaseTypeDeclarationSyntax type)
            {
                return file.GetLine(type.Identifier);
            }

            if (target is BaseNamespaceDeclarationSyntax)
            {
                return file.GetLine(target);
            }

            return file.GetLastLine(target);
        }
    }
}
