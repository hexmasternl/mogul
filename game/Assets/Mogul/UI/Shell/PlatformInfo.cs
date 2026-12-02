using UnityEngine;

namespace Mogul.UI.Shell
{
    /// <summary>What the current platform supports. Tests inject a fake to cover mobile on desktop.</summary>
    public interface IPlatformInfo
    {
        /// <summary>False on platforms where apps do not quit themselves (Android, iOS).</summary>
        bool SupportsQuit { get; }

        /// <summary>False where the game always runs fullscreen (Android, iOS).</summary>
        bool SupportsDisplayMode { get; }

        void Quit();
    }

    public sealed class DefaultPlatformInfo : IPlatformInfo
    {
        private static bool IsMobile =>
            Application.platform is RuntimePlatform.Android or RuntimePlatform.IPhonePlayer;

        public bool SupportsQuit => !IsMobile;
        public bool SupportsDisplayMode => !IsMobile;

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }
    }
}
