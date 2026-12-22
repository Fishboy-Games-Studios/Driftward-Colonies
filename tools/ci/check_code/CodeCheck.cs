/*
╔═ CodeCheck.cs ════════════════════════════════════════════════════════════════════════
║  tools · check_code
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Driftward.Tools.CheckCode.Rules;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Driftward.Tools.CheckCode
{
    /*
    ┏━ CodeCheck ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  runs every rule over the changed files
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Run(string, RuleSettings, ChangedLines)  →  List<Finding>
    */
    public static class CodeCheck
    {
        private const string SourcePattern = "*.cs";

        /*
        ┌─ CodeCheck ─────────────────────────────────────
        │  checks every changed C# file and returns what it found
        ├─ in ────────────────────────────────────────────
        │      root       string         repo root
        │      settings   RuleSettings   from code_rules.jsonc
        │      changed    ChangedLines   which lines count
        ├─ out ───────────────────────────────────────────
        │      List<Finding>             sorted by file and line
        */
        public static List<Finding> Run(string root, RuleSettings settings, ChangedLines changed)
        {
            List<SourceFile> files = ReadFiles(root, settings);
            Dictionary<string, HashSet<string>> namesByFile = new Dictionary<string, HashSet<string>>();
            HashSet<string> eventNames = new HashSet<string>();
            foreach (SourceFile file in files)
            {
                namesByFile[file.Path] = FileRules.GetNames(file.Root);
                foreach (EventFieldDeclarationSyntax eventField in file.Root.DescendantNodes().OfType<EventFieldDeclarationSyntax>())
                {
                    eventNames.UnionWith(eventField.Declaration.Variables.Select(variable => variable.Identifier.Text));
                }
            }

            List<Finding> kept = new List<Finding>();
            foreach (SourceFile file in files.Where(file => changed.HasChanges(file.Path)))
            {
                List<Finding> findings = new List<Finding>();
                LayoutRules.Run(file, settings, findings);
                NumberRules.Run(file, settings, findings);
                NamingRules.Run(file, settings, eventNames, findings);
                FileRules.Run(file, settings, namesByFile, findings);
                CommentBoxRules.Run(file, findings);
                OneThingFlags.Run(file, settings, findings);
                Overrides.Apply(file, findings);
                foreach (Finding finding in findings)
                {
                    if (settings.IsOff(finding.Rule) || !changed.HasChanges(file.Path, finding.ScopeStart, finding.ScopeEnd))
                    {
                        continue;
                    }

                    finding.Kind = settings.GetKind(finding.Rule, finding.Kind);
                    kept.Add(finding);
                }
            }

            return kept.OrderBy(finding => finding.File, StringComparer.Ordinal).ThenBy(finding => finding.Line).ToList();
        }

        private static List<SourceFile> ReadFiles(string root, RuleSettings settings)
        {
            List<SourceFile> files = new List<SourceFile>();
            foreach (string include in settings.Include)
            {
                string folder = Path.Combine(root, include);
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                foreach (string fullPath in Directory.EnumerateFiles(folder, SourcePattern, SearchOption.AllDirectories))
                {
                    string path = Path.GetRelativePath(root, fullPath).Replace('\\', '/');
                    if (settings.IsChecked(path))
                    {
                        files.Add(SourceFile.Read(root, path, settings));
                    }
                }
            }

            return files;
        }
    }
}
