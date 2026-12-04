using Mogul.Simulation.Economy.ResortValue;
using UnityEngine;

namespace Mogul.Presentation.Session
{
    /// <summary>
    /// The designer copy of every resort value and reputation number (resort-value.md; game-resort-value design §8),
    /// at <c>Content/Settings/ResortValueSettings.asset</c>. <see cref="SimulationRunner"/> maps it onto the session's
    /// <see cref="ResortValueTuning"/> at start-up; without it the code defaults apply.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Resort value settings", fileName = "ResortValueSettings")]
    public sealed class ResortValueSettingsAsset : ScriptableObject
    {
        public const string AssetPath = "Assets/Mogul/Content/Settings/ResortValueSettings.asset";

        [Tooltip("Segments, weights, expectations, factor curves, value bands, reputation and contract numbers (resort-value.md).")]
        public ResortValueTuning Tuning = ResortValueTuning.CreateDefault();

        /// <summary>A copy of the tuning for one session (editing the session never changes the asset).</summary>
        public ResortValueTuning ToTuning() => (Tuning ?? ResortValueTuning.CreateDefault()).Clone();
    }
}
