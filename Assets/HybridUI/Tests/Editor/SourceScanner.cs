using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace HybridUI.Tests
{
    // Reads HybridUI source files without comments so rules check code, not documentation.
    internal static class SourceScanner
    {
        private const RegexOptions Options = RegexOptions.Compiled | RegexOptions.Singleline;

        private static readonly Regex s_BlockComment = new Regex(@"/\*.*?\*/", Options);
        private static readonly Regex s_LineComment = new Regex(@"//[^\n]*", Options);

        public static string StripComments(string source)
        {
            string withoutBlocks = s_BlockComment.Replace(source, string.Empty);
            return s_LineComment.Replace(withoutBlocks, string.Empty);
        }

        public static IEnumerable<string> SourceFiles(string folder)
        {
            if (!Directory.Exists(folder))
            {
                yield break;
            }

            foreach (string path in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
            {
                yield return path.Replace('\\', '/');
            }
        }

        public static bool IsEditorPath(string relativePath)
        {
            return ("/" + relativePath + "/").Contains("/Editor/");
        }

        public static List<string> FindViolations(string source, IEnumerable<Regex> forbidden)
        {
            string code = StripComments(source);
            List<string> violations = new List<string>();
            foreach (Regex pattern in forbidden)
            {
                Match match = pattern.Match(code);
                if (match.Success)
                {
                    violations.Add(match.Value);
                }
            }

            return violations;
        }
    }
}
