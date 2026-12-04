using Mogul.Simulation.Viewing;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>
    /// Tells the camera whether a screen point is over a HUD element that takes input (navigation design §8): a
    /// button, a field, a HUD pill or anything inside a <c>panel</c>. The HUD's full-screen containers do not count, so the map
    /// between the HUD elements stays the camera's.
    /// </summary>
    public sealed class HudPointerQuery : IPointerOverUi
    {
        /// <summary>Full-screen layers that catch taps while a popup or modal is open (dismiss layer, scrim).</summary>
        public const string BlockerClass = "hud-blocker";

        private readonly VisualElement _root;

        public HudPointerQuery(VisualElement root) => _root = root;

        public bool IsOverUi(float2 screenPosition)
        {
            var panel = _root?.panel;
            if (panel == null)
            {
                return false;
            }

            // Screen pixels have their origin at the bottom left; panels at the top left.
            var point = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
            return IsOverUiAt(point);
        }

        /// <summary>The same test for a point in panel coordinates.</summary>
        public bool IsOverUiAt(Vector2 panelPoint)
        {
            var panel = _root?.panel;
            if (panel == null)
            {
                return false;
            }

            for (var e = panel.Pick(panelPoint); e != null; e = e.parent)
            {
                if (e is Button || e is IBindable || e.ClassListContains("panel") || e.ClassListContains(Hud.HudController.PickableClass) || e.ClassListContains(BlockerClass))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
