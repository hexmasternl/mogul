using Mogul.Simulation.Visitors.Reviews;
using UnityEngine;

namespace Mogul.Presentation.Session
{
    /// <summary>
    /// The designer copy of the guest review sentences (game-play-guest-reviews design §3), at
    /// <c>Content/Resources/ReviewTemplates.asset</c>. <see cref="SimulationRunner"/> loads it and hands it to the
    /// session's visitor simulation; without it the code defaults apply. Sentences can be added without code changes.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Review templates", fileName = "ReviewTemplates")]
    public sealed class ReviewTemplatesAsset : ScriptableObject
    {
        public const string ResourcePath = "ReviewTemplates";
        public const string AssetPath = "Assets/Mogul/Content/Resources/ReviewTemplates.asset";

        [Tooltip("Per topic and polarity: sentences naming a place ({place}) and without; neutral sentences per star band. {count} and {days} are filled in.")]
        public ReviewTemplates Templates = ReviewTemplates.CreateDefault();

        /// <summary>The asset's templates, or the code defaults when it is missing.</summary>
        public static ReviewTemplates Load()
        {
            var asset = Resources.Load<ReviewTemplatesAsset>(ResourcePath);
            return asset != null && asset.Templates != null ? asset.Templates : ReviewTemplates.CreateDefault();
        }
    }
}
