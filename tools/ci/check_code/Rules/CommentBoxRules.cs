/*
╔═ CommentBoxRules.cs ══════════════════════════════════════════════════════════════════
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
    ┏━ CommentBoxRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks comment boxes against the format in AGENTS.md
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Run(SourceFile, List<Finding>)       →  void
    ┃      ReadSummary(SyntaxNode, SourceFile)  →  string
    */
    public static class CommentBoxRules
    {
        public const string FileHeader = "box-file-header";
        public const string Shape = "box-shape";
        public const string Summary = "box-summary";
        public const string Title = "box-title";
        public const string Methods = "box-methods";
        public const string Declares = "box-declares";

        private const int MaxSummaryWords = 12;
        private const int MaxMethodEntries = 6;
        private const string MethodsSection = "methods";
        private const string DeclaresSection = "declares";

        private static readonly BoxKind FileBox = new BoxKind("file header", '╔', '╠', '╚', '║', '═', 88, true, new[] { "declares", "reached from" });
        private static readonly BoxKind TypeBox = new BoxKind("type box", '┏', '┣', '┗', '┃', '━', 68, false, new[] { "type", "attributes", "cases", "methods", "created by" });
        private static readonly BoxKind MethodBox = new BoxKind("method box", '┌', '├', '└', '│', '─', 50, false, new[] { "in", "out", "example" });
        private static readonly BoxKind[] Kinds = { FileBox, TypeBox, MethodBox };

        public static void Run(SourceFile file, List<Finding> findings)
        {
            bool hasFileHeader = false;
            foreach (SyntaxTrivia trivia in file.Root.DescendantTrivia())
            {
                if (!trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
                {
                    continue;
                }

                CommentBox box = CommentBox.Read(file, trivia, Kinds);
                if (box == null)
                {
                    continue;
                }

                FindShape(file, box, findings);
                FindSummary(file, box, findings);
                if (box.Kind == FileBox)
                {
                    hasFileHeader = true;
                    FindFileHeader(file, box, findings);
                }
                else
                {
                    FindDeclarationBox(file, box, trivia, findings);
                }
            }

            if (!hasFileHeader)
            {
                file.AddFinding(findings, 1, FileHeader, "start the file with a ╔═ file header box (AGENTS.md, Code comments)");
            }
        }

        public static string ReadSummary(SyntaxNode declaration, SourceFile file)
        {
            foreach (SyntaxTrivia trivia in declaration.GetLeadingTrivia())
            {
                CommentBox box = trivia.IsKind(SyntaxKind.MultiLineCommentTrivia) ? CommentBox.Read(file, trivia, Kinds) : null;
                if (box != null && box.SummaryLines.Count > 0)
                {
                    return box.SummaryLines[0];
                }
            }

            return "";
        }

        private static void FindShape(SourceFile file, CommentBox box, List<Finding> findings)
        {
            BoxKind kind = box.Kind;
            int sectionIndex = -1;
            foreach (BoxLine line in box.Lines)
            {
                char first = line.Text[0];
                bool isBorder = first == kind.TopCorner || first == kind.SectionCorner || first == kind.BottomCorner;
                if (!isBorder && first != kind.Side)
                {
                    file.AddFinding(findings, line.Number, Shape, $"a line in a {kind.Label} starts with {kind.Side}, {kind.SectionCorner} or {kind.TopCorner}");
                    continue;
                }

                if (isBorder && line.Text.Length != kind.Width)
                {
                    file.AddFinding(findings, line.Number, Shape, $"this {kind.Label} border is {line.Text.Length} wide, it should be {kind.Width}");
                }

                if (first == kind.BottomCorner && !kind.HasBottomBorder)
                {
                    file.AddFinding(findings, line.Number, Shape, $"a {kind.Label} has no bottom border; only file headers do");
                }

                if (first != kind.SectionCorner)
                {
                    continue;
                }

                int index = Array.IndexOf(kind.Sections, line.Label);
                if (index < 0)
                {
                    file.AddFinding(findings, line.Number, Shape, $"'{line.Label}' is not a section of a {kind.Label}; the sections are {string.Join(", ", kind.Sections)}");
                }
                else if (index <= sectionIndex)
                {
                    file.AddFinding(findings, line.Number, Shape, $"put the sections of a {kind.Label} in this order: {string.Join(", ", kind.Sections)}");
                }

                sectionIndex = Math.Max(sectionIndex, index);
            }

            bool hasBottom = box.Lines[box.Lines.Count - 1].Text[0] == kind.BottomCorner;
            if (kind.HasBottomBorder && !hasBottom)
            {
                file.AddFinding(findings, box.Lines[box.Lines.Count - 1].Number, Shape, $"close the {kind.Label} with a {kind.BottomCorner} bottom border");
            }
        }

        private static void FindSummary(SourceFile file, CommentBox box, List<Finding> findings)
        {
            int line = box.Lines[0].Number;
            if (box.SummaryLines.Count != 1)
            {
                file.AddFinding(findings, line, Summary, $"a box has one summary line under its title, this one has {box.SummaryLines.Count}");
                return;
            }

            int words = box.SummaryLines[0].Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
            if (words > MaxSummaryWords)
            {
                file.AddFinding(findings, line + 1, Summary, $"the summary is {words} words, keep it to {MaxSummaryWords} or fewer");
            }
        }

        private static void FindFileHeader(SourceFile file, CommentBox box, List<Finding> findings)
        {
            int line = box.Lines[0].Number;
            string fileName = System.IO.Path.GetFileName(file.Path);
            if (line != 1 && file.GetLine(file.Root.GetFirstToken()) < line)
            {
                file.AddFinding(findings, line, FileHeader, "the file header box goes at the very top of the file");
            }

            if (box.Lines[0].Label != fileName)
            {
                file.AddFinding(findings, line, Title, $"title the file header {fileName}");
            }

            List<string> declared = box.GetEntries(DeclaresSection).Select(GetFirstWord).ToList();
            HashSet<string> allTypes = new HashSet<string>(file.Root.DescendantNodes().OfType<BaseTypeDeclarationSyntax>().Select(type => type.Identifier.Text));
            allTypes.UnionWith(file.Root.DescendantNodes().OfType<DelegateDeclarationSyntax>().Select(type => type.Identifier.Text));
            Finding finding = null;
            if (file.TopLevelTypes.Count > 1)
            {
                List<string> missing = file.TopLevelTypes.Select(type => type.Identifier.Text).Where(name => !declared.Contains(name)).ToList();
                if (missing.Count > 0)
                {
                    finding = file.AddFinding(findings, line, Declares, $"list every type in the file under 'declares'; missing {string.Join(", ", missing)}");
                }
            }

            List<string> stale = declared.Where(name => !allTypes.Contains(name)).ToList();
            if (stale.Count > 0)
            {
                finding = file.AddFinding(findings, line, Declares, $"'declares' lists {string.Join(", ", stale)}, which the file no longer has");
            }

            finding?.SetScope(1, file.Lines.Length);
        }

        private static void FindDeclarationBox(SourceFile file, CommentBox box, SyntaxTrivia trivia, List<Finding> findings)
        {
            MemberDeclarationSyntax declaration = trivia.Token.Parent?.AncestorsAndSelf().OfType<MemberDeclarationSyntax>().FirstOrDefault();
            if (declaration == null || declaration.GetFirstToken() != trivia.Token)
            {
                return;
            }

            int line = box.Lines[0].Number;
            if (declaration is DelegateDeclarationSyntax delegateDeclaration)
            {
                FindTitle(file, box, delegateDeclaration.Identifier.Text, findings);
                return;
            }

            BaseTypeDeclarationSyntax type = declaration as BaseTypeDeclarationSyntax;
            if (box.Kind == TypeBox && type == null)
            {
                file.AddFinding(findings, line, Shape, "a ┏━ box describes a type; use a ┌─ box for a method");
                return;
            }

            if (box.Kind == MethodBox && type != null)
            {
                file.AddFinding(findings, line, Shape, "a ┌─ box describes a method; use a ┏━ box for a type");
                return;
            }

            BaseTypeDeclarationSyntax owner = type ?? declaration.Parent as BaseTypeDeclarationSyntax;
            if (owner != null)
            {
                FindTitle(file, box, owner.Identifier.Text, findings);
            }

            if (type == null)
            {
                return;
            }

            List<string> entries = box.GetEntries(MethodsSection);
            HashSet<string> members = new HashSet<string>(type.DescendantNodes().OfType<MemberDeclarationSyntax>().Select(member => LayoutRules.GetNameToken(member).Text));
            List<string> stale = entries.Select(GetMethodName).Where(name => !members.Contains(name)).ToList();
            if (stale.Count > 0)
            {
                file.AddFinding(findings, line, Methods, $"'methods' lists {string.Join(", ", stale)}, which {type.Identifier.Text} doesn't have").SetScope(line, file.GetLastLine(type));
            }

            if (entries.Count > MaxMethodEntries)
            {
                file.AddFinding(findings, line, Methods, $"'methods' lists {entries.Count}, the limit is {MaxMethodEntries}: split the class, or list only what others call");
            }
        }

        private static void FindTitle(SourceFile file, CommentBox box, string expected, List<Finding> findings)
        {
            if (box.Lines[0].Label != expected)
            {
                file.AddFinding(findings, box.Lines[0].Number, Title, $"title the box {expected}, the type it describes or sits in");
            }
        }

        private static string GetFirstWord(string entry)
        {
            return entry.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
        }

        private static string GetMethodName(string entry)
        {
            string name = GetFirstWord(entry);
            int end = name.IndexOfAny(new[] { '(', '<', ',' });
            return end < 0 ? name : name.Substring(0, end);
        }
    }
}
