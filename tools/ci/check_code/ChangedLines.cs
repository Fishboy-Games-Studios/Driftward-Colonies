/*
╔═ ChangedLines.cs ═════════════════════════════════════════════════════════════════════
║  tools · check_code
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Driftward.Tools.CheckCode
{
    /*
    ┏━ ChangedLines ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  knows which lines differ from the base branch
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CreateEverything()           →  ChangedLines
    ┃      ReadFromGit(string, string)  →  ChangedLines
    ┃      HasChanges(string)           →  bool
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ReadFromGit, CreateEverything   one per run
    */
    public sealed class ChangedLines
    {
        private static readonly Regex Hunk = new Regex(@"^@@ -\S+ \+(\d+)(?:,(\d+))? @@", RegexOptions.Compiled);
        private const string NewFilePrefix = "+++ b/";
        private const int FirstLineGroup = 1;
        private const int LineCountGroup = 2;

        private readonly Dictionary<string, List<int[]>> rangesByFile = new Dictionary<string, List<int[]>>();
        private readonly HashSet<string> wholeFiles = new HashSet<string>();
        private readonly bool isEverything;

        private ChangedLines(bool isEverything)
        {
            this.isEverything = isEverything;
        }

        public static ChangedLines CreateEverything()
        {
            return new ChangedLines(true);
        }

        public static ChangedLines ReadFromGit(string root, string baseReference)
        {
            ChangedLines changed = new ChangedLines(false);
            string mergeBase = RunGit(root, $"merge-base {baseReference} HEAD").Trim();
            string diff = RunGit(root, $"-c core.quotepath=off diff -U0 -M --no-color {mergeBase} -- *.cs");
            string file = null;
            foreach (string line in diff.Split('\n'))
            {
                if (line.StartsWith(NewFilePrefix, StringComparison.Ordinal))
                {
                    file = line.Substring(NewFilePrefix.Length).TrimEnd('\t', '\r');
                    continue;
                }

                Match hunk = Hunk.Match(line);
                if (hunk.Success && file != null)
                {
                    int first = int.Parse(hunk.Groups[FirstLineGroup].Value);
                    int count = hunk.Groups[LineCountGroup].Success ? int.Parse(hunk.Groups[LineCountGroup].Value) : 1;
                    changed.AddRange(file, first, first + count - 1);
                }
            }

            string untracked = RunGit(root, "-c core.quotepath=off ls-files --others --exclude-standard -- *.cs");
            foreach (string path in untracked.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                changed.wholeFiles.Add(path.Trim());
            }

            return changed;
        }

        public bool HasChanges(string file)
        {
            return isEverything || wholeFiles.Contains(file) || rangesByFile.ContainsKey(file);
        }

        public bool HasChanges(string file, int firstLine, int lastLine)
        {
            if (isEverything || wholeFiles.Contains(file))
            {
                return true;
            }

            if (!rangesByFile.TryGetValue(file, out List<int[]> ranges))
            {
                return false;
            }

            foreach (int[] range in ranges)
            {
                if (range[0] <= lastLine && range[1] >= firstLine)
                {
                    return true;
                }
            }

            return false;
        }

        private void AddRange(string file, int firstLine, int lastLine)
        {
            if (lastLine < firstLine)
            {
                return;
            }

            if (!rangesByFile.TryGetValue(file, out List<int[]> ranges))
            {
                ranges = new List<int[]>();
                rangesByFile[file] = ranges;
            }

            ranges.Add(new int[] { firstLine, lastLine });
        }

        private static string RunGit(string root, string arguments)
        {
            ProcessStartInfo start = new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            using (Process process = Process.Start(start))
            {
                string output = process.StandardOutput.ReadToEnd();
                string errors = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException($"git {arguments} failed: {errors.Trim()}");
                }

                return output;
            }
        }
    }
}
