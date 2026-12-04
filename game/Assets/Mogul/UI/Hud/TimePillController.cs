using Mogul.Simulation.Time;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The time pill (game-hud-time-of-day design §7, time-pill spec): the game date and time as <c>Sun 1 Nov · 08:00</c>
    /// with a sun or moon icon. Read on the HUD poll; the text is written only when the minute changes and the icon
    /// only when the sun rises or sets. A read-out: nothing opens on a tap.
    /// </summary>
    public sealed class TimePillController
    {
        public const string SunClass = "hud-icon--sun";
        public const string MoonClass = "hud-icon--moon";

        /// <summary>The widest text the pill reserves room for, so the top bar never re-flows.</summary>
        public static readonly string WidestText = HudFormat.DateTime(System.DayOfWeek.Wednesday, 30, 9, 23, 59);

        private static readonly System.Func<IGameClockView, string> Format =
            c => HudFormat.DateTime(c.Weekday, c.Day, c.Month, c.Hour, c.Minute);

        private bool _hasIcon;

        public TimePillController(VisualElement pill)
        {
            Root = pill;
            Text = new HudLabel(pill.Q<Label>("time-text"));
            Icon = pill.Q("time-icon");
            Text.Label.RegisterCallback<GeometryChangedEvent>(_ => ReserveWidth());
        }

        public VisualElement Root { get; }

        public HudLabel Text { get; }

        public VisualElement Icon { get; }

        /// <summary>Whether the pill shows the sun (true) or the moon.</summary>
        public bool ShowsSun { get; private set; } = true;

        public void Show(IGameClockView clock)
        {
            if (clock == null)
            {
                return;
            }

            var local = clock.LocalDateTime;
            Text.Show(local.Ticks / System.TimeSpan.TicksPerMinute, clock, Format);

            var sunUp = clock.IsSunUp;
            if (_hasIcon && sunUp == ShowsSun)
            {
                return;
            }

            _hasIcon = true;
            ShowsSun = sunUp;
            Icon.EnableInClassList(SunClass, sunUp);
            Icon.EnableInClassList(MoonClass, !sunUp);
        }

        private void ReserveWidth()
        {
            var label = Text.Label;
            var size = label.MeasureTextSize(WidestText, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            if (float.IsNaN(size.x) || size.x <= 0f)
            {
                return;
            }

            var width = UnityEngine.Mathf.Ceil(size.x);
            if (!UnityEngine.Mathf.Approximately(label.resolvedStyle.minWidth.value, width))
            {
                label.style.minWidth = width;
            }
        }
    }
}
