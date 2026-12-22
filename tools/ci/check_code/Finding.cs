/*
╔═ Finding.cs ══════════════════════════════════════════════════════════════════════════
║  tools · check_code
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Tools.CheckCode
{
    /*
    ┏━ Finding ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  records one broken rule at one line
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      SetScope(int, int)  →  Finding
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      SourceFile.Report     one per broken rule
    */
    public sealed class Finding
    {
        public Finding(string file, int line, string rule, string message)
        {
            File = file;
            Line = line;
            Rule = rule;
            Message = message;
            ScopeStart = line;
            ScopeEnd = line;
            Kind = FindingKind.Failure;
        }

        public string File { get; }

        public int Line { get; }

        public string Rule { get; }

        public string Message { get; }

        public int ScopeStart { get; private set; }

        public int ScopeEnd { get; private set; }

        public FindingKind Kind { get; set; }

        public string AllowReason { get; set; }

        public bool IsAllowed => AllowReason != null;

        public Finding SetScope(int firstLine, int lastLine)
        {
            ScopeStart = firstLine;
            ScopeEnd = lastLine;
            return this;
        }
    }
}
