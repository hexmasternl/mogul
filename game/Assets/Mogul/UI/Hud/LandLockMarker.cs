using System;
using Mogul.Simulation.Session;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The lock marker on the map (game-play-area-unlocks design §8): a 44 px screen-space button at the point of the play
    /// area's edge nearest the offered area. Tapping it opens the Expansion panel. Hidden when nothing is on offer, when
    /// the point is off-screen or behind the camera.
    /// </summary>
    public sealed class LandLockMarker
    {
        public const float SizePx = 44f;

        private readonly Func<GameSession> _session;

        public LandLockMarker(VisualElement layer, Func<GameSession> session, Action open)
        {
            _session = session;
            Button = new Button(() => open?.Invoke()) { name = "land-lock-marker", text = "Land", tooltip = "Buy the next area" };
            Button.AddToClassList("mogul-button");
            Button.AddToClassList("land-lock-marker");
            Button.style.position = Position.Absolute;
            Button.style.width = SizePx;
            Button.style.height = SizePx;
            Button.style.minWidth = SizePx;
            Button.style.minHeight = SizePx;
            Button.style.paddingLeft = Button.style.paddingRight = 0;
            Button.style.fontSize = 11;
            Button.style.display = DisplayStyle.None;
            layer.Add(Button);
            Button.schedule.Execute(Refresh).Every(0);
        }

        public Button Button { get; }

        /// <summary>Why the marker is hidden or where it stands (for tests and diagnostics).</summary>
        public string State { get; private set; }

        public bool IsShown => Button.style.display == DisplayStyle.Flex;

        /// <summary>The map point the marker stands on, or null when nothing is on offer.</summary>
        public static float2? AnchorOf(GameSession session)
        {
            var area = session?.PlayArea;
            var offered = session?.Unlocks.OfferedAreaId;
            var definition = offered != null ? area.Definition.Get(offered) : null;
            if (definition == null)
            {
                return null;
            }

            var centre = float2.zero;
            foreach (var p in definition.Outline)
            {
                centre += p;
            }

            centre /= definition.Outline.Length;
            return area.ClosestPointInside(centre);
        }

        public void Refresh()
        {
            var session = _session();
            var anchor = AnchorOf(session);
            var camera = Camera.main != null ? Camera.main : UnityEngine.Object.FindAnyObjectByType<Camera>();
            var panel = Button.panel;
            if (anchor == null || camera == null || panel == null)
            {
                State = $"hidden: anchor {anchor}, camera {camera}, panel {panel}";
                Button.style.display = DisplayStyle.None;
                return;
            }

            var y = session.Field != null ? Mogul.Simulation.Terrain.MapAltitude.ToWorldY(session.Field.AltitudeAt(anchor.Value.x, anchor.Value.y)) : 0f;
            // Viewport space, mapped onto the panel's root: independent of the screen and render-texture sizes.
            var viewport = camera.WorldToViewportPoint(new Vector3(anchor.Value.x, y + 2f, anchor.Value.y));
            var root = panel.visualTree.layout;
            if (viewport.z <= 0f || viewport.x < 0f || viewport.y < 0f || viewport.x > 1f || viewport.y > 1f
                || float.IsNaN(root.width) || root.width <= 0f)
            {
                State = $"hidden: viewport {viewport}, root {root}, camera {camera.name}";
                Button.style.display = DisplayStyle.None;
                return;
            }

            var local = new Vector2(viewport.x * root.width, (1f - viewport.y) * root.height);
            var parent = Button.parent;
            if (parent != null)
            {
                local = parent.WorldToLocal(local);
            }

            Button.style.left = local.x - SizePx * 0.5f;
            Button.style.top = local.y - SizePx * 0.5f;
            Button.style.display = DisplayStyle.Flex;
            State = "shown at " + local;
        }
    }
}
