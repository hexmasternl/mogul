using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// A HUD figure that writes <see cref="Label.text"/> only when its value changes (game-player-hud design §3), so
    /// an unchanged poll costs no string, no layout and no repaint.
    /// </summary>
    public sealed class HudLabel
    {
        private long _shown;
        private bool _hasValue;

        public HudLabel(Label label, ReservedWidth reserved = null)
        {
            Label = label;
            Reserved = reserved;
        }

        /// <summary>A label reserving the width of <paramref name="templates"/> (game-ui-hud-stable-widths design §1).</summary>
        public static HudLabel Reserving(Label label, params string[] templates) => new(label, new ReservedWidth(label, templates));

        public Label Label { get; }

        /// <summary>The label's width reservation, if any; it grows once after a write wider than its template.</summary>
        public ReservedWidth Reserved { get; }

        /// <summary>How often the label's text was assigned (for tests).</summary>
        public int Writes { get; private set; }

        public string Text => Label.text;

        /// <summary>Shows <paramref name="key"/> formatted by <paramref name="format"/> unless it is already shown.</summary>
        public bool Show<T>(long key, T value, System.Func<T, string> format)
        {
            if (_hasValue && key == _shown)
            {
                return false;
            }

            _hasValue = true;
            _shown = key;
            Label.text = format(value);
            Writes++;
            Reserved?.Grow();
            return true;
        }
    }
}
