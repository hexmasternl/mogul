using Mogul.Simulation.Visitors;
using UnityEngine;

namespace Mogul.Presentation.Session
{
    /// <summary>
    /// The designer copy of the visitor simulation numbers (game-play-visitor-spawning design §3), at
    /// <c>Content/Settings/VisitorSettings.asset</c>. <see cref="SimulationRunner"/> maps it onto the session's
    /// <see cref="VisitorTuning"/> at start-up; without it the code defaults apply.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Visitor settings", fileName = "VisitorSettings")]
    public sealed class VisitorSettingsAsset : ScriptableObject
    {
        public const string AssetPath = "Assets/Mogul/Content/Settings/VisitorSettings.asset";

        [Tooltip("Arrival shares, group sizes, stay lengths, arrival windows, day times, speeds and refusal numbers.")]
        public VisitorTuning Tuning = VisitorTuning.CreateDefault();

        /// <summary>A copy of the tuning for one session (editing the session never changes the asset).</summary>
        public VisitorTuning ToTuning() => (Tuning ?? VisitorTuning.CreateDefault()).Clone();
    }
}
