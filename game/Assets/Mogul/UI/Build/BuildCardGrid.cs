using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Build
{
    /// <summary>
    /// Keyboard and controller navigation through a picker's build cards in grid order (build-cards "Mouse, touch and
    /// keyboard"): Left and Right move to the previous and next card in the order shown, Up and Down to the nearest card
    /// in the row above or below (rows as laid out by the wrapping card rows, sections included), Down from the last row
    /// to the picker's Cancel button and Up from Cancel back to the cards. The focused card is scrolled into view.
    /// </summary>
    public static class BuildCardGrid
    {
        /// <summary>How far apart (reference pixels) two cards' tops may be and still count as one row.</summary>
        private const float RowTolerance = 4f;

        /// <summary>
        /// Wires grid navigation on <paramref name="scope"/> (the picker root) for the cards <paramref name="cards"/>
        /// returns, in the order shown. <paramref name="cancel"/> and <paramref name="scroll"/> may be null.
        /// </summary>
        public static void Wire(VisualElement scope, Func<IReadOnlyList<VisualElement>> cards, VisualElement cancel, ScrollView scroll)
        {
            if (scope == null)
            {
                throw new ArgumentNullException(nameof(scope));
            }

            if (cards == null)
            {
                throw new ArgumentNullException(nameof(cards));
            }

            scope.RegisterCallback<NavigationMoveEvent>(evt =>
            {
                var next = Next(cards(), cancel, evt.target as VisualElement, evt.direction);
                if (next == null)
                {
                    return;
                }

                next.Focus();
                evt.StopPropagation();
                scope.focusController?.IgnoreEvent(evt); // keep the panel's own navigation from moving focus again
            });

            if (scroll != null)
            {
                scope.RegisterCallback<FocusInEvent>(evt =>
                {
                    if (evt.target is VisualElement focused && Contains(cards(), focused) && scroll.contentContainer.Contains(focused))
                    {
                        scroll.ScrollTo(focused);
                    }
                });
            }
        }

        /// <summary>
        /// The element focus moves to from <paramref name="focused"/> in <paramref name="direction"/>, or null to leave
        /// the move to the panel (focus is outside the cards, or there is nothing that way).
        /// </summary>
        public static VisualElement Next(IReadOnlyList<VisualElement> cards, VisualElement cancel, VisualElement focused,
            NavigationMoveEvent.Direction direction)
        {
            if (cards == null || cards.Count == 0 || focused == null)
            {
                return null;
            }

            if (focused == cancel)
            {
                return direction == NavigationMoveEvent.Direction.Up ? NearestIn(cards, LastRow(cards), Centre(cancel)) : null;
            }

            var index = IndexOf(cards, focused);
            if (index < 0)
            {
                return null;
            }

            switch (direction)
            {
                case NavigationMoveEvent.Direction.Left:
                    return index > 0 ? cards[index - 1] : null;
                case NavigationMoveEvent.Direction.Right:
                    return index < cards.Count - 1 ? cards[index + 1] : null;
                case NavigationMoveEvent.Direction.Up:
                {
                    var row = RowAbove(cards, focused);
                    return row.Count > 0 ? NearestIn(cards, row, Centre(focused)) : null;
                }
                case NavigationMoveEvent.Direction.Down:
                {
                    var row = RowBelow(cards, focused);
                    if (row.Count > 0)
                    {
                        return NearestIn(cards, row, Centre(focused));
                    }

                    return cancel != null && cancel.enabledInHierarchy ? cancel : null;
                }
                default:
                    return null;
            }
        }

        private static bool Contains(IReadOnlyList<VisualElement> cards, VisualElement element) => IndexOf(cards, element) >= 0;

        private static int IndexOf(IReadOnlyList<VisualElement> cards, VisualElement element)
        {
            for (var i = 0; i < cards.Count; i++)
            {
                if (cards[i] == element)
                {
                    return i;
                }
            }

            return -1;
        }

        private static float Top(VisualElement e) => e.worldBound.yMin;

        private static Vector2 Centre(VisualElement e) => e.worldBound.center;

        /// <summary>The cards of the nearest row above <paramref name="focused"/>.</summary>
        private static List<int> RowAbove(IReadOnlyList<VisualElement> cards, VisualElement focused)
        {
            var top = Top(focused);
            var best = float.NegativeInfinity;
            for (var i = 0; i < cards.Count; i++)
            {
                var t = Top(cards[i]);
                if (t < top - RowTolerance && t > best)
                {
                    best = t;
                }
            }

            return RowAt(cards, best);
        }

        /// <summary>The cards of the nearest row below <paramref name="focused"/>.</summary>
        private static List<int> RowBelow(IReadOnlyList<VisualElement> cards, VisualElement focused)
        {
            var top = Top(focused);
            var best = float.PositiveInfinity;
            for (var i = 0; i < cards.Count; i++)
            {
                var t = Top(cards[i]);
                if (t > top + RowTolerance && t < best)
                {
                    best = t;
                }
            }

            return RowAt(cards, best);
        }

        private static List<int> LastRow(IReadOnlyList<VisualElement> cards)
        {
            var best = float.NegativeInfinity;
            foreach (var card in cards)
            {
                best = Mathf.Max(best, Top(card));
            }

            return RowAt(cards, best);
        }

        private static List<int> RowAt(IReadOnlyList<VisualElement> cards, float top)
        {
            var row = new List<int>();
            if (float.IsInfinity(top) || float.IsNaN(top))
            {
                return row;
            }

            for (var i = 0; i < cards.Count; i++)
            {
                if (Mathf.Abs(Top(cards[i]) - top) <= RowTolerance)
                {
                    row.Add(i);
                }
            }

            return row;
        }

        private static VisualElement NearestIn(IReadOnlyList<VisualElement> cards, List<int> row, Vector2 from)
        {
            VisualElement nearest = null;
            var bestDistance = float.PositiveInfinity;
            foreach (var i in row)
            {
                var distance = Mathf.Abs(Centre(cards[i]).x - from.x);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    nearest = cards[i];
                }
            }

            return nearest;
        }
    }
}
