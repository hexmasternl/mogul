using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Resort value panel (resort-value-panel spec), opened from the Resort menu: the value with its label and
    /// stars, the reputation with its label and trend, one row per factor (bar and number, or "Not available yet")
    /// that expands on tap with its explanation, and the top reasons. Anchored to the left screen edge between the
    /// top HUD row and the bottom bar, scrollable, and closed by its Close button, a tap outside it or Escape. While
    /// open it follows <see cref="IResortValueView.Changed"/>.
    /// </summary>
    public sealed class ResortValuePanel
    {
        public const string EntryId = "resort-value";
        public const string EntryLabel = "Resort value";
        public const string IconClass = "hud-icon--resort-value";
        public const string InstanceName = "resort-value-instance";
        public const string HiddenClass = "hud--hidden";
        public const string StarOnClass = "resort-value__star--on";
        public const string NotAvailableText = "Not available yet";

        /// <summary>Gap kept to the HUD elements around the panel (px).</summary>
        public const float Gap = 8f;

        public const float MaxWidth = 380f;

        private readonly Func<GameSession> _session;
        private readonly VisualElement _hud;
        private readonly Dictionary<ResortFactor, FactorRow> _rows = new Dictionary<ResortFactor, FactorRow>();
        private readonly VisualElement[] _stars = new VisualElement[5];
        private IResortValueView _view;

        /// <param name="root">The HUD document root.</param>
        /// <param name="session">The running game.</param>
        public ResortValuePanel(VisualElement root, Func<GameSession> session)
        {
            _hud = root;
            _session = session;
            Container = root.Q(InstanceName);
            Frame = Container.Q("resort-value-frame");
            Panel = Container.Q("resort-value-panel");
            CloseButton = Container.Q<Button>("resort-value-close");
            Body = Container.Q<ScrollView>("resort-value-body");
            Score = Container.Q<Label>("resort-value-score");
            ValueLabel = Container.Q<Label>("resort-value-label");
            ReputationLabel = Container.Q<Label>("resort-value-reputation");
            Reasons = Container.Q("resort-value-reasons");
            var stars = Container.Q("resort-value-stars");
            for (var i = 0; i < _stars.Length; i++)
            {
                _stars[i] = new VisualElement { name = "resort-value-star-" + (i + 1), pickingMode = PickingMode.Ignore };
                _stars[i].AddToClassList("resort-value__star");
                stars.Add(_stars[i]);
            }

            var factors = Container.Q("resort-value-factors");
            for (var f = 0; f < ResortFactors.Count; f++)
            {
                var row = new FactorRow((ResortFactor)f, this);
                _rows[(ResortFactor)f] = row;
                factors.Add(row.Button);
            }

            CloseButton.clicked += Close;
            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Panel.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Container.RegisterCallback<PointerDownEvent>(OnPointerDown); // a tap outside the frame closes
            Container.RegisterCallback<GeometryChangedEvent>(_ => Layout());
            Container.style.display = DisplayStyle.None;
        }

        public VisualElement Container { get; }

        public VisualElement Frame { get; }

        public VisualElement Panel { get; }

        public Button CloseButton { get; }

        public ScrollView Body { get; }

        public Label Score { get; }

        public Label ValueLabel { get; }

        public Label ReputationLabel { get; }

        public VisualElement Reasons { get; }

        public bool IsOpen { get; private set; }

        /// <summary>How many of the five stars are lit.</summary>
        public int StarsShown
        {
            get
            {
                var n = 0;
                foreach (var s in _stars)
                {
                    n += s.ClassListContains(StarOnClass) ? 1 : 0;
                }

                return n;
            }
        }

        /// <summary>Times the content was refreshed (for tests: live updates).</summary>
        public int Refreshes { get; private set; }

        public event Action Opened;

        public event Action Closed;

        /// <summary>A factor's row (the whole row is the button that expands it).</summary>
        public Button FactorButton(ResortFactor factor) => _rows[factor].Button;

        /// <summary>The number shown for a factor, or "Not available yet".</summary>
        public string FactorText(ResortFactor factor) => _rows[factor].Shown.text;

        public bool IsExpanded(ResortFactor factor) => _rows[factor].Expanded;

        public Label Explanation(ResortFactor factor) => _rows[factor].Explanation;

        /// <summary>The reason texts shown, in order.</summary>
        public IReadOnlyList<string> ReasonTexts
        {
            get
            {
                var texts = new List<string>();
                foreach (var child in Reasons.Children())
                {
                    if (child is Label label)
                    {
                        texts.Add(label.text);
                    }
                }

                return texts;
            }
        }

        public void Open()
        {
            var session = _session();
            if (IsOpen || session == null)
            {
                return;
            }

            IsOpen = true;
            _view = session.ResortValueView;
            _view.Changed += Refresh;
            foreach (var row in _rows.Values)
            {
                row.SetExpanded(false);
            }

            Refresh();
            Container.RemoveFromClassList(HiddenClass);
            Container.style.display = DisplayStyle.Flex;
            Body.scrollOffset = Vector2.zero;
            Layout();
            Panel.Focus();
            Opened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            if (_view != null)
            {
                _view.Changed -= Refresh;
                _view = null;
            }

            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        /// <summary>Shows the latest value, reputation, factors and reasons.</summary>
        public void Refresh()
        {
            if (_view == null)
            {
                return;
            }

            Refreshes++;
            var result = _view.Result;
            Score.text = Mathf.RoundToInt(result.Value).ToString(CultureInfo.InvariantCulture);
            ValueLabel.text = result.Label + " · " + result.Stars + (result.Stars == 1 ? " star" : " stars");
            for (var i = 0; i < _stars.Length; i++)
            {
                _stars[i].EnableInClassList(StarOnClass, i < result.Stars);
            }

            var reputation = _view.Reputation;
            ReputationLabel.text = string.Format(CultureInfo.InvariantCulture, "{0:0.0} · {1} · {2}", reputation.Value, reputation.Label, TrendText(reputation.Trend));
            foreach (var row in _rows.Values)
            {
                row.Show(result, _view);
            }

            Reasons.Clear();
            if (result.Reasons.Count == 0)
            {
                Reasons.Add(ReasonLabel("Nothing holds the resort back right now."));
            }

            foreach (var reason in result.Reasons)
            {
                Reasons.Add(ReasonLabel(reason.Text));
            }
        }

        public static string TrendText(ReputationTrend trend) => trend switch
        {
            ReputationTrend.Rising => "rising",
            ReputationTrend.Falling => "falling",
            _ => "steady",
        };

        /// <summary>
        /// Keeps the panel left-anchored below the top HUD row, above the bottom bar, the Main menu button and the
        /// debug toggles, and left of the camera controls, at any window shape and UI scale.
        /// </summary>
        public void Layout()
        {
            var area = Container.worldBound;
            if (float.IsNaN(area.width) || area.width <= 0f)
            {
                return;
            }

            var top = area.yMin + 24f;
            var bottom = area.yMax - 24f;
            var right = area.xMax - 24f;
            top = Mathf.Max(top, Bottom("hud-top-area"), Bottom("notification-line"));
            bottom = Mathf.Min(bottom, Top("build"), Top("main-menu"));
            var strip = _hud.Q("camera-controls-strip");
            if (strip != null && strip.resolvedStyle.display != DisplayStyle.None && strip.worldBound.width > 0f)
            {
                right = Mathf.Min(right, strip.worldBound.xMin - Gap);
            }

            var debug = _hud.Q("debug-stack");
            if (debug != null && debug.worldBound.width > 0f && debug.worldBound.yMin < bottom)
            {
                right = Mathf.Min(right, debug.worldBound.xMin - Gap); // the debug toggles sit bottom right
            }

            Frame.style.top = top - area.yMin;
            Frame.style.bottom = area.yMax - bottom;
            Frame.style.left = 24f;
            Frame.style.width = Mathf.Max(0f, Mathf.Min(MaxWidth, right - area.xMin - 24f));
        }

        private static Label ReasonLabel(string text)
        {
            var label = new Label("• " + text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("body");
            label.AddToClassList("resort-value__reason");
            return label;
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (IsOpen && evt.target == Container)
            {
                evt.StopPropagation();
                Close();
            }
        }

        private void OnCancel(NavigationCancelEvent evt)
        {
            evt.StopPropagation();
            Close();
        }

        private void OnKey(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape)
            {
                evt.StopPropagation();
                Close();
            }
        }

        private float Bottom(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.worldBound.height > 0f && !float.IsNaN(e.worldBound.yMax) ? e.worldBound.yMax + Gap : float.MinValue;
        }

        private float Top(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.worldBound.height > 0f && !float.IsNaN(e.worldBound.yMin) ? e.worldBound.yMin - Gap : float.MaxValue;
        }

        /// <summary>One factor: name, bar and number (or "Not available yet"), and the explanation shown when expanded.</summary>
        private sealed class FactorRow
        {
            private readonly ResortFactor _factor;
            private readonly VisualElement _bar;
            private readonly VisualElement _fill;
            private string _describe;

            public FactorRow(ResortFactor factor, ResortValuePanel panel)
            {
                _factor = factor;
                var id = "resort-value-factor-" + factor.ToString().ToLowerInvariant();
                Button = new Button(() => SetExpanded(!Expanded)) { name = id };
                Button.AddToClassList("resort-value__factor");
                var line = new VisualElement { pickingMode = PickingMode.Ignore };
                line.AddToClassList("resort-value__factor-line");
                var name = new Label(ResortFactors.DisplayName(factor)) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("body");
                name.AddToClassList("resort-value__factor-name");
                _bar = new VisualElement { pickingMode = PickingMode.Ignore };
                _bar.AddToClassList("resort-value__bar");
                _fill = new VisualElement { pickingMode = PickingMode.Ignore };
                _fill.AddToClassList("resort-value__bar-fill");
                _bar.Add(_fill);
                Shown = new Label { name = id + "-score", pickingMode = PickingMode.Ignore };
                Shown.AddToClassList("body");
                Explanation = new Label { name = id + "-explanation", pickingMode = PickingMode.Ignore };
                Explanation.AddToClassList("caption");
                Explanation.AddToClassList("resort-value__explanation");
                line.Add(name);
                line.Add(_bar);
                line.Add(Shown);
                Button.Add(line);
                Button.Add(Explanation);
                SetExpanded(false);
            }

            public Button Button { get; }

            public Label Shown { get; }

            public Label Explanation { get; }

            public bool Expanded { get; private set; }

            public void SetExpanded(bool expanded)
            {
                Expanded = expanded;
                Explanation.style.display = expanded ? DisplayStyle.Flex : DisplayStyle.None;
            }

            public void Show(ResortValueResult result, IResortValueView view)
            {
                var available = result.IsAvailable(_factor);
                _bar.style.display = available ? DisplayStyle.Flex : DisplayStyle.None;
                Shown.EnableInClassList("resort-value__factor-score", available);
                Shown.EnableInClassList("resort-value__factor-missing", !available);
                if (available)
                {
                    var score = result.Score(_factor);
                    Shown.text = Mathf.RoundToInt(score).ToString(CultureInfo.InvariantCulture);
                    _fill.style.width = Length.Percent(Mathf.Clamp(score, 0f, 100f));
                    _describe = view.Describe(_factor);
                }
                else
                {
                    Shown.text = NotAvailableText;
                    _describe = null;
                }

                Explanation.text = (_describe ?? NotAvailableExplanation(_factor)) + " " + Raise(_factor);
            }

            private static string NotAvailableExplanation(ResortFactor factor) => factor switch
            {
                ResortFactor.FoodAndDrink => "Restaurants and bars cannot be built yet, so this factor does not count towards the value.",
                ResortFactor.ValueForMoney => "Pass value depends on the pistes, which cannot be built yet, so this factor does not count.",
                _ => "Pistes cannot be built yet, so this factor does not count towards the value.",
            };

            private static string Raise(ResortFactor factor) => factor switch
            {
                ResortFactor.Terrain => "Beginners need green pistes, experts black ones.",
                ResortFactor.LiftService => "Premium and luxury guests expect more.",
                ResortFactor.Accommodation => "Luxurious apartments suit premium and luxury guests.",
                _ => string.Empty,
            };
        }
    }
}
