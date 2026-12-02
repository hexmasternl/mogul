using UnityEngine;

namespace Mogul.UI.Settings
{
    public interface IDisplayModeApplier
    {
        void Apply(DisplayMode mode);
    }

    /// <summary>Switches the player window between borderless fullscreen and a resizable window.</summary>
    public sealed class ScreenDisplayModeApplier : IDisplayModeApplier
    {
        private const float WindowedFraction = 0.75f;

        public void Apply(DisplayMode mode)
        {
            if (Application.isEditor)
            {
                return; // The editor's Game view has no display mode of its own.
            }

            var native = Screen.currentResolution;
            if (mode == DisplayMode.Fullscreen)
            {
                if (Screen.fullScreenMode != FullScreenMode.FullScreenWindow)
                {
                    Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
                }

                return;
            }

            if (Screen.fullScreenMode != FullScreenMode.Windowed)
            {
                var width = Mathf.RoundToInt(native.width * WindowedFraction);
                var height = Mathf.RoundToInt(native.height * WindowedFraction);
                Screen.SetResolution(width, height, FullScreenMode.Windowed);
            }
        }
    }

    /// <summary>Does nothing; used by tests and on platforms without a display mode.</summary>
    public sealed class NullDisplayModeApplier : IDisplayModeApplier
    {
        public void Apply(DisplayMode mode)
        {
        }
    }
}
