namespace Mogul.Tools
{
    /// <summary>
    /// Who owns the current pointer drag (tow-lift-build-tool "Moving a station preview"): a build tool claims a
    /// drag that starts on its active preview, and camera controls leave a claimed drag alone.
    /// </summary>
    public static class BuildPointer
    {
        /// <summary>True while a build tool is dragging a preview with the pointer.</summary>
        public static bool Claimed { get; set; }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Claimed = false;
    }
}
