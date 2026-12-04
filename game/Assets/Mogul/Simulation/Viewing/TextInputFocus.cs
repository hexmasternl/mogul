namespace Mogul.Simulation.Viewing
{
    /// <summary>
    /// Whether a UI text field has keyboard focus (game-hud-resort-menu design §10). The UI sets it; camera and other
    /// game keyboard shortcuts ignore keys while it is true, so typing a name never moves the camera.
    /// </summary>
    public static class TextInputFocus
    {
        public static bool Active { get; set; }
    }
}
