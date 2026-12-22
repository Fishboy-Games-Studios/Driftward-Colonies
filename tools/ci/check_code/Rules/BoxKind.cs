/*
╔═ BoxKind.cs ══════════════════════════════════════════════════════════════════════════
║  tools · check_code rules
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Tools.CheckCode.Rules
{
    /*
    ┏━ BoxKind ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  describes one kind of comment box: characters, width, sections
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CommentBoxRules       three, one per kind
    */
    public sealed class BoxKind
    {
        public BoxKind(string label, char topCorner, char sectionCorner, char bottomCorner, char side, char rule, int width, bool hasBottomBorder, string[] sections)
        {
            Label = label;
            TopCorner = topCorner;
            SectionCorner = sectionCorner;
            BottomCorner = bottomCorner;
            Side = side;
            Rule = rule;
            Width = width;
            HasBottomBorder = hasBottomBorder;
            Sections = sections;
        }

        public string Label { get; }

        public char TopCorner { get; }

        public char SectionCorner { get; }

        public char BottomCorner { get; }

        public char Side { get; }

        public char Rule { get; }

        public int Width { get; }

        public bool HasBottomBorder { get; }

        public string[] Sections { get; }
    }
}
