/*
╔═ OneThingFlags.cs ════════════════════════════════════════════════════════════════════
║  tools · check_code rules
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run  →  every changed file
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Driftward.Tools.CheckCode.Rules
{
    /*
    ┏━ OneThingFlags ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  flags methods that show signs of doing more than one thing
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Run(SourceFile, RuleSettings, List<Finding>)  →  void
    */
    public static class OneThingFlags
    {
        public const string OneThing = "one-thing";

        private const string JoiningWord = "And";
        private const string DividerStart = "// ───";

        public static void Run(SourceFile file, RuleSettings settings, List<Finding> findings)
        {
            if (file.IsTest)
            {
                return;
            }

            foreach (MethodDeclarationSyntax method in file.Root.DescendantNodes().OfType<MethodDeclarationSyntax>())
            {
                if (method.Body == null && method.ExpressionBody == null)
                {
                    continue;
                }

                List<string> signs = FindSigns(file, method, settings);
                if (signs.Count > 0)
                {
                    Finding finding = file.AddFinding(findings, method.Identifier, OneThing, $"{method.Identifier.Text} may do more than one thing: {string.Join("; ", signs)}");
                    finding.SetScope(file.GetLine(method), file.GetLastLine(method));
                    finding.Kind = FindingKind.Flag;
                }
            }
        }

        private static List<string> FindSigns(SourceFile file, MethodDeclarationSyntax method, RuleSettings settings)
        {
            List<string> signs = new List<string>();
            if (NameWords.GetWords(method.Identifier.Text).Skip(1).Contains(JoiningWord))
            {
                signs.Add("its name has 'And' in it");
            }

            string summary = CommentBoxRules.ReadSummary(method, file);
            if (summary.Split(' ').Contains("and"))
            {
                signs.Add("its box summary has 'and' in it");
            }

            foreach (ParameterSyntax parameter in method.ParameterList.Parameters)
            {
                if (IsSwitch(parameter, method))
                {
                    signs.Add($"the bool '{parameter.Identifier.Text}' switches what it does");
                }
            }

            if (method.Body != null && method.Body.DescendantTrivia().Any(trivia => trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) && trivia.ToString().StartsWith(DividerStart)))
            {
                signs.Add("it has divider comments inside");
            }

            int paragraphs = GetParagraphCount(file, method.Body);
            if (paragraphs > settings.OneThingMaxParagraphs)
            {
                signs.Add($"it has {paragraphs} separate blocks (more than {settings.OneThingMaxParagraphs})");
            }

            int branches = method.DescendantNodes().Count(IsBranch);
            if (branches > settings.OneThingMaxBranches)
            {
                signs.Add($"it has {branches} branches (more than {settings.OneThingMaxBranches})");
            }

            return signs;
        }

        /*
        ┌─ OneThingFlags ─────────────────────────────────
        │  tells whether a bool parameter picks between two behaviours
        ├─ example ───────────────────────────────────────
        │      void Show(bool animated) { if (animated) … }  →  true
        */
        private static bool IsSwitch(ParameterSyntax parameter, MethodDeclarationSyntax method)
        {
            bool isBool = parameter.Type is PredefinedTypeSyntax predefined && predefined.Keyword.IsKind(SyntaxKind.BoolKeyword);
            if (!isBool)
            {
                return false;
            }

            string name = parameter.Identifier.Text;
            foreach (SyntaxNode node in method.DescendantNodes())
            {
                ExpressionSyntax condition = (node as IfStatementSyntax)?.Condition ?? (node as ConditionalExpressionSyntax)?.Condition;
                if (condition is PrefixUnaryExpressionSyntax negation)
                {
                    condition = negation.Operand;
                }

                if (condition is IdentifierNameSyntax identifier && identifier.Identifier.Text == name)
                {
                    return true;
                }
            }

            return false;
        }

        private static int GetParagraphCount(SourceFile file, BlockSyntax body)
        {
            if (body == null || body.Statements.Count == 0)
            {
                return 0;
            }

            int paragraphs = 1;
            for (int i = 1; i < body.Statements.Count; i++)
            {
                int previousEnd = file.GetLastLine(body.Statements[i - 1]);
                int nextStart = file.GetLine(body.Statements[i]);
                for (int line = previousEnd + 1; line < nextStart; line++)
                {
                    if (file.Lines[line - 1].Trim().Length == 0)
                    {
                        paragraphs++;
                        break;
                    }
                }
            }

            return paragraphs;
        }

        private static bool IsBranch(SyntaxNode node)
        {
            return node is IfStatementSyntax
                || node is ConditionalExpressionSyntax
                || node is SwitchLabelSyntax
                || node is SwitchExpressionArmSyntax
                || node is ForStatementSyntax
                || node is CommonForEachStatementSyntax
                || node is WhileStatementSyntax
                || node is DoStatementSyntax
                || node is CatchClauseSyntax
                || node.IsKind(SyntaxKind.LogicalAndExpression)
                || node.IsKind(SyntaxKind.LogicalOrExpression)
                || node.IsKind(SyntaxKind.CoalesceExpression);
        }
    }
}
