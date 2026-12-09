using System;
using Mogul.Simulation.Lifts;

namespace Mogul.Simulation.Session
{
    /// <summary>Lift upgrades in the game (game-play-lift-upgrades design §1, §2): the fitted upgrades per lift and applying them.</summary>
    public sealed partial class GameSession
    {
        /// <summary>The upgrades fitted to each lift, and the names replaced lifts keep.</summary>
        [Mogul.Simulation.Saving.NotSaved("not saved yet: the lift-upgrades save format follows in game-play-lift-upgrades 7.1")]
        public LiftUpgrades LiftUpgrades { get; } = new LiftUpgrades();

        /// <summary>
        /// Raised with the lift id when a lift's carriers were spread again (Extra carriers fitted): views draw the new
        /// number of carriers.
        /// </summary>
        public event Action<int> LiftRebuilt;

        /// <summary>
        /// Fits an upgrade at once, without works or payment: for tests, scenarios and development tools. False when it
        /// does not fit the lift, is unknown or is fitted already.
        /// </summary>
        public bool DebugFitUpgrade(int liftId, string upgradeId)
        {
            var typeId = Lifts.TypeIdOf(liftId);
            if (typeId == null || !LiftUpgradeCatalogue.TryGet(upgradeId, out var upgrade)
                || !upgrade.FitsFamily(LiftFamilyOf.Get(typeId)) || !LiftUpgrades.Fit(liftId, upgradeId))
            {
                return false;
            }

            ApplyUpgrades(liftId);
            return true;
        }

        /// <summary>Applies lift <paramref name="liftId"/>'s fitted upgrades to the lift (design §2); raises <see cref="LiftRebuilt"/> when its carriers changed.</summary>
        internal void ApplyUpgrades(int liftId)
        {
            if (Lifts.ApplyModifiers(liftId, LiftUpgrades.ModifiersOf(liftId)))
            {
                LiftRebuilt?.Invoke(liftId);
            }
        }
    }
}
