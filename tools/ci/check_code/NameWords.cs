/*
╔═ NameWords.cs ════════════════════════════════════════════════════════════════════════
║  tools · check_code
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Driftward.Tools.CheckCode
{
    /*
    ┏━ NameWords ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  splits a name into its words
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetWords(string)                      →  List<string>
    ┃      GetFirst(string)                      →  string
    ┃      HasFirstWordIn(string, List<string>)  →  bool
    */
    public static class NameWords
    {
        private static readonly Regex Word = new Regex("[A-Z]+(?=[A-Z][a-z])|[A-Z]?[a-z0-9]+|[A-Z]+", RegexOptions.Compiled);

        public static List<string> GetWords(string name)
        {
            List<string> words = new List<string>();
            foreach (Match match in Word.Matches(name))
            {
                words.Add(match.Value);
            }

            return words;
        }

        public static string GetFirst(string name)
        {
            List<string> words = GetWords(name);
            return words.Count == 0 ? "" : words[0];
        }

        public static bool HasFirstWordIn(string name, List<string> allowedWords)
        {
            string first = GetFirst(name);
            foreach (string allowed in allowedWords)
            {
                if (string.Equals(first, allowed, System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
