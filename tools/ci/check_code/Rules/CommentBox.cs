/*
╔═ CommentBox.cs ═══════════════════════════════════════════════════════════════════════
║  tools · check_code rules
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      BoxLine      class
║      CommentBox   class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace Driftward.Tools.CheckCode.Rules
{
    /*
    ┏━ BoxLine ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds one line of a comment box
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CommentBox.Read
    */
    public sealed class BoxLine
    {
        public BoxLine(int number, string text, string label)
        {
            Number = number;
            Text = text;
            Label = label;
        }

        public int Number { get; }

        public string Text { get; }

        public string Label { get; }
    }

    /*
    ┏━ CommentBox ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds a comment box read from a block comment
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Read(SourceFile, SyntaxTrivia, BoxKind[])  →  CommentBox
    ┃      GetEntries(string)                         →  List<string>
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CommentBox.Read       one per box
    */
    public sealed class CommentBox
    {
        private const string CommentStart = "/*";
        private const string CommentEnd = "*/";

        private CommentBox(BoxKind kind)
        {
            Kind = kind;
            Lines = new List<BoxLine>();
            SummaryLines = new List<string>();
        }

        public BoxKind Kind { get; }

        public List<BoxLine> Lines { get; }

        public List<string> SummaryLines { get; }

        /*
        ┌─ CommentBox ────────────────────────────────────
        │  reads a block comment as a box
        ├─ in ────────────────────────────────────────────
        │      file     SourceFile
        │      trivia   SyntaxTrivia   a block comment
        │      kinds    BoxKind[]      told apart by top corner
        ├─ out ───────────────────────────────────────────
        │      CommentBox              null for a plain comment
        */
        public static CommentBox Read(SourceFile file, SyntaxTrivia trivia, BoxKind[] kinds)
        {
            string[] rawLines = trivia.ToString().Split('\n');
            int firstNumber = file.GetLine(trivia);
            CommentBox box = null;
            bool hasSeenSection = false;
            for (int i = 0; i < rawLines.Length; i++)
            {
                string text = rawLines[i].Trim();
                if (text.StartsWith(CommentStart))
                {
                    text = text.Substring(CommentStart.Length).Trim();
                }

                if (text.EndsWith(CommentEnd))
                {
                    text = text.Substring(0, text.Length - CommentEnd.Length).Trim();
                }

                if (text.Length == 0)
                {
                    continue;
                }

                if (box == null)
                {
                    BoxKind kind = System.Array.Find(kinds, candidate => candidate.TopCorner == text[0]);
                    if (kind == null)
                    {
                        return null;
                    }

                    box = new CommentBox(kind);
                }

                bool isSection = text[0] == box.Kind.SectionCorner;
                bool isSide = text[0] == box.Kind.Side;
                bool isLabelled = isSection || box.Lines.Count == 0;
                box.Lines.Add(new BoxLine(firstNumber + i, text, isLabelled ? ReadLabel(text, box.Kind) : ""));
                hasSeenSection = hasSeenSection || isSection;
                if (isSide && !hasSeenSection)
                {
                    box.SummaryLines.Add(text.Substring(1).Trim());
                }
            }

            return box;
        }

        public List<string> GetEntries(string section)
        {
            List<string> entries = new List<string>();
            bool isInside = false;
            foreach (BoxLine line in Lines)
            {
                if (line.Text[0] == Kind.Side)
                {
                    string entry = line.Text.Substring(1).Trim();
                    if (isInside && entry.Length > 0)
                    {
                        entries.Add(entry);
                    }
                }
                else
                {
                    isInside = line.Label == section;
                }
            }

            return entries;
        }

        private static string ReadLabel(string border, BoxKind kind)
        {
            return border.Substring(1).Trim(kind.Rule, ' ');
        }
    }
}
