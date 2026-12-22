/*
╔═ RuleSettings.cs ═════════════════════════════════════════════════════════════════════
║  tools · check_code
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Driftward.Tools.CheckCode
{
    /*
    ┏━ RuleSettings ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds the settings read from code_rules.jsonc
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Load(string)                        →  RuleSettings
    ┃      IsOff(string)                       →  bool
    ┃      GetKind(string, FindingKind)        →  FindingKind
    ┃      IsTestPath(string)                  →  bool
    ┃      IsChecked(string)                   →  bool
    ┃      HasAnyPrefix(string, List<string>)  →  bool
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      RuleSettings.Load     one per run
    */
    public sealed class RuleSettings
    {
        private const string RuleOff = "off";
        private const string RuleFlag = "flag";
        private const string RuleFail = "fail";

        public List<string> Include { get; set; } = new List<string>();

        public List<string> Exclude { get; set; } = new List<string>();

        public List<string> TestPaths { get; set; } = new List<string>();

        public Dictionary<string, string> Rules { get; set; } = new Dictionary<string, string>();

        public string NamespaceRoot { get; set; } = "";

        public string ScriptsPath { get; set; } = "";

        public Dictionary<string, string> NamespacePaths { get; set; } = new Dictionary<string, string>();

        public List<string> ShortNamesAllowed { get; set; } = new List<string>();

        public List<string> AbbreviationsBanned { get; set; } = new List<string>();

        public List<double> NumbersAllowed { get; set; } = new List<double>();

        public List<string> NumberExemptPaths { get; set; } = new List<string>();

        public int MaxNesting { get; set; }

        public List<string> MethodVerbs { get; set; } = new List<string>();

        public List<string> VerbExemptClasses { get; set; } = new List<string>();

        public List<string> VerbExemptMethods { get; set; } = new List<string>();

        public List<string> BoolPrefixes { get; set; } = new List<string>();

        public List<string> BoolMethodPrefixes { get; set; } = new List<string>();

        public List<string> Acronyms { get; set; } = new List<string>();

        public Dictionary<string, List<string>> BaseTypeSuffixes { get; set; } = new Dictionary<string, List<string>>();

        public int OneThingMaxBranches { get; set; }

        public int OneThingMaxParagraphs { get; set; }

        public static RuleSettings Load(string path)
        {
            JsonSerializerOptions options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            };
            RuleSettings settings = JsonSerializer.Deserialize<RuleSettings>(File.ReadAllText(path), options);
            foreach (KeyValuePair<string, string> rule in settings.Rules)
            {
                if (rule.Value != RuleOff && rule.Value != RuleFlag && rule.Value != RuleFail)
                {
                    throw new InvalidDataException($"{path}: rule '{rule.Key}' is '{rule.Value}', expected {RuleOff}, {RuleFlag} or {RuleFail}");
                }
            }

            return settings;
        }

        public bool IsOff(string rule)
        {
            return Rules.TryGetValue(rule, out string mode) && mode == RuleOff;
        }

        public FindingKind GetKind(string rule, FindingKind normalKind)
        {
            if (!Rules.TryGetValue(rule, out string mode))
            {
                return normalKind;
            }

            return mode == RuleFlag ? FindingKind.Flag : FindingKind.Failure;
        }

        public bool IsTestPath(string path)
        {
            return HasAnyPrefix(path, TestPaths);
        }

        public bool IsChecked(string path)
        {
            return HasAnyPrefix(path, Include) && !HasAnyPrefix(path, Exclude);
        }

        public static bool HasAnyPrefix(string path, List<string> prefixes)
        {
            foreach (string prefix in prefixes)
            {
                if (path.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
