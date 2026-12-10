using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using UnityEngine.InputSystem;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// Keyboard shortcuts for the game speed, optional extras next to the HUD buttons (game-hud-time-controls design §4):
    /// Space toggles Pause and the last running speed, 1/2/3/4 (and the numpad's) pick Play, Fast, Faster and Fastest.
    /// They do nothing while a text field has focus. Read each frame from <see cref="Keyboard.current"/> like the other
    /// shortcuts in the game.
    /// </summary>
    public static class SpeedShortcuts
    {
        /// <summary>Applies this frame's key presses to <paramref name="speed"/>; true when one was handled.</summary>
        public static bool Tick(GameSpeedControl speed, Keyboard keyboard)
        {
            if (speed == null || keyboard == null || TextInputFocus.Active)
            {
                return false;
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                speed.TogglePause();
                return true;
            }

            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
            {
                speed.Select(GameSpeed.Play);
                return true;
            }

            if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
            {
                speed.Select(GameSpeed.Fast);
                return true;
            }

            if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
            {
                speed.Select(GameSpeed.Faster);
                return true;
            }

            if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame)
            {
                speed.Select(GameSpeed.Fastest);
                return true;
            }

            return false;
        }
    }
}
