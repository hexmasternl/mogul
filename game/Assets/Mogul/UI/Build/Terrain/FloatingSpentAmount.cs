using Mogul.UI.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Build.Terrain
{
    /// <summary>
    /// The amount a build cost, floating up in red from a world point (slope-creator "Floating spent amount", design
    /// §7): "−Tl 35,000" rises 40 px and fades out over 2 seconds, then removes itself. It never takes input.
    /// </summary>
    public sealed class FloatingSpentAmount
    {
        public const float Duration = 2f;
        public const float RisePixels = 40f;
        public const string ClassName = "floating-spent";

        private readonly Vector3 _world;
        private float _elapsed;

        private FloatingSpentAmount(VisualElement layer, string text, Vector3 world)
        {
            _world = world;
            Label = new Label(text) { name = "floating-spent", pickingMode = PickingMode.Ignore };
            Label.AddToClassList(ClassName);
            layer?.Add(Label);
        }

        public Label Label { get; }

        /// <summary>Seconds since it appeared.</summary>
        public float Elapsed => _elapsed;

        public bool IsDone => _elapsed >= Duration;

        /// <summary>"−Tl 35,000".</summary>
        public static string Text(long taler) => "−" + HudFormat.Taler(taler);

        public static FloatingSpentAmount Show(VisualElement layer, long taler, Vector3 world) => new FloatingSpentAmount(layer, Text(taler), world);

        /// <summary>Moves it on by <paramref name="deltaSeconds"/>; false (and removed) once it is gone.</summary>
        public bool Tick(float deltaSeconds, Camera camera)
        {
            _elapsed += deltaSeconds;
            if (IsDone)
            {
                Label.RemoveFromHierarchy();
                return false;
            }

            var t = Mathf.Clamp01(_elapsed / Duration);
            Label.style.opacity = 1f - t;
            var panel = Label.panel;
            if (camera != null && panel != null)
            {
                var screen = camera.WorldToScreenPoint(_world);
                var visible = screen.z > 0f;
                Label.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (visible)
                {
                    var p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
                    Label.style.left = p.x - Label.resolvedStyle.width * 0.5f;
                    Label.style.top = p.y - RisePixels * t - Label.resolvedStyle.height;
                }
            }

            return true;
        }
    }
}
