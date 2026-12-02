using System;
using System.Collections.Generic;
using Mogul.UI.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.MainMenu
{
    /// <summary>
    /// The layered alpine scene behind the main menu (spec main-menu-background). Fits every layer over the
    /// screen with <see cref="CoverFit"/>, moves it by its depth with <see cref="ParallaxMotion"/>, and
    /// cross-fades between the Day and Night stacks when the theme changes. Owned and ticked by the main-menu
    /// controller, so it stops with the scene. The layers never take pointer input or focus.
    /// </summary>
    public sealed class MainMenuBackground
    {
        public const float CrossFadeSeconds = 0.6f;

        private readonly List<Layer> _layers = new();
        private VisualElement _incoming;
        private VisualElement _outgoing;
        private float _fadeElapsed;

        public MainMenuBackground(VisualElement root, Theme theme, IMenuPointerSource pointer)
        {
            Root = root.Q("background") ?? throw new ArgumentException("No 'background' element in the menu", nameof(root));
            DayStack = Root.Q("bg-day");
            NightStack = Root.Q("bg-night");
            Pointer = pointer;

            foreach (var stack in new[] { DayStack, NightStack })
            {
                foreach (var child in stack.Children())
                {
                    _layers.Add(new Layer(child, DepthOf(child.name)));
                }
            }

            Root.pickingMode = PickingMode.Ignore;
            Root.focusable = false;
            Root.Query<VisualElement>().ForEach(e =>
            {
                e.pickingMode = PickingMode.Ignore;
                e.focusable = false;
            });

            Root.RegisterCallback<GeometryChangedEvent>(_ => Refit());
            ShowImmediately(theme);
        }

        public VisualElement Root { get; }
        public VisualElement DayStack { get; }
        public VisualElement NightStack { get; }
        public ParallaxMotion Motion { get; } = new();
        public CoverFit Fit { get; private set; }

        /// <summary>The theme whose stack is shown, or fading in.</summary>
        public Theme Theme { get; private set; }

        public bool IsCrossFading => _incoming != null;

        public IMenuPointerSource Pointer { get; set; }

        /// <summary>Seconds of real time; tests freeze it to separate pointer parallax from the drift.</summary>
        public Func<float> Clock { get; set; } = () => Time.unscaledTime;

        /// <summary>Whether to animate: not while the window is minimised or in the background.</summary>
        public Func<bool> IsActive { get; set; } = () => Application.isFocused || Application.isBatchMode;

        /// <summary>Layer elements with their depths, Day stack first.</summary>
        public IEnumerable<(VisualElement Element, float Depth)> Layers
        {
            get
            {
                foreach (var layer in _layers)
                {
                    yield return (layer.Element, layer.Depth);
                }
            }
        }

        public VisualElement StackFor(Theme theme) => theme == Theme.Night ? NightStack : DayStack;

        /// <summary>Cross-fades to the stack for <paramref name="theme"/>; the old stack stays opaque underneath.</summary>
        public void SetTheme(Theme theme)
        {
            if (theme == Theme)
            {
                return;
            }

            Theme = theme;
            _outgoing = StackFor(theme == Theme.Night ? Theme.Day : Theme.Night);
            _incoming = StackFor(theme);
            _outgoing.style.display = DisplayStyle.Flex;
            _outgoing.style.opacity = 1f;
            _incoming.style.display = DisplayStyle.Flex;
            _incoming.style.opacity = 0f;
            _incoming.BringToFront();
            _fadeElapsed = 0f;
        }

        /// <summary>Advances the cross-fade and the layer motion by <paramref name="deltaTime"/> seconds.</summary>
        public void Tick(float deltaTime)
        {
            if (_incoming != null)
            {
                _fadeElapsed += Mathf.Max(0f, deltaTime);
                var p = Mathf.Clamp01(_fadeElapsed / CrossFadeSeconds);
                _incoming.style.opacity = p * p * (3f - 2f * p);
                if (p >= 1f)
                {
                    _incoming.style.opacity = 1f;
                    _outgoing.style.display = DisplayStyle.None;
                    _incoming = null;
                    _outgoing = null;
                }
            }

            if (!IsActive())
            {
                return;
            }

            if (Pointer != null && Pointer.TryGetPointer(out var x, out var y))
            {
                Motion.SetPointerTarget(x, y);
            }
            else
            {
                Motion.ClearPointerTarget();
            }

            Motion.Advance(deltaTime);
            ApplyOffsets();
        }

        private void ShowImmediately(Theme theme)
        {
            Theme = theme;
            var shown = StackFor(theme);
            var hidden = StackFor(theme == Theme.Night ? Theme.Day : Theme.Night);
            shown.style.display = DisplayStyle.Flex;
            shown.style.opacity = 1f;
            shown.BringToFront();
            hidden.style.display = DisplayStyle.None;
            hidden.style.opacity = 0f;
        }

        private void Refit()
        {
            Fit = CoverFit.For(Root.layout.width, Root.layout.height);
            if (!Fit.IsValid)
            {
                return;
            }

            foreach (var layer in _layers)
            {
                var style = layer.Element.style;
                style.left = Fit.X;
                style.top = Fit.Y;
                style.width = Fit.Width;
                style.height = Fit.Height;
            }

            ApplyOffsets();
        }

        private void ApplyOffsets()
        {
            if (!Fit.IsValid)
            {
                return;
            }

            var foreground = Motion.Foreground(Clock(), Fit.ScreenWidth);
            foreach (var layer in _layers)
            {
                layer.Element.style.translate = new Translate(foreground.X * layer.Depth, foreground.Y * layer.Depth);
            }
        }

        private static float DepthOf(string layerName)
        {
            foreach (var layer in ParallaxMotion.Layers)
            {
                if (layer.Name == layerName)
                {
                    return layer.Depth;
                }
            }

            throw new ArgumentException($"Background layer '{layerName}' is not in ParallaxMotion.Layers");
        }

        private readonly struct Layer
        {
            public Layer(VisualElement element, float depth)
            {
                Element = element;
                Depth = depth;
            }

            public VisualElement Element { get; }
            public float Depth { get; }
        }
    }
}
