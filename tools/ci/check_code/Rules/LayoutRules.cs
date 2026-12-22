/*
╔═ LayoutRules.cs ══════════════════════════════════════════════════════════════════════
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
    ┏━ LayoutRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks var, braces, nesting, namespaces, access modifiers, XML docs, regions
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Run(SourceFile, RuleSettings, List<Finding>)  →  void
    ┃      GetNameToken(MemberDeclarationSyntax)         →  SyntaxToken
    */
    public static class LayoutRules
    {
        public const string ExplicitType = "explicit-type";
        public const string BlockNamespace = "block-namespace";
        public const string ExplicitAccess = "explicit-access";
        public const string NoXmlDoc = "no-xml-doc";
        public const string NoRegion = "no-region";
        public const string Braces = "braces";
        public const string Nesting = "nesting";

        private const string VarMessage = "write the type instead of var";

        public static void Run(SourceFile file, RuleSettings settings, List<Finding> findings)
        {
            foreach (SyntaxNode node in file.Root.DescendantNodes())
            {
                FindVar(file, node, findings);
                FindBraces(file, node, findings);
                if (node is FileScopedNamespaceDeclarationSyntax fileScoped)
                {
                    file.AddFinding(findings, fileScoped.NamespaceKeyword, BlockNamespace, "use a block namespace: namespace X { ... }");
                }

                if (node is MemberDeclarationSyntax member && ShouldHaveAccess(member) && !HasAccess(member))
                {
                    file.AddFinding(findings, GetNameToken(member), ExplicitAccess, "write the access modifier (private, public, internal or protected)");
                }

                if (node is BaseMethodDeclarationSyntax || node is AccessorDeclarationSyntax)
                {
                    FindNesting(file, node, 0, settings.MaxNesting, findings);
                }
            }

            foreach (SyntaxTrivia trivia in file.Root.DescendantTrivia(descendIntoTrivia: true))
            {
                if (trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
                {
                    file.AddFinding(findings, file.GetLine(trivia), NoXmlDoc, "use a comment box (AGENTS.md, Code comments), not /// or /**");
                }

                if (trivia.IsKind(SyntaxKind.RegionDirectiveTrivia))
                {
                    file.AddFinding(findings, file.GetLine(trivia), NoRegion, "use a divider comment (// ─── label ───), not #region");
                }
            }
        }

        private static void FindVar(SourceFile file, SyntaxNode node, List<Finding> findings)
        {
            if (node is VariableDeclarationSyntax declaration && declaration.Type.IsVar)
            {
                bool isAnonymous = declaration.Variables.Any(variable => variable.Initializer?.Value is AnonymousObjectCreationExpressionSyntax);
                if (!isAnonymous)
                {
                    file.AddFinding(findings, declaration.Type.GetFirstToken(), ExplicitType, VarMessage);
                }
            }
            else if (node is ForEachStatementSyntax each && each.Type.IsVar)
            {
                file.AddFinding(findings, each.Type.GetFirstToken(), ExplicitType, VarMessage);
            }
            else if (node is DeclarationExpressionSyntax expression && expression.Type.IsVar)
            {
                file.AddFinding(findings, expression.Type.GetFirstToken(), ExplicitType, VarMessage);
            }
        }

        private static void FindBraces(SourceFile file, SyntaxNode node, List<Finding> findings)
        {
            StatementSyntax body = null;
            switch (node)
            {
                case IfStatementSyntax ifStatement:
                    body = ifStatement.Statement;
                    break;
                case ElseClauseSyntax elseClause when !(elseClause.Statement is IfStatementSyntax):
                    body = elseClause.Statement;
                    break;
                case ForStatementSyntax forStatement:
                    body = forStatement.Statement;
                    break;
                case CommonForEachStatementSyntax forEachStatement:
                    body = forEachStatement.Statement;
                    break;
                case WhileStatementSyntax whileStatement:
                    body = whileStatement.Statement;
                    break;
                case DoStatementSyntax doStatement:
                    body = doStatement.Statement;
                    break;
            }

            if (body == null || body is BlockSyntax)
            {
                return;
            }

            if (file.GetLine(body) != file.GetLine(node))
            {
                file.AddFinding(findings, body.GetFirstToken(), Braces, "put braces around a body that sits on its own line");
            }
        }

        /*
        ┌─ LayoutRules ───────────────────────────────────
        │  reports the first block nested deeper than the limit
        ├─ example ───────────────────────────────────────
        │      limit 3, if in for in if in foreach  →  1 finding
        */
        private static void FindNesting(SourceFile file, SyntaxNode node, int depth, int limit, List<Finding> findings)
        {
            foreach (SyntaxNode child in node.ChildNodes())
            {
                if (child is BaseTypeDeclarationSyntax)
                {
                    continue;
                }

                int childDepth = depth;
                if (IsNestingStatement(child) && !IsElseIf(child))
                {
                    childDepth = depth + 1;
                }

                if (childDepth > limit)
                {
                    file.AddFinding(findings, child.GetFirstToken(), Nesting, $"nested {childDepth} blocks deep, the limit is {limit}: return early or move the inner part to its own method");
                    continue;
                }

                FindNesting(file, child, childDepth, limit, findings);
            }
        }

        private static bool IsNestingStatement(SyntaxNode node)
        {
            return node is IfStatementSyntax
                || node is ForStatementSyntax
                || node is CommonForEachStatementSyntax
                || node is WhileStatementSyntax
                || node is DoStatementSyntax
                || node is SwitchStatementSyntax
                || node is TryStatementSyntax
                || node is UsingStatementSyntax
                || node is LockStatementSyntax;
        }

        private static bool IsElseIf(SyntaxNode node)
        {
            return node is IfStatementSyntax && node.Parent is ElseClauseSyntax;
        }

        private static bool ShouldHaveAccess(MemberDeclarationSyntax member)
        {
            if (member.Parent is InterfaceDeclarationSyntax || member.Modifiers.Any(SyntaxKind.PartialKeyword) && member is MethodDeclarationSyntax)
            {
                return false;
            }

            switch (member)
            {
                case MethodDeclarationSyntax method:
                    return method.ExplicitInterfaceSpecifier == null;
                case PropertyDeclarationSyntax property:
                    return property.ExplicitInterfaceSpecifier == null;
                case EventDeclarationSyntax eventDeclaration:
                    return eventDeclaration.ExplicitInterfaceSpecifier == null;
                case IndexerDeclarationSyntax indexer:
                    return indexer.ExplicitInterfaceSpecifier == null;
                case ConstructorDeclarationSyntax constructor:
                    return !constructor.Modifiers.Any(SyntaxKind.StaticKeyword);
                case FieldDeclarationSyntax _:
                case EventFieldDeclarationSyntax _:
                case BaseTypeDeclarationSyntax _:
                case DelegateDeclarationSyntax _:
                    return true;
                default:
                    return false;
            }
        }

        private static bool HasAccess(MemberDeclarationSyntax member)
        {
            return member.Modifiers.Any(SyntaxKind.PublicKeyword)
                || member.Modifiers.Any(SyntaxKind.PrivateKeyword)
                || member.Modifiers.Any(SyntaxKind.ProtectedKeyword)
                || member.Modifiers.Any(SyntaxKind.InternalKeyword);
        }

        public static SyntaxToken GetNameToken(MemberDeclarationSyntax member)
        {
            switch (member)
            {
                case BaseTypeDeclarationSyntax type:
                    return type.Identifier;
                case DelegateDeclarationSyntax delegateDeclaration:
                    return delegateDeclaration.Identifier;
                case MethodDeclarationSyntax method:
                    return method.Identifier;
                case ConstructorDeclarationSyntax constructor:
                    return constructor.Identifier;
                case PropertyDeclarationSyntax property:
                    return property.Identifier;
                case EventDeclarationSyntax eventDeclaration:
                    return eventDeclaration.Identifier;
                case BaseFieldDeclarationSyntax field:
                    return field.Declaration.Variables[0].Identifier;
                default:
                    return member.GetFirstToken();
            }
        }
    }
}
