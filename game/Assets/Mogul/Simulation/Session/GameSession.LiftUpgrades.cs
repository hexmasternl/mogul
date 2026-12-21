using System;
using Mogul.Simulation.Lifts;

namespace Mogul.Simulation.Session
{
    /// <summary>Lift upgrades in the game (game-play-lift-upgrades design §1, §2): the fitted upgrades per lift and applying them.</summary>
    public sealed partial class GameSession
    {
        /// <summary>The upgrades fitted to each lift, and the names replaced lifts keep.</summary>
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

        /// <summary>The section note while no upgrade can be bought on a broken-down or closed-for-safety lift.</summary>
        public const string RepairFirstText = "Repair the lift first";

        /// <summary>The section note, and the Replace button's reason, while a lift has works.</summary>
        public const string WorksInProgressText = "Works in progress";

        /// <summary>
        /// Why no upgrade can be bought on lift <paramref name="liftId"/> now (lift-upgrades "Buying an upgrade"):
        /// <see cref="WorksInProgressText"/> under works, <see cref="RepairFirstText"/> while broken down or closed for
        /// safety; null when upgrades can be bought.
        /// </summary>
        public string UpgradesBlockedReason(int liftId)
        {
            if (LiftWorks.HasWorks(liftId))
            {
                return WorksInProgressText;
            }

            var status = Maintenance.ConditionOf(liftId)?.Status;
            return status == Mogul.Simulation.Maintenance.LiftStatus.BrokenDown || status == Mogul.Simulation.Maintenance.LiftStatus.ClosedForSafety
                ? RepairFirstText
                : null;
        }

        /// <summary>
        /// The one state an upgrade row shows for lift <paramref name="liftId"/> (lift-upgrades "Upgrades section in
        /// the lift panel"), in this order: Fitted, Locked, Needs, Unavailable (the lift can't take upgrades now, see
        /// <see cref="UpgradesBlockedReason"/>), Not enough money, Buy.
        /// </summary>
        public LiftUpgradeOffer UpgradeOfferOf(int liftId, string upgradeId)
        {
            var upgrade = LiftUpgradeCatalogue.Get(upgradeId);
            if (LiftUpgrades.IsFitted(liftId, upgradeId))
            {
                return LiftUpgradeOffer.Fitted;
            }

            if (!Research.IsUnlocked(upgradeId))
            {
                return LiftUpgradeOffer.Locked;
            }

            if (upgrade.NeedsId != null && !LiftUpgrades.IsFitted(liftId, upgrade.NeedsId))
            {
                return LiftUpgradeOffer.Needs;
            }

            if (UpgradesBlockedReason(liftId) != null)
            {
                return LiftUpgradeOffer.Unavailable;
            }

            return SpendableTaler < UpgradePrice(liftId, upgradeId) ? LiftUpgradeOffer.NotEnoughMoney : LiftUpgradeOffer.Buy;
        }

        /// <summary>
        /// Buys an upgrade (lift-upgrades "Buying an upgrade"): charges its price at once as a lift build expense and
        /// starts its works. Refused (nothing changes) unless the row offers Buy; <paramref name="paid"/> tells the
        /// charge's outcome.
        /// </summary>
        public bool BuyUpgrade(int liftId, string upgradeId, out Mogul.Simulation.Economy.Affordability paid)
        {
            var known = Lifts.TypeIdOf(liftId) != null && LiftUpgradeCatalogue.TryGet(upgradeId, out _);
            var price = known ? UpgradePrice(liftId, upgradeId) : 0;
            paid = new Mogul.Simulation.Economy.Affordability(Mogul.Simulation.Economy.AffordabilityKind.Ok, price, BalanceTaler);
            if (!known || UpgradeOfferOf(liftId, upgradeId) != LiftUpgradeOffer.Buy)
            {
                return false;
            }

            paid = Ledger.Charge(new Mogul.Simulation.Economy.Quote(
                new[] { new Mogul.Simulation.Economy.QuotePart(Mogul.Simulation.Economy.QuotePartKind.Line, price) }, 0, 0),
                Mogul.Simulation.Economy.Finance.FinanceCategory.Construction, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Lift, liftId));
            if (!paid.IsOk)
            {
                return false;
            }

            if (!StartUpgradeWorks(liftId, upgradeId))
            {
                Ledger.Receive(price, Mogul.Simulation.Economy.Finance.FinanceCategory.Construction, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Lift, liftId));
                return false;
            }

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
