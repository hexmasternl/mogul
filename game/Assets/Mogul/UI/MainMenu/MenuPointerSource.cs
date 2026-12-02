using UnityEngine;
using UnityEngine.InputSystem;

namespace Mogul.UI.MainMenu
{
    /// <summary>Where the mouse is over the menu, for pointer parallax. Tests replace it with a fake.</summary>
    public interface IMenuPointerSource
    {
        /// <summary>
        /// The mouse position normalised to [-1, 1] on each axis (x: left → right, y: top → bottom),
        /// or false when there is no mouse to follow: touch was used last, the window has no focus,
        /// or the pointer is outside the window.
        /// </summary>
        bool TryGetPointer(out float x, out float y);
    }

    /// <summary>The rules for following the mouse, kept free of device APIs so they can be unit-tested.</summary>
    public static class MousePointerRules
    {
        /// <param name="mouseIsCurrentPointer">The mouse was the last pointer used (not a touchscreen or pen).</param>
        /// <param name="focused">The game window has focus.</param>
        /// <param name="x">Pointer x in screen pixels, origin bottom-left.</param>
        /// <param name="y">Pointer y in screen pixels, origin bottom-left.</param>
        public static bool TryNormalise(bool mouseIsCurrentPointer, bool focused, float x, float y,
            float screenWidth, float screenHeight, out float nx, out float ny)
        {
            nx = 0f;
            ny = 0f;
            if (!mouseIsCurrentPointer || !focused || !(screenWidth > 0f) || !(screenHeight > 0f))
            {
                return false;
            }

            if (x < 0f || y < 0f || x > screenWidth || y > screenHeight)
            {
                return false; // outside the window
            }

            nx = x / screenWidth * 2f - 1f;
            ny = 1f - y / screenHeight * 2f;
            return true;
        }
    }

    /// <summary>Follows the Input System mouse; touch input never produces a position.</summary>
    public sealed class InputSystemMousePointer : IMenuPointerSource
    {
        public bool TryGetPointer(out float x, out float y)
        {
            var mouse = Mouse.current;
            if (mouse == null)
            {
                x = 0f;
                y = 0f;
                return false;
            }

            // Pointer.current is the pointer used last: tapping the screen makes it the touchscreen.
            var position = mouse.position.ReadValue();
            return MousePointerRules.TryNormalise(Pointer.current == mouse, Application.isFocused,
                position.x, position.y, Screen.width, Screen.height, out x, out y);
        }
    }
}
