/*
╔═ SourceFile.cs ═══════════════════════════════════════════════════════════════════════
║  tools · check_code
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Driftward.Tools.CheckCode
{
    /*
    ┏━ SourceFile ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds one parsed C# file with its top-level types
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Read(string, string, RuleSettings)                      →  SourceFile
    ┃      GetLine(SyntaxToken)                                    →  int
    ┃      GetLastLine(SyntaxNode)                                 →  int
    ┃      AddFinding(List<Finding>, SyntaxToken, string, string)  →  Finding
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      SourceFile.Read       one per C# file
    */
    public sealed class SourceFile
    {
        private SourceFile(string path, string text, bool isTest)
        {
            Path = path;
            Text = text;
            IsTest = isTest;
            Lines = text.Split('\n');
            Tree = CSharpSyntaxTree.ParseText(text);
            Root = Tree.GetRoot();
            TypeName = System.IO.Path.GetFileNameWithoutExtension(path);
            TopLevelTypes = new List<BaseTypeDeclarationSyntax>();
            foreach (SyntaxNode node in Root.DescendantNodes(IsNotInsideType))
            {
                if (node is BaseTypeDeclarationSyntax type)
                {
                    TopLevelTypes.Add(type);
                }
            }

            MainType = TopLevelTypes.Find(type => type.Identifier.Text == TypeName);
        }

        public string Path { get; }

        public string Text { get; }

        public bool IsTest { get; }

        public string[] Lines { get; }

        public SyntaxTree Tree { get; }

        public SyntaxNode Root { get; }

        public string TypeName { get; }

        public List<BaseTypeDeclarationSyntax> TopLevelTypes { get; }

        public BaseTypeDeclarationSyntax MainType { get; }

        public static SourceFile Read(string root, string path, RuleSettings settings)
        {
            string text = File.ReadAllText(System.IO.Path.Combine(root, path)).Replace("\r\n", "\n");
            return new SourceFile(path, text, settings.IsTestPath(path));
        }

        public int GetLine(SyntaxToken token)
        {
            return Tree.GetLineSpan(token.Span).StartLinePosition.Line + 1;
        }

        public int GetLine(SyntaxNode node)
        {
            return GetLine(node.GetFirstToken());
        }

        public int GetLastLine(SyntaxNode node)
        {
            return Tree.GetLineSpan(node.Span).EndLinePosition.Line + 1;
        }

        public int GetLine(SyntaxTrivia trivia)
        {
            return Tree.GetLineSpan(trivia.Span).StartLinePosition.Line + 1;
        }

        public Finding AddFinding(List<Finding> findings, SyntaxToken token, string rule, string message)
        {
            Finding finding = new Finding(Path, GetLine(token), rule, message);
            findings.Add(finding);
            return finding;
        }

        public Finding AddFinding(List<Finding> findings, int line, string rule, string message)
        {
            Finding finding = new Finding(Path, line, rule, message);
            findings.Add(finding);
            return finding;
        }

        private static bool IsNotInsideType(SyntaxNode node)
        {
            return !(node is BaseTypeDeclarationSyntax);
        }
    }
}
