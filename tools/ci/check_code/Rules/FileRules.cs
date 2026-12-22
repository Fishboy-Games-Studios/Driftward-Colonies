/*
╔═ FileRules.cs ════════════════════════════════════════════════════════════════════════
║  tools · check_code rules
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run  →  every changed file
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Driftward.Tools.CheckCode.Rules
{
    /*
    ┏━ FileRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks what shares a file, plus its name and namespace
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Run(SourceFile, RuleSettings, , HashSet<string>>, List<Finding>)  →  void
    ┃      GetNames(SyntaxNode)                                              →  HashSet<string>
    */
    public static class FileRules
    {
        public const string FileName = "file-name";
        public const string NamespaceFolder = "namespace-folder";
        public const string OneClassPerFile = "one-class-per-file";
        public const string HelperBelongs = "helper-belongs";
        public const string HelperOwnFile = "helper-own-file";

        private const int FilesBeforeOwnFile = 2;
        private const string SerializableAttribute = "Serializable";

        public static void Run(SourceFile file, RuleSettings settings, Dictionary<string, HashSet<string>> namesByFile, List<Finding> findings)
        {
            if (file.TopLevelTypes.Count == 0)
            {
                return;
            }

            if (file.MainType == null)
            {
                file.AddFinding(findings, file.TopLevelTypes[0].Identifier, FileName, $"name the file after its main type, or name a type {file.TypeName}");
            }

            FindNamespace(file, settings, findings);
            FindClassCount(file, findings);
            if (file.MainType == null)
            {
                return;
            }

            foreach (BaseTypeDeclarationSyntax helper in file.TopLevelTypes)
            {
                if (helper == file.MainType)
                {
                    continue;
                }

                string name = helper.Identifier.Text;
                if (!IsConnected(file, helper))
                {
                    file.AddFinding(findings, helper.Identifier, HelperBelongs, $"nothing else in {file.TypeName}.cs uses {name} and it uses nothing here, so it belongs in another file");
                }

                int users = namesByFile.Count(entry => entry.Key != file.Path && entry.Value.Contains(name));
                if (users >= FilesBeforeOwnFile)
                {
                    file.AddFinding(findings, helper.Identifier, HelperOwnFile, $"{name} is used by {users} other files, so give it its own file");
                }
            }
        }

        public static HashSet<string> GetNames(SyntaxNode node)
        {
            HashSet<string> names = new HashSet<string>();
            foreach (SyntaxNode child in node.DescendantNodes())
            {
                if (child is SimpleNameSyntax name)
                {
                    names.Add(name.Identifier.Text);
                }
            }

            return names;
        }

        private static bool IsConnected(SourceFile file, BaseTypeDeclarationSyntax helper)
        {
            HashSet<string> helperNames = GetNames(helper);
            foreach (BaseTypeDeclarationSyntax other in file.TopLevelTypes)
            {
                if (other != helper && (helperNames.Contains(other.Identifier.Text) || GetNames(other).Contains(helper.Identifier.Text)))
                {
                    return true;
                }
            }

            return false;
        }

        private static void FindNamespace(SourceFile file, RuleSettings settings, List<Finding> findings)
        {
            string expected = GetExpectedNamespace(file.Path, settings);
            if (expected == null)
            {
                return;
            }

            BaseNamespaceDeclarationSyntax declaration = file.Root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>().FirstOrDefault();
            if (declaration == null)
            {
                file.AddFinding(findings, file.TopLevelTypes[0].Identifier, NamespaceFolder, $"put the file's types in namespace {expected}");
                return;
            }

            string actual = declaration.Name.ToString();
            if (actual != expected && !actual.StartsWith(expected + ".", StringComparison.Ordinal))
            {
                file.AddFinding(findings, declaration.Name.GetFirstToken(), NamespaceFolder, $"a file in this folder belongs in namespace {expected}, not {actual}");
            }
        }

        /*
        ┌─ FileRules ─────────────────────────────────────
        │  works out the namespace a file's folder calls for
        ├─ example ───────────────────────────────────────
        │      Assets/Scripts/Economy/Wallet.cs  →  Driftward.Economy
        */
        private static string GetExpectedNamespace(string path, RuleSettings settings)
        {
            string longestPrefix = null;
            foreach (string prefix in settings.NamespacePaths.Keys)
            {
                bool isLonger = longestPrefix == null || prefix.Length > longestPrefix.Length;
                if (isLonger && path.StartsWith(prefix, StringComparison.Ordinal))
                {
                    longestPrefix = prefix;
                }
            }

            if (longestPrefix != null)
            {
                return settings.NamespacePaths[longestPrefix];
            }

            if (settings.ScriptsPath.Length == 0 || !path.StartsWith(settings.ScriptsPath, StringComparison.Ordinal))
            {
                return null;
            }

            string[] folders = path.Substring(settings.ScriptsPath.Length).Split('/');
            return folders.Length == 1 ? settings.NamespaceRoot : settings.NamespaceRoot + "." + folders[0];
        }

        private static void FindClassCount(SourceFile file, List<Finding> findings)
        {
            List<BaseTypeDeclarationSyntax> behaviourTypes = file.TopLevelTypes.Where(HasBehaviour).ToList();
            if (behaviourTypes.Count < FilesBeforeOwnFile)
            {
                return;
            }

            BaseTypeDeclarationSyntax keeper = behaviourTypes.Contains(file.MainType) ? file.MainType : behaviourTypes[0];
            foreach (BaseTypeDeclarationSyntax type in behaviourTypes)
            {
                if (type != keeper)
                {
                    file.AddFinding(findings, type.Identifier, OneClassPerFile, $"{type.Identifier.Text} has methods of its own, so give it its own file; only enums and plain data types share a file");
                }
            }
        }

        /*
        ┌─ FileRules ─────────────────────────────────────
        │  tells a class with behaviour from a plain data type
        ├─ example ───────────────────────────────────────
        │      [Serializable] class of fields  →  false
        */
        private static bool HasBehaviour(BaseTypeDeclarationSyntax type)
        {
            if (type is InterfaceDeclarationSyntax)
            {
                return true;
            }

            if (!(type is ClassDeclarationSyntax classDeclaration))
            {
                return false;
            }

            bool isSerializable = classDeclaration.AttributeLists.ToString().Contains(SerializableAttribute);
            bool hasMethods = classDeclaration.Members.OfType<MethodDeclarationSyntax>().Any();
            return hasMethods && !isSerializable;
        }
    }
}
