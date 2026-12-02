using System;
using System.Collections.Generic;
using Mogul.UI.Settings;
using UnityEngine.UIElements;

namespace Mogul.UI.Shell
{
    /// <summary>
    /// Applies the Day or Night theme by toggling the <c>theme-night</c> class on the root of every
    /// registered document. Token variables inherit, so every child restyles in the same frame.
    /// </summary>
    public sealed class ThemeService
    {
        public const string NightClass = "theme-night";

        private readonly List<VisualElement> _roots = new();

        public ThemeService(Theme initial)
        {
            Current = initial;
        }

        public event Action<Theme> Changed;

        public Theme Current { get; private set; }

        public void Register(VisualElement root)
        {
            if (root == null || _roots.Contains(root))
            {
                return;
            }

            _roots.Add(root);
            ApplyTo(root);
        }

        public void Unregister(VisualElement root) => _roots.Remove(root);

        public void Apply(Theme theme)
        {
            var changed = theme != Current;
            Current = theme;
            _roots.RemoveAll(r => r == null);
            foreach (var root in _roots)
            {
                ApplyTo(root);
            }

            if (changed)
            {
                Changed?.Invoke(theme);
            }
        }

        private void ApplyTo(VisualElement root) => root.EnableInClassList(NightClass, Current == Theme.Night);
    }
}
