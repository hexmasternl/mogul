using Unity.Mathematics;

namespace Mogul.Simulation.Viewing
{
    /// <summary>
    /// What the on-screen camera controls and the camera read-out may do to the game camera (navigation design §9).
    /// The camera rig implements it and registers itself in <see cref="CameraControls.Current"/>, so the UI layer can
    /// drive it without referencing the presentation layer.
    /// </summary>
    public interface ICameraControls
    {
        /// <summary>The view on screen now (the pitch is the effective pitch).</summary>
        CameraView View { get; }

        /// <summary>The view the camera is easing towards.</summary>
        CameraView TargetView { get; }

        /// <summary>The focus point in world space (y = m above the valley floor).</summary>
        float3 FocusPosition { get; }

        /// <summary>The camera in world space (y = m above the valley floor).</summary>
        float3 CameraPosition { get; }

        /// <summary>0 at the maximum distance, 1 at the minimum.</summary>
        float ZoomLevel { get; }

        /// <summary>While on, the zoom and pitch limits and the play area do not apply; the clearance still does.</summary>
        bool IgnoreLimits { get; set; }

        /// <summary>Zooms about the screen centre by scroll notches (positive = closer; fractions allowed).</summary>
        void Zoom(float steps);

        /// <summary>Turns the heading (positive = clockwise seen from above).</summary>
        void Rotate(float degrees);

        /// <summary>Tilts the view (positive = steeper, looking more down).</summary>
        void Tilt(float degrees);

        /// <summary>Eases back to heading 0 (north) without moving the focus point.</summary>
        void ResetHeading();

        /// <summary>Jumps to a view; its pitch becomes the tilt offset on top of the zoom's base pitch.</summary>
        void SetView(CameraView view);

        /// <summary>Eases the focus to a map point (x, z), keeping heading, zoom and tilt (Show me on a notification).</summary>
        void FocusOn(float2 point);
    }

    /// <summary>The game camera's controls, or null outside a game.</summary>
    public static class CameraControls
    {
        public static ICameraControls Current { get; set; }
    }

    /// <summary>
    /// Whether a screen point (pixels, origin bottom-left) is over a HUD element that takes input (design §8), so
    /// camera input that starts there is ignored. The Game HUD implements it.
    /// </summary>
    public interface IPointerOverUi
    {
        bool IsOverUi(float2 screenPosition);
    }

    public static class PointerOverUi
    {
        public static IPointerOverUi Current { get; set; }

        public static bool Check(float2 screenPosition) => Current != null && Current.IsOverUi(screenPosition);
    }
}
