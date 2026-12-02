using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Mogul.Tests
{
    /// <summary>UI styles take colours only from token variables; literals live in mogul-tokens.uss alone.</summary>
    public sealed class UssColourLiteralTests
    {
        public const string TokenFile = "mogul-tokens.uss";

        private static readonly Regex Comment = new(@"/\*.*?\*/", RegexOptions.Singleline);
        private static readonly Regex Declaration = new(@"(?<prop>-?[a-zA-Z][\w-]*)\s*:\s*(?<value>[^;{}]+)");
        private static readonly Regex Hex = new(@"#[0-9a-fA-F]{3,8}\b");
        private static readonly Regex Rgb = new(@"\brgba?\s*\(", RegexOptions.IgnoreCase);

        private static readonly HashSet<string> NamedColours = new()
        {
            "black", "white", "red", "green", "blue", "yellow", "orange", "purple", "pink", "brown",
            "gray", "grey", "cyan", "magenta", "lime", "navy", "teal", "olive", "maroon", "silver",
            "gold", "aqua", "fuchsia", "transparent", "clear",
        };

        /// <summary>Returns every colour literal found in the declarations of a USS text.</summary>
        public static List<string> FindLiterals(string uss)
        {
            var found = new List<string>();
            var body = Comment.Replace(uss, string.Empty);

            // Only look inside rule blocks, so selectors such as #add-button are not mistaken for hex colours.
            foreach (Match block in Regex.Matches(body, @"\{(?<decls>[^{}]*)\}"))
            {
                foreach (Match decl in Declaration.Matches(block.Groups["decls"].Value))
                {
                    var prop = decl.Groups["prop"].Value;
                    var value = decl.Groups["value"].Value;
                    if (prop.StartsWith("-unity-font") || value.Contains("url("))
                    {
                        continue;
                    }

                    found.AddRange(Hex.Matches(value).Select(m => $"{prop}: {m.Value}"));
                    if (Rgb.IsMatch(value))
                    {
                        found.Add($"{prop}: {value.Trim()}");
                    }

                    var withoutVars = Regex.Replace(value, @"var\([^)]*\)", string.Empty);
                    found.AddRange(Regex.Matches(withoutVars, @"\b[a-zA-Z]+\b")
                        .Select(m => m.Value.ToLowerInvariant())
                        .Where(NamedColours.Contains)
                        .Select(w => $"{prop}: {w}"));
                }
            }

            return found;
        }

        [Test]
        public void GameStylesheetsUseOnlyTokenColours()
        {
            var problems = new List<string>();
            foreach (var path in Directory.GetFiles(ProjectPaths.MogulAssets, "*.uss", SearchOption.AllDirectories))
            {
                if (Path.GetFileName(path) == TokenFile)
                {
                    continue;
                }

                problems.AddRange(FindLiterals(File.ReadAllText(path))
                    .Select(l => $"{Path.GetRelativePath(ProjectPaths.Project, path)}: {l}"));
            }

            Assert.IsEmpty(problems, "Use token variables (var(--color-…)) instead of colour literals:\n" + string.Join("\n", problems));
        }

        [TestCase(".a { color: #fff; }")]
        [TestCase(".a { background-color: #13345C; }")]
        [TestCase(".a { border-color: rgb(1, 2, 3); }")]
        [TestCase(".a { color: rgba(0,0,0,.5); }")]
        [TestCase(".a { color: white; }")]
        [TestCase(".a { background-color: transparent; }")]
        public void DetectsLiterals(string uss) => Assert.IsNotEmpty(FindLiterals(uss));

        [TestCase("#add { color: var(--color-ink); }")]
        [TestCase(".a { -unity-font-definition: url(\"../Fonts/Barlow-Bold.asset\"); }")]
        [TestCase(".a { color: var(--color-gold); border-width: 3px; }")]
        [TestCase("/* color: #fff */ .a { margin: 0; }")]
        public void IgnoresNonLiterals(string uss) => Assert.IsEmpty(FindLiterals(uss));
    }
}
