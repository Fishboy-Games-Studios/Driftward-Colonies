/*
╔═ NumberRules.cs ══════════════════════════════════════════════════════════════════════
║  tools · check_code rules
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run  →  every changed file
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Driftward.Tools.CheckCode.Rules
{
    /*
    ┏━ NumberRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks that numbers are named constants at the top of the class
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Run(SourceFile, RuleSettings, List<Finding>)  →  void
    */
    public static class NumberRules
    {
        public const string NamedNumbers = "named-numbers";
        public const string ConstantsFirst = "constants-first";

        public static void Run(SourceFile file, RuleSettings settings, List<Finding> findings)
        {
            foreach (SyntaxNode node in file.Root.DescendantNodes())
            {
                if (node is LocalDeclarationStatementSyntax local && local.IsConst)
                {
                    file.AddFinding(findings, local.GetFirstToken(), ConstantsFirst, "declare the constant at the top of the class, with the others");
                }

                if (node is TypeDeclarationSyntax type)
                {
                    FindConstantsFirst(file, type, findings);
                }

                if (node is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.NumericLiteralExpression))
                {
                    FindLiteral(file, literal, settings, findings);
                }
            }
        }

        private static void FindLiteral(SourceFile file, LiteralExpressionSyntax literal, RuleSettings settings, List<Finding> findings)
        {
            if (RuleSettings.HasAnyPrefix(file.Path, settings.NumberExemptPaths) || IsNamedAlready(literal))
            {
                return;
            }

            double value = Convert.ToDouble(literal.Token.Value);
            if (literal.Parent is PrefixUnaryExpressionSyntax prefix && prefix.IsKind(SyntaxKind.UnaryMinusExpression))
            {
                value = -value;
            }

            if (!settings.NumbersAllowed.Contains(value))
            {
                file.AddFinding(findings, literal.Token, NamedNumbers, $"give {literal.Token.Text} a name: a const at the top of the class");
            }
        }

        /*
        ┌─ NumberRules ───────────────────────────────────
        │  tells whether a number already sits in a named declaration
        ├─ example ───────────────────────────────────────
        │      private const int Size = 128;  →  true
        */
        private static bool IsNamedAlready(LiteralExpressionSyntax literal)
        {
            for (SyntaxNode node = literal.Parent; node != null; node = node.Parent)
            {
                switch (node)
                {
                    case BaseFieldDeclarationSyntax _:
                    case EnumMemberDeclarationSyntax _:
                    case AttributeArgumentSyntax _:
                    case ParameterSyntax _:
                        return true;
                    case LocalDeclarationStatementSyntax local when local.IsConst:
                        return true;
                    case PropertyDeclarationSyntax property:
                        return property.Initializer != null && property.Initializer.Span.Contains(literal.Span) || IsWholeArrowBody(property.ExpressionBody, literal);
                    case StatementSyntax _:
                    case BaseMethodDeclarationSyntax _:
                        return false;
                }
            }

            return false;
        }

        private static bool IsWholeArrowBody(ArrowExpressionClauseSyntax arrow, LiteralExpressionSyntax literal)
        {
            if (arrow == null)
            {
                return false;
            }

            ExpressionSyntax body = arrow.Expression;
            if (body is PrefixUnaryExpressionSyntax prefix)
            {
                body = prefix.Operand;
            }

            return body == literal;
        }

        private static void FindConstantsFirst(SourceFile file, TypeDeclarationSyntax type, List<Finding> findings)
        {
            bool hasSeenBehaviour = false;
            foreach (MemberDeclarationSyntax member in type.Members)
            {
                if (member is BaseMethodDeclarationSyntax || member is PropertyDeclarationSyntax)
                {
                    hasSeenBehaviour = true;
                }
                else if (hasSeenBehaviour && member is FieldDeclarationSyntax field && field.Modifiers.Any(SyntaxKind.ConstKeyword))
                {
                    file.AddFinding(findings, field.Declaration.Variables[0].Identifier, ConstantsFirst, "move the constant to the top of the class, above the methods and properties");
                }
            }
        }
    }
}
