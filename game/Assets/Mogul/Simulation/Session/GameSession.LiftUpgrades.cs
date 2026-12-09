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

        /// <summary>
        /// The built lift's line price without trees (game-play-lift-upgrades design §5): its stations and its line from
        /// station centre to station centre, as when it was built. Zero for an unknown id or an unpriced type.
        /// </summary>
        public long LinePriceOf(int liftId)
        {
            var typeId = Lifts.TypeIdOf(liftId);
            if (typeId == null || !Costs.Prices.TryGetLift(typeId, out _))
            {
                return 0;
            }

            var tow = Lifts.Find(liftId);
            if (tow != null)
            {
                return Costs.Prices.LinePrice(typeId, 2, tow.Plan.Length);
            }

            var gondola = Lifts.FindGondolaLift(liftId);
            if (gondola != null)
            {
                return Costs.Prices.LinePrice(typeId, gondola.StationCount, Chord(gondola.Line.BaseGround, gondola.Line.TopGround));
            }

            var car = Lifts.FindCableCar(liftId);
            if (car != null)
            {
                return Costs.Prices.LinePrice(typeId, 2, Chord(car.Line.Base, car.Line.Top));
            }

            var line = (Mogul.Simulation.Lifts.Cable.CableLiftLine)Lifts.FindChairLift(liftId)?.Line ?? Lifts.FindDetachableLift(liftId).Line;
            return Costs.Prices.LinePrice(typeId, 2, Chord(line.BaseGround, line.TopGround));
        }

        /// <summary>The price of fitting <paramref name="upgradeId"/> to lift <paramref name="liftId"/>: its share of the lift's line price.</summary>
        public long UpgradePrice(int liftId, string upgradeId) =>
            Mogul.Simulation.Economy.PriceList.UpgradePrice(LiftUpgradeCatalogue.Get(upgradeId).PriceShare, LinePriceOf(liftId));

        /// <summary>The line between two station centres on the ground (m), as the line solvers measure it.</summary>
        private float Chord(Unity.Mathematics.float2 a, Unity.Mathematics.float2 b)
        {
            var horizontal = Unity.Mathematics.math.distance(a, b);
            var rise = TowTerrain.AltitudeAt(b.x, b.y) - TowTerrain.AltitudeAt(a.x, a.y);
            return Unity.Mathematics.math.sqrt(horizontal * horizontal + rise * rise);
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
