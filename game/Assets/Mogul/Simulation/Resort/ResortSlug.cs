using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Mogul.Simulation.Resort
{
    /// <summary>
    /// The resort slug (resort-identity spec, design §3): a short, file-safe key derived from the name and unique
    /// among the player's saved resorts. The save system uses it as the file name.
    /// </summary>
    public static class ResortSlug
    {
        public const int MaxLength = 40;

        /// <summary>A hyphen at or after this many characters is a good place to cut a long slug.</summary>
        private const int CutWindowStart = MaxLength - 20;

        public const string Fallback = "resort";

        private static readonly HashSet<string> Reserved = new HashSet<string>(StringComparer.Ordinal)
        {
            "con", "prn", "aux", "nul",
            "com1", "com2", "com3", "com4", "com5", "com6", "com7", "com8", "com9",
            "lpt1", "lpt2", "lpt3", "lpt4", "lpt5", "lpt6", "lpt7", "lpt8", "lpt9",
        };

        public static string From(string name)
        {
            var decomposed = (name ?? string.Empty).Normalize(NormalizationForm.FormD);
            var latin = new StringBuilder(decomposed.Length);
            foreach (var c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                latin.Append(Transliterate(c));
            }

            var lower = latin.ToString().ToLowerInvariant();
            var slug = new StringBuilder(lower.Length);
            var pendingHyphen = false;
            foreach (var c in lower)
            {
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                {
                    if (pendingHyphen && slug.Length > 0)
                    {
                        slug.Append('-');
                    }

                    pendingHyphen = false;
                    slug.Append(c);
                }
                else
                {
                    pendingHyphen = true;
                }
            }

            var result = Shorten(slug.ToString(), MaxLength);
            if (result.Length == 0)
            {
                return Fallback;
            }

            return Reserved.Contains(result) ? result + "-" + Fallback : result;
        }

        /// <summary>
        /// <paramref name="slug"/> if it is free or the resort's own; otherwise the first free <c>slug-2</c>,
        /// <c>slug-3</c>, …, with the base shortened so the whole stays within 40 characters. Case is ignored.
        /// </summary>
        public static string MakeUnique(string slug, IReadOnlyCollection<string> taken, string ownSlug)
        {
            if (string.IsNullOrEmpty(slug))
            {
                slug = Fallback;
            }

            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (taken != null)
            {
                foreach (var t in taken)
                {
                    if (t != null)
                    {
                        used.Add(t);
                    }
                }
            }

            bool Free(string candidate) =>
                !used.Contains(candidate) || string.Equals(candidate, ownSlug, StringComparison.OrdinalIgnoreCase);

            if (Free(slug))
            {
                return slug;
            }

            for (var n = 2; ; n++)
            {
                var suffix = "-" + n.ToString(CultureInfo.InvariantCulture);
                var candidate = Shorten(slug, MaxLength - suffix.Length) + suffix;
                if (Free(candidate))
                {
                    return candidate;
                }
            }
        }

        /// <summary>Cuts to <paramref name="max"/> characters at a hyphen in the last 20 before the limit, else hard.</summary>
        private static string Shorten(string slug, int max)
        {
            if (slug.Length <= max)
            {
                return slug.Trim('-');
            }

            var cut = slug.LastIndexOf('-', max);
            var result = cut >= Math.Max(1, max - (MaxLength - CutWindowStart)) ? slug.Substring(0, cut) : slug.Substring(0, max);
            return result.Trim('-');
        }

        private static string Transliterate(char c)
        {
            switch (c)
            {
                case 'ß': return "ss";
                case 'æ': return "ae";
                case 'Æ': return "AE";
                case 'ø': return "o";
                case 'Ø': return "O";
                case 'œ': return "oe";
                case 'Œ': return "OE";
                case 'ł': return "l";
                case 'Ł': return "L";
                case 'đ': return "d";
                case 'Đ': return "D";
                case 'þ': return "th";
                case 'Þ': return "TH";
                default: return c.ToString();
            }
        }
    }
}
