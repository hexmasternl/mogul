using Mogul.Simulation.Progression;

namespace Mogul.Simulation.Session
{
    /// <summary>Which buildable features are available in this game (feature-availability; game-visitor-park-evaluation design §2).</summary>
    public sealed partial class GameSession
    {
        [Mogul.Simulation.Saving.NotSaved("Derived from the saved research (start set and inventions) and rebuilt on load; the research change that unlocks features outside research saves it.")]
        private FeatureAvailability _features;

        /// <summary>
        /// The available features: those the research start set or an invented project lets the player build, plus
        /// every feature research does not lock (slopes, lodging). It follows inventions and a loaded research state,
        /// and a change recomputes the resort value on the next step.
        /// </summary>
        public FeatureAvailability Features => _features ??= CreateFeatures();

        private FeatureAvailability CreateFeatures()
        {
            var features = new FeatureAvailability(FeatureResearch.StartingSet(Research));
            features.Changed += _ => ResortValue.MarkResortChanged();
            Research.Changed += () => FeatureResearch.Sync(features, Research);
            Research.InventedProject += _ => FeatureResearch.Sync(features, Research);
            return features;
        }
    }
}
