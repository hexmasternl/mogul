using System;
using System.Collections.Generic;

namespace Mogul.UI.Hud
{
    /// <summary>The HUD's top popups; at most one is open at a time (game-hud-resort-menu design §8).</summary>
    public enum HudPopup
    {
        None,
        ResortMenu,
        NotificationDrawer,
        BuildRow,
        Weather,
    }

    /// <summary>
    /// Keeps one top popup open at a time: the Resort menu, the expanded notification drawer and the build row each
    /// register how to close themselves and report when they open, which closes the others.
    /// </summary>
    public sealed class HudPopups
    {
        private readonly Dictionary<HudPopup, Action> _closers = new();

        /// <summary>The popup open now, or <see cref="HudPopup.None"/>.</summary>
        public HudPopup Current { get; private set; }

        public void Register(HudPopup popup, Action close)
        {
            if (popup != HudPopup.None && close != null)
            {
                _closers[popup] = close;
            }
        }

        /// <summary>Call when <paramref name="popup"/> has opened: every other open popup closes.</summary>
        public void Opened(HudPopup popup)
        {
            var previous = Current;
            Current = popup;
            if (previous != HudPopup.None && previous != popup && _closers.TryGetValue(previous, out var close))
            {
                close();
            }

            Current = popup;
        }

        /// <summary>Call when <paramref name="popup"/> has closed.</summary>
        public void Closed(HudPopup popup)
        {
            if (Current == popup)
            {
                Current = HudPopup.None;
            }
        }
    }
}
