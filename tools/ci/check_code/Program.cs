/*
╔═ Program.cs ══════════════════════════════════════════════════════════════════════════
║  tools · check_code
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      dotnet run --project tools/ci/check_code
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Driftward.Tools.CheckCode
{
    /*
    ┏━ Program ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  reads the command line, runs the check, prints the results
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Main(string[])  →  int
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      dotnet run            one per run
    */
    public static class Program
    {
        private const int ExitClean = 0;
        private const int ExitFailures = 1;
        private const int ExitCannotRun = 2;
        private const string DefaultBase = "origin/main";
        private const string ConfigPath = "tools/ci/code_rules.jsonc";
        private const string SamplesPath = "tools/ci/check_code/samples";
        private const string Usage = @"Checks changed C# against the code standards in AGENTS.md.

  dotnet run --project tools/ci/check_code                 lines changed since origin/main
  dotnet run --project tools/ci/check_code -- --base REF   lines changed since REF
  dotnet run --project tools/ci/check_code -- --all        every line, old code included
  dotnet run --project tools/ci/check_code -- --self-test  check the checker against its samples

Run it from anywhere inside the repo. Exits 1 if anything fails.";

        public static int Main(string[] arguments)
        {
            try
            {
                return Run(arguments);
            }
            catch (Exception exception) when (exception is InvalidOperationException || exception is IOException || exception is System.Text.Json.JsonException)
            {
                Console.Error.WriteLine($"check_code can't run: {exception.Message}");
                return ExitCannotRun;
            }
        }

        private static int Run(string[] arguments)
        {
            bool isEverything = arguments.Contains("--all");
            bool isSelfTest = arguments.Contains("--self-test");
            string baseReference = ReadOption(arguments, "--base") ?? DefaultBase;
            if (arguments.Contains("--help") || arguments.Contains("-h"))
            {
                Console.WriteLine(Usage);
                return ExitClean;
            }

            string root = FindRoot(Directory.GetCurrentDirectory());
            RuleSettings settings = RuleSettings.Load(Path.Combine(root, ConfigPath));
            if (isSelfTest)
            {
                return SelfTest.HasPassed(Path.Combine(root, SamplesPath), settings) ? ExitClean : ExitFailures;
            }

            ChangedLines changed = isEverything ? ChangedLines.CreateEverything() : ChangedLines.ReadFromGit(root, baseReference);
            List<Finding> findings = CodeCheck.Run(root, settings, changed);
            List<Finding> failures = findings.Where(finding => !finding.IsAllowed && finding.Kind == FindingKind.Failure).ToList();
            List<Finding> flags = findings.Where(finding => !finding.IsAllowed && finding.Kind == FindingKind.Flag).ToList();
            List<Finding> allowed = findings.Where(finding => finding.IsAllowed).ToList();

            WriteSection("FAILURES", "fix each one, then run again", failures, false);
            WriteSection("FLAGS", "split the method, or put  // check:allow one-thing <reason>  above it", flags, false);
            WriteSection("OVERRIDES", "allowed by a check:allow comment", allowed, true);
            string scope = isEverything ? "every line" : $"lines changed since {baseReference}";
            Console.WriteLine($"{failures.Count} failures, {flags.Count} flags, {allowed.Count} overrides ({scope}).");
            return failures.Count == 0 ? ExitClean : ExitFailures;
        }

        private static void WriteSection(string title, string hint, List<Finding> findings, bool showsReason)
        {
            if (findings.Count == 0)
            {
                return;
            }

            Console.WriteLine($"{title}: {hint}");
            foreach (Finding finding in findings)
            {
                string detail = showsReason ? $"allowed: {finding.AllowReason}" : finding.Message;
                Console.WriteLine($"{finding.File}:{finding.Line}  {finding.Rule}  {detail}");
            }

            Console.WriteLine();
        }

        private static string ReadOption(string[] arguments, string name)
        {
            int index = Array.IndexOf(arguments, name);
            return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
        }

        private static string FindRoot(string start)
        {
            for (DirectoryInfo folder = new DirectoryInfo(start); folder != null; folder = folder.Parent)
            {
                if (File.Exists(Path.Combine(folder.FullName, ConfigPath)))
                {
                    return folder.FullName;
                }
            }

            throw new InvalidOperationException($"no {ConfigPath} here or in any folder above; run it from inside the repo");
        }
    }
}
