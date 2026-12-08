using System;
using System.Collections.Generic;

namespace Mogul.UI.Build
{
    /// <summary>
    /// Fits a list of items on one overlay line of a build card (game-ui-build-cards design §3, build-cards "Too many
    /// facts"): the items joined with ", " as a sentence; when they don't fit, as many as fit followed by "+N more",
    /// N being the items left out.
    /// </summary>
    public static class FactLineFitter
    {
        /// <summary>Average width of one character of the overlay text (Barlow at 13 px, about 0.49 em), for estimates.</summary>
        public const float AverageCharWidth = 6.4f;

        /// <summary>A rough text width: characters × <see cref="AverageCharWidth"/>. The card refines it with the real text measure once laid out.</summary>
        public static float EstimateWidth(string text) => (text?.Length ?? 0) * AverageCharWidth;

        /// <summary>"Sauna, extra bathroom, breakfast": items joined with ", ", the first letter upper case.</summary>
        public static string Sentence(IReadOnlyList<string> items) => Sentence(items, items?.Count ?? 0);

        /// <summary>The "+N more" suffix.</summary>
        public static string More(int left) => $"+{left} more";

        /// <summary>
        /// The line for <paramref name="items"/> within <paramref name="width"/>, measured with <paramref name="measure"/>:
        /// every item when they fit, otherwise the first items that fit and "+N more".
        /// </summary>
        public static string Fit(IReadOnlyList<string> items, float width, Func<string, float> measure)
        {
            if (items == null || items.Count == 0)
            {
                return string.Empty;
            }

            measure ??= EstimateWidth;
            var all = Sentence(items);
            if (measure(all) <= width)
            {
                return all;
            }

            for (var shown = items.Count - 1; shown >= 1; shown--)
            {
                var text = Sentence(items, shown) + ", " + More(items.Count - shown);
                if (measure(text) <= width)
                {
                    return text;
                }
            }

            return More(items.Count);
        }

        private static string Sentence(IReadOnlyList<string> items, int count)
        {
            if (items == null || count <= 0)
            {
                return string.Empty;
            }

            var parts = new string[count];
            for (var i = 0; i < count; i++)
            {
                parts[i] = items[i];
            }

            var text = string.Join(", ", parts);
            return text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
        }
    }
}
