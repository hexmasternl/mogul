using Mogul.Presentation.Viewing;

namespace Mogul.Tools
{
    /// <summary>
    /// Who owns the current pointer drag (tow-lift-build-tool "Moving a station preview"): a build tool claims a
    /// drag that starts on its active preview, and camera controls leave a claimed drag alone. The flag lives in
    /// <see cref="CameraInput.PointerClaimed"/>, so the game camera (which cannot see this assembly) reads it too.
    /// </summary>
    public static class BuildPointer
    {
        /// <summary>True while a build tool is dragging a preview with the pointer.</summary>
        public static bool Claimed
        {
            get => CameraInput.PointerClaimed;
            set => CameraInput.PointerClaimed = value;
        }

        /// <summary>True while a build tool rotates its preview with Q / E, so the camera does not rotate on them.</summary>
        public static bool RotateKeysClaimed
        {
            get => CameraInput.RotateKeysClaimed;
            set => CameraInput.RotateKeysClaimed = value;
        }

        /// <summary>True while a build tool uses the mouse wheel (the flatten mask's size), so the camera does not zoom on it.</summary>
        public static bool ScrollClaimed
        {
            get => CameraInput.ScrollClaimed;
            set => CameraInput.ScrollClaimed = value;
        }
    }
}
