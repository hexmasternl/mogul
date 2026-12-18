using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// Reserves the width of a label's widest expected text (game-ui-hud-stable-widths design §1, spec game-hud "HUD
    /// figures keep their width"), so a ticking figure never changes its pill's width. The template holds a <c>0</c> for
    /// every digit; before measuring, each <c>0</c> is replaced by the widest digit of the label's resolved font. The
    /// result (plus the label's horizontal padding and borders) becomes the label's <c>min-width</c>, measured again when
    /// the font size or the panel's pixel scale changes. A text wider than the template grows the slot once
    /// (<see cref="Grow"/>); it never shrinks back during the session.
    /// </summary>
    public sealed class ReservedWidth
    {
        private const string Digits = "0123456789";

        private float _fontSize = float.NaN;
        private float _pixelsPerPoint = float.NaN;
        private float _grown;
        private bool _enabled = true;

        public ReservedWidth(Label label, params string[] templates)
        {
            if (templates == null || templates.Length == 0)
            {
                throw new System.ArgumentException("A reservation needs at least one template.", nameof(templates));
            }

            Label = label;
            Templates = templates;
            label.RegisterCallback<GeometryChangedEvent>(_ => Measure());
            label.RegisterCallback<AttachToPanelEvent>(_ => Measure());
            Measure();
        }

        public Label Label { get; }

        /// <summary>The widest expected text, with <c>0</c> for every digit (the first of <see cref="Templates"/>).</summary>
        public string Template => Templates[0];

        /// <summary>The expected texts; the widest one is reserved.</summary>
        public string[] Templates { get; }

        /// <summary>The template's width at the current font size (0 until measured).</summary>
        public float TemplateWidth { get; private set; }

        /// <summary>The widest text shown so far beyond the template (0 if none).</summary>
        public float GrownWidth => _grown;

        /// <summary>The width reserved now: the template or, once outgrown, the widest text shown.</summary>
        public float Width => Mathf.Max(Minimum, Mathf.Max(TemplateWidth, _grown));

        /// <summary>
        /// A floor for the reservation: the inline <c>min-width</c> replaces the style sheet's, so a label whose style
        /// sheet sets a minimum of its own (the round Goals badge) passes it here.
        /// </summary>
        public float Minimum { get; set; }

        /// <summary>How often the template was measured (for tests).</summary>
        public int Measurements { get; private set; }

        /// <summary>
        /// Whether the reservation applies. Off, the label's inline <c>min-width</c> is cleared so its own rules apply
        /// (the notification pill's takeover); on again, the reservation comes back.
        /// </summary>
        public bool Enabled
        {
            get => _enabled;
            set
            {
                if (_enabled == value)
                {
                    return;
                }

                _enabled = value;
                if (value)
                {
                    Apply();
                }
                else
                {
                    Label.style.minWidth = StyleKeyword.Null;
                }
            }
        }

        /// <summary>Called after a text write: a text wider than the reservation grows the slot for the session.</summary>
        public void Grow()
        {
            // Suspended (a takeover title is shown), the text is not one the reservation is for.
            if (!_enabled || !CanMeasure())
            {
                return;
            }

            var width = TextWidth(Label.text);
            if (width > Width)
            {
                _grown = width;
                Apply();
            }
        }

        /// <summary>Measures the template again if the font size or pixel scale changed, and applies the result.</summary>
        public void Measure()
        {
            if (!CanMeasure())
            {
                return;
            }

            var fontSize = Label.resolvedStyle.fontSize;
            var ppp = Label.panel is IRuntimePanel ? Label.scaledPixelsPerPoint : 1f;
            if (!(fontSize > 0f))
            {
                return;
            }

            if (fontSize != _fontSize || ppp != _pixelsPerPoint)
            {
                var template = 0f;
                foreach (var t in Templates)
                {
                    template = Mathf.Max(template, TextWidth(WithWidestDigit(t)));
                }

                if (template <= 0f)
                {
                    return; // the font is not ready yet; the next geometry change measures again
                }

                if (_grown > 0f && _fontSize > 0f)
                {
                    _grown = Mathf.Ceil(_grown * fontSize / _fontSize);
                }

                _fontSize = fontSize;
                _pixelsPerPoint = ppp;
                TemplateWidth = template;
                Measurements++;
                Grow(); // a text shown before the label was laid out may already be wider
            }

            Apply();
        }

        /// <summary>The template with every <c>0</c> replaced by the widest digit of the label's font.</summary>
        public string WithWidestDigit(string template)
        {
            if (template.IndexOf('0') < 0)
            {
                return template;
            }

            var widest = '0';
            var widestWidth = -1f;
            foreach (var digit in Digits)
            {
                var w = Raw(digit.ToString());
                if (w > widestWidth)
                {
                    widestWidth = w;
                    widest = digit;
                }
            }

            return template.Replace('0', widest);
        }

        private bool CanMeasure() => Label.panel != null;

        private void Apply()
        {
            if (!_enabled)
            {
                return;
            }

            var width = Width;
            if (width <= 0f)
            {
                return;
            }

            // Only when it differs: setting min-width inside GeometryChangedEvent re-triggers it.
            var current = Label.style.minWidth;
            if (current.keyword == StyleKeyword.Undefined && Mathf.Approximately(current.value.value, width))
            {
                return;
            }

            Label.style.minWidth = width;
        }

        private float TextWidth(string text)
        {
            var raw = Raw(text);
            if (raw <= 0f)
            {
                return 0f;
            }

            var s = Label.resolvedStyle;
            var frame = Finite(s.paddingLeft) + Finite(s.paddingRight) + Finite(s.borderLeftWidth) + Finite(s.borderRightWidth);
            return Mathf.Ceil(raw + frame);
        }

        private float Raw(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0f;
            }

            var size = Label.MeasureTextSize(text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            return float.IsNaN(size.x) ? 0f : size.x;
        }

        private static float Finite(float value) => float.IsNaN(value) ? 0f : value;
    }
}
