using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// Shows and hides a HUD element with the <c>hud-fade</c> transition (design §5): opacity and a short slide,
    /// then <c>display: none</c> once hidden so it takes no space and picks nothing. <c>display</c> cannot be
    /// animated, so it is set when the transition ends, or after <see cref="HideMs"/> at the latest.
    /// </summary>
    public static class HudFade
    {
        public const string OutClass = "hud-fade--out";

        /// <summary>Longest a hide waits for its transition before display: none (ms; the transition is 200 ms).</summary>
        public const long HideMs = 260;

        public static bool IsVisible(VisualElement element) =>
            element.resolvedStyle.display != DisplayStyle.None && !element.ClassListContains(OutClass);

        public static void Show(VisualElement element)
        {
            if (element.style.display == DisplayStyle.Flex && !element.ClassListContains(OutClass))
            {
                return;
            }

            element.style.display = DisplayStyle.Flex;

            // Leave the "out" class one frame later, so the transition has a start value to run from.
            element.schedule.Execute(() =>
            {
                if (element.style.display == DisplayStyle.Flex)
                {
                    element.RemoveFromClassList(OutClass);
                }
            });
        }

        public static void Hide(VisualElement element)
        {
            if (element.style.display == DisplayStyle.None)
            {
                return;
            }

            element.AddToClassList(OutClass);
            element.schedule.Execute(() =>
            {
                if (element.ClassListContains(OutClass))
                {
                    element.style.display = DisplayStyle.None;
                }
            }).ExecuteLater(HideMs);
        }

        /// <summary>Hides at once, without the transition (initial state).</summary>
        public static void HideNow(VisualElement element)
        {
            element.AddToClassList(OutClass);
            element.style.display = DisplayStyle.None;
        }
    }
}
