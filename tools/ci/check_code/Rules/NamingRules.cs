/*
╔═ NamingRules.cs ══════════════════════════════════════════════════════════════════════
║  tools · check_code rules
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run  →  every changed file
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Driftward.Tools.CheckCode.Rules
{
    /*
    ┏━ NamingRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks names: full words, verbs, bool prefixes, acronyms, suffixes
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Run(SourceFile, RuleSettings, HashSet<string>, List<Finding>)  →  void
    ┃      IsTestMethod(MethodDeclarationSyntax)                          →  bool
    */
    public static class NamingRules
    {
        public const string FullWords = "full-words";
        public const string MethodVerb = "method-verb";
        public const string BoolPrefix = "bool-prefix";
        public const string AcronymCaps = "acronym-caps";
        public const string InterfacePrefix = "interface-prefix";
        public const string TypeSuffix = "type-suffix";
        public const string TestClassSuffix = "test-class-suffix";
        public const string TestMethodSentence = "test-method-sentence";
        public const string EventName = "event-name";
        public const string HandlerName = "handler-name";

        private const string HandlerPrefix = "On";
        private const string TestSuffix = "Tests";
        private const string Discard = "_";
        private static readonly string[] TestAttributes = { "Test", "UnityTest", "TestCase", "TestCaseSource", "SetUp", "TearDown", "OneTimeSetUp", "OneTimeTearDown", "UnitySetUp", "UnityTearDown" };

        public static void Run(SourceFile file, RuleSettings settings, HashSet<string> eventNames, List<Finding> findings)
        {
            foreach (SyntaxNode node in file.Root.DescendantNodes())
            {
                foreach (SyntaxToken name in GetDeclaredNames(node))
                {
                    FindAcronyms(file, name, settings, findings);
                }

                foreach (SyntaxToken name in GetVariableNames(node))
                {
                    FindFullWords(file, name, settings, findings);
                }

                switch (node)
                {
                    case MethodDeclarationSyntax method:
                        FindMethod(file, method, settings, findings);
                        break;
                    case PropertyDeclarationSyntax property when IsBool(property.Type) && !IsDictatedElsewhere(property.Modifiers, property.ExplicitInterfaceSpecifier):
                        FindBool(file, property.Identifier, settings.BoolPrefixes, settings, findings);
                        break;
                    case FieldDeclarationSyntax field when IsBool(field.Declaration.Type):
                        foreach (VariableDeclaratorSyntax variable in field.Declaration.Variables)
                        {
                            FindBool(file, variable.Identifier, settings.BoolPrefixes, settings, findings);
                        }

                        break;
                    case InterfaceDeclarationSyntax interfaceDeclaration:
                        FindInterface(file, interfaceDeclaration, findings);
                        break;
                    case ClassDeclarationSyntax classDeclaration:
                        FindClass(file, classDeclaration, settings, findings);
                        break;
                    case EventFieldDeclarationSyntax eventField:
                        foreach (VariableDeclaratorSyntax variable in eventField.Declaration.Variables)
                        {
                            FindEvent(file, variable.Identifier, findings);
                        }

                        break;
                    case AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.AddAssignmentExpression):
                        FindHandler(file, assignment, eventNames, findings);
                        break;
                }
            }
        }

        public static bool IsTestMethod(MethodDeclarationSyntax method)
        {
            foreach (AttributeListSyntax list in method.AttributeLists)
            {
                foreach (AttributeSyntax attribute in list.Attributes)
                {
                    string name = attribute.Name.ToString();
                    if (TestAttributes.Contains(name.Substring(name.LastIndexOf('.') + 1)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void FindMethod(SourceFile file, MethodDeclarationSyntax method, RuleSettings settings, List<Finding> findings)
        {
            string name = method.Identifier.Text;
            if (IsTestMethod(method))
            {
                bool isTestCase = method.AttributeLists.ToString().Contains("Test");
                if (isTestCase && !name.Contains('_'))
                {
                    file.AddFinding(findings, method.Identifier, TestMethodSentence, "name the test as a sentence joined with underscores: It_saves_when_the_game_closes");
                }

                return;
            }

            if (IsDictatedElsewhere(method.Modifiers, method.ExplicitInterfaceSpecifier))
            {
                return;
            }

            if (IsBool(method.ReturnType))
            {
                FindBool(file, method.Identifier, settings.BoolMethodPrefixes, settings, findings);
            }

            string owner = (method.Parent as BaseTypeDeclarationSyntax)?.Identifier.Text;
            bool isExempt = settings.VerbExemptClasses.Contains(owner) || settings.VerbExemptMethods.Contains(name);
            if (!isExempt && !settings.MethodVerbs.Contains(NameWords.GetFirst(name)))
            {
                file.AddFinding(findings, method.Identifier, MethodVerb, $"start the name with a verb from methodVerbs in tools/ci/code_rules.jsonc; '{NameWords.GetFirst(name)}' is not on the list");
            }
        }

        private static void FindBool(SourceFile file, SyntaxToken name, List<string> prefixes, RuleSettings settings, List<Finding> findings)
        {
            if (!NameWords.HasFirstWordIn(name.Text, prefixes))
            {
                file.AddFinding(findings, name, BoolPrefix, $"start a bool's name with {string.Join(", ", prefixes)}");
            }
        }

        private static void FindAcronyms(SourceFile file, SyntaxToken name, RuleSettings settings, List<Finding> findings)
        {
            List<string> words = NameWords.GetWords(name.Text);
            for (int i = 0; i < words.Count; i++)
            {
                string word = words[i];
                string upper = word.ToUpperInvariant();
                bool isLeadingLowercase = i == 0 && word == word.ToLowerInvariant();
                if (settings.Acronyms.Contains(upper) && word != upper && !isLeadingLowercase)
                {
                    file.AddFinding(findings, name, AcronymCaps, $"write {upper} in capitals, not {word}");
                    return;
                }
            }
        }

        private static void FindFullWords(SourceFile file, SyntaxToken name, RuleSettings settings, List<Finding> findings)
        {
            string text = name.Text;
            if (text == Discard || settings.ShortNamesAllowed.Contains(text))
            {
                return;
            }

            if (text.Length == 1)
            {
                file.AddFinding(findings, name, FullWords, $"use a full word instead of '{text}'");
                return;
            }

            foreach (string word in NameWords.GetWords(text))
            {
                if (settings.AbbreviationsBanned.Contains(word.ToLowerInvariant()))
                {
                    file.AddFinding(findings, name, FullWords, $"spell out '{word}' in '{text}'");
                    return;
                }
            }
        }

        private static void FindInterface(SourceFile file, InterfaceDeclarationSyntax declaration, List<Finding> findings)
        {
            string name = declaration.Identifier.Text;
            bool hasPrefix = name.Length > 1 && name[0] == 'I' && char.IsUpper(name[1]);
            if (!hasPrefix)
            {
                file.AddFinding(findings, declaration.Identifier, InterfacePrefix, "start an interface's name with I");
            }
        }

        private static void FindClass(SourceFile file, ClassDeclarationSyntax declaration, RuleSettings settings, List<Finding> findings)
        {
            string name = declaration.Identifier.Text;
            bool hasTests = declaration.Members.OfType<MethodDeclarationSyntax>().Any(IsTestMethod);
            if (hasTests && !name.EndsWith(TestSuffix, StringComparison.Ordinal))
            {
                file.AddFinding(findings, declaration.Identifier, TestClassSuffix, $"end a test class's name with {TestSuffix}");
            }

            if (declaration.BaseList == null)
            {
                return;
            }

            string baseName = declaration.BaseList.Types[0].Type.ToString();
            baseName = baseName.Substring(baseName.LastIndexOf('.') + 1);
            if (settings.BaseTypeSuffixes.TryGetValue(baseName, out List<string> suffixes) && !suffixes.Any(suffix => name.EndsWith(suffix, StringComparison.Ordinal)))
            {
                file.AddFinding(findings, declaration.Identifier, TypeSuffix, $"end the name of a {baseName} with {string.Join(" or ", suffixes)}");
            }
        }

        private static void FindEvent(SourceFile file, SyntaxToken name, List<Finding> findings)
        {
            if (HasHandlerPrefix(name.Text))
            {
                file.AddFinding(findings, name, EventName, "name an event for what happened (TabChanged), without On");
            }
        }

        private static void FindHandler(SourceFile file, AssignmentExpressionSyntax assignment, HashSet<string> eventNames, List<Finding> findings)
        {
            SyntaxToken? eventName = GetSimpleName(assignment.Left);
            SyntaxToken? handler = GetSimpleName(assignment.Right);
            if (eventName == null || handler == null || !eventNames.Contains(eventName.Value.Text))
            {
                return;
            }

            if (!HasHandlerPrefix(handler.Value.Text))
            {
                file.AddFinding(findings, handler.Value, HandlerName, $"start the name of a method that handles an event with {HandlerPrefix}");
            }
        }

        private static bool HasHandlerPrefix(string name)
        {
            return name.Length > HandlerPrefix.Length && name.StartsWith(HandlerPrefix, StringComparison.Ordinal) && char.IsUpper(name[HandlerPrefix.Length]);
        }

        private static SyntaxToken? GetSimpleName(ExpressionSyntax expression)
        {
            switch (expression)
            {
                case IdentifierNameSyntax identifier:
                    return identifier.Identifier;
                case MemberAccessExpressionSyntax access when access.Name is IdentifierNameSyntax:
                    return access.Name.Identifier;
                default:
                    return null;
            }
        }

        private static bool IsBool(TypeSyntax type)
        {
            return type is PredefinedTypeSyntax predefined && predefined.Keyword.IsKind(SyntaxKind.BoolKeyword);
        }

        private static bool IsDictatedElsewhere(SyntaxTokenList modifiers, ExplicitInterfaceSpecifierSyntax explicitInterface)
        {
            return explicitInterface != null || modifiers.Any(SyntaxKind.OverrideKeyword);
        }

        private static IEnumerable<SyntaxToken> GetVariableNames(SyntaxNode node)
        {
            switch (node)
            {
                case VariableDeclaratorSyntax variable:
                    yield return variable.Identifier;
                    break;
                case ParameterSyntax parameter when !IsLambdaParameter(parameter):
                    yield return parameter.Identifier;
                    break;
                case ForEachStatementSyntax each:
                    yield return each.Identifier;
                    break;
                case SingleVariableDesignationSyntax designation:
                    yield return designation.Identifier;
                    break;
                case CatchDeclarationSyntax catchDeclaration when !catchDeclaration.Identifier.IsKind(SyntaxKind.None):
                    yield return catchDeclaration.Identifier;
                    break;
            }
        }

        private static IEnumerable<SyntaxToken> GetDeclaredNames(SyntaxNode node)
        {
            foreach (SyntaxToken name in GetVariableNames(node))
            {
                yield return name;
            }

            switch (node)
            {
                case BaseTypeDeclarationSyntax type:
                    yield return type.Identifier;
                    break;
                case MethodDeclarationSyntax method when !IsTestMethod(method):
                    yield return method.Identifier;
                    break;
                case PropertyDeclarationSyntax property:
                    yield return property.Identifier;
                    break;
                case EnumMemberDeclarationSyntax enumMember:
                    yield return enumMember.Identifier;
                    break;
                case BaseNamespaceDeclarationSyntax namespaceDeclaration:
                    foreach (SyntaxToken token in namespaceDeclaration.Name.DescendantTokens())
                    {
                        if (token.IsKind(SyntaxKind.IdentifierToken))
                        {
                            yield return token;
                        }
                    }

                    break;
            }
        }

        private static bool IsLambdaParameter(ParameterSyntax parameter)
        {
            return parameter.Parent is LambdaExpressionSyntax || parameter.Parent?.Parent is LambdaExpressionSyntax || parameter.Parent?.Parent is AnonymousMethodExpressionSyntax;
        }
    }
}
