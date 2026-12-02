using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Shell
{
    /// <summary>The screen safe area and the screen size it is measured in (pixels, origin bottom-left).</summary>
    public readonly struct SafeAreaInfo
    {
        public SafeAreaInfo(Rect safeArea, Vector2 screenSize)
        {
            SafeArea = safeArea;
            ScreenSize = screenSize;
        }

        public Rect SafeArea { get; }
        public Vector2 ScreenSize { get; }

        public static SafeAreaInfo FromScreen() =>
            new(Screen.safeArea, new Vector2(Screen.width, Screen.height));
    }

    /// <summary>
    /// Root layout element that pads itself so its children stay inside the platform's safe area.
    /// Re-checks periodically, because the safe area changes on rotation and window moves.
    /// </summary>
    [UxmlElement]
    public partial class SafeAreaContainer : VisualElement
    {
        public const string UssClassName = "safe-area";
        private const long RefreshIntervalMs = 250;

        public SafeAreaContainer()
        {
            AddToClassList(UssClassName);
            pickingMode = PickingMode.Ignore;
            style.flexGrow = 1;
            RegisterCallback<GeometryChangedEvent>(_ => Refresh());
            schedule.Execute(Refresh).Every(RefreshIntervalMs);
        }

        /// <summary>Where the safe area comes from; tests replace it with a smaller simulated area.</summary>
        public Func<SafeAreaInfo> Source { get; set; } = SafeAreaInfo.FromScreen;

        public void Refresh()
        {
            var parentElement = hierarchy.parent;
            if (parentElement == null || Source == null)
            {
                return;
            }

            var info = Source();
            var panelSize = parentElement.layout.size;
            if (info.ScreenSize.x <= 0 || info.ScreenSize.y <= 0 || float.IsNaN(panelSize.x) || panelSize.x <= 0)
            {
                return;
            }

            var sx = panelSize.x / info.ScreenSize.x;
            var sy = panelSize.y / info.ScreenSize.y;
            var area = info.SafeArea;

            SetPadding(
                left: area.xMin * sx,
                right: (info.ScreenSize.x - area.xMax) * sx,
                top: (info.ScreenSize.y - area.yMax) * sy,
                bottom: area.yMin * sy);
        }

        private void SetPadding(float left, float right, float top, float bottom)
        {
            static bool Same(StyleLength current, float value) =>
                current.keyword == StyleKeyword.Undefined && Mathf.Approximately(current.value.value, value);

            if (Same(style.paddingLeft, left) && Same(style.paddingRight, right) &&
                Same(style.paddingTop, top) && Same(style.paddingBottom, bottom))
            {
                return;
            }

            style.paddingLeft = Mathf.Max(0, left);
            style.paddingRight = Mathf.Max(0, right);
            style.paddingTop = Mathf.Max(0, top);
            style.paddingBottom = Mathf.Max(0, bottom);
        }
    }
}
