/*
╔═ SelfTest.cs ═════════════════════════════════════════════════════════════════════════
║  tools · check_code
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Driftward.Tools.CheckCode
{
    /*
    ┏━ SelfTest ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks the checker against its sample files
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      HasPassed(string, RuleSettings)  →  bool
    */
    public static class SelfTest
    {
        private const int OffsetGroup = 1;
        private const int RulesGroup = 2;
        private static readonly Regex Expectation = new Regex(@"expect([+-]\d+)?:\s*([a-z-]+(?:\s*,\s*[a-z-]+)*)", RegexOptions.Compiled);

        /*
        ┌─ SelfTest ──────────────────────────────────────
        │  checks the sample files report exactly what they say they should
        ├─ in ────────────────────────────────────────────
        │      samplesRoot   string         holds its own Assets folder
        │      settings      RuleSettings   the repo's real settings
        ├─ out ───────────────────────────────────────────
        │      bool                         true when every sample matches
        ├─ example ───────────────────────────────────────
        │      var x = 1; // expect: explicit-type  →  must be reported
        */
        public static bool HasPassed(string samplesRoot, RuleSettings settings)
        {
            HashSet<string> actual = new HashSet<string>();
            foreach (Finding finding in CodeCheck.Run(samplesRoot, settings, ChangedLines.CreateEverything()))
            {
                if (!finding.IsAllowed)
                {
                    actual.Add($"{finding.File}:{finding.Line}  {finding.Rule}");
                }
            }

            HashSet<string> expected = new HashSet<string>();
            foreach (string fullPath in Directory.EnumerateFiles(samplesRoot, "*.cs", SearchOption.AllDirectories))
            {
                string path = Path.GetRelativePath(samplesRoot, fullPath).Replace('\\', '/');
                string[] lines = File.ReadAllLines(fullPath);
                for (int i = 0; i < lines.Length; i++)
                {
                    Match match = Expectation.Match(lines[i]);
                    if (!match.Success)
                    {
                        continue;
                    }

                    int offset = match.Groups[OffsetGroup].Success ? int.Parse(match.Groups[OffsetGroup].Value) : 0;
                    foreach (string rule in match.Groups[RulesGroup].Value.Split(','))
                    {
                        expected.Add($"{path}:{i + 1 + offset}  {rule.Trim()}");
                    }
                }
            }

            foreach (string missing in expected.Except(actual).OrderBy(entry => entry, StringComparer.Ordinal))
            {
                Console.WriteLine($"not reported   {missing}");
            }

            foreach (string extra in actual.Except(expected).OrderBy(entry => entry, StringComparer.Ordinal))
            {
                Console.WriteLine($"not expected   {extra}");
            }

            bool isMatch = expected.SetEquals(actual);
            Console.WriteLine(isMatch ? $"Self-test passed: {expected.Count} findings, as the samples expect." : "Self-test FAILED.");
            return isMatch;
        }
    }
}
