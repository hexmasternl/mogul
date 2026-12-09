using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain.Editing;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Money in the game (game-play-economy design §3): the price list, quotes for previews and the ledger that every
    /// change of the balance goes through. Build commands charge their quote inside the build call, so no tool can
    /// build without paying.
    /// </summary>
    public sealed partial class GameSession
    {
        public const long StartingBalanceTaler = 2_000_000;

        /// <summary>The price list builds and running costs are priced from.</summary>
        [Mogul.Simulation.Saving.NotSaved("A rule of the game (DefaultPrices), the same in every game; not player state.")]
        public PriceList Prices { get; set; } = DefaultPrices.List;

        /// <summary>The resort's money; the only code that changes the balance.</summary>
        public Ledger Ledger { get; } = new Ledger(StartingBalanceTaler);

        /// <summary>The resort's money (Taler), read from and written to <see cref="Ledger"/>.</summary>
        public long BalanceTaler
        {
            get => Ledger.BalanceTaler;
            set => Ledger.Set(value);
        }

        /// <summary>Quotes from <see cref="Prices"/>.</summary>
        public CostCalculator Costs => new CostCalculator(Prices);

        /// <summary>The price of a tow line (stations, line, corridor trees).</summary>
        public Quote QuoteTowLine(TowLinePlan plan) => Costs.QuoteTowLine(plan);

        /// <summary>The price of an apartment (design and the trees under it).</summary>
        public Quote QuoteApartment(in ApartmentDesign design, in ApartmentPlacementResult placement) => Costs.QuoteApartment(design, placement);

        /// <summary>The price of a flatten (earthworks and the trees and rocks <see cref="CoverToClear"/> finds).</summary>
        public Quote QuoteFlatten(FlattenPlan plan)
        {
            var (trees, rocks) = CoverToClear(plan);
            return Costs.QuoteFlatten(plan, trees.Length, rocks.Length);
        }

        /// <summary>The lift pass prices the player set (lift-pass-pricing spec).</summary>
        public PassPrices PassPrices { get; } = new PassPrices();

        /// <summary>The hourly running-cost accrual (running-costs spec); booked from <see cref="Ledger"/> each game hour.</summary>
        public RunningCosts RunningCosts { get; } = new RunningCosts();

        [Mogul.Simulation.Saving.NotSaved("Registered by the systems that own them when the game is set up; their own state is saved by them.")]
        private readonly List<IRunningCostSource> _runningCostSources = new List<IRunningCostSource>();

        /// <summary>
        /// Registers something whose running cost the session should book besides its lifts and apartments (for
        /// example a later staff or maintenance system); asked every step.
        /// </summary>
        public void AddRunningCostSource(IRunningCostSource source) =>
            _runningCostSources.Add(source ?? throw new System.ArgumentNullException(nameof(source)));

        public bool RemoveRunningCostSource(IRunningCostSource source) => _runningCostSources.Remove(source);

        /// <summary>
        /// What the resort costs per game hour right now: every running lift (drive on) and every standing apartment
        /// at its price-list running cost, plus the registered sources. Types without a price list entry cost nothing.
        /// Allocates nothing.
        /// </summary>
        public double RunningCostPerHourTaler()
        {
            var prices = Prices;
            double sum = 0;
            var tows = Lifts.TowLifts;
            for (var i = 0; i < tows.Count; i++)
            {
                if (tows[i].State.Running && !LiftWorks.HasWorks(tows[i].Id) && prices.TryGetLift(tows[i].Type.Id, out var p))
                {
                    sum += p.RunningPerHourTaler * tows[i].Modifiers.RunningCostFactor;
                }
            }

            var chairs = Lifts.ChairLifts;
            for (var i = 0; i < chairs.Count; i++)
            {
                if (chairs[i].State.Running && !LiftWorks.HasWorks(chairs[i].Id) && prices.TryGetLift(chairs[i].Type.Id, out var p))
                {
                    sum += p.RunningPerHourTaler * chairs[i].Modifiers.RunningCostFactor;
                }
            }

            var detachables = Lifts.DetachableLifts;
            for (var i = 0; i < detachables.Count; i++)
            {
                if (detachables[i].State.Running && !LiftWorks.HasWorks(detachables[i].Id) && prices.TryGetLift(detachables[i].Type.Id, out var p))
                {
                    sum += p.RunningPerHourTaler * Mogul.Simulation.Lifts.Detachable.LiftSpeedFactors.RunningCost(detachables[i]) * detachables[i].Modifiers.RunningCostFactor;
                }
            }

            var gondolas = Lifts.GondolaLifts;
            for (var i = 0; i < gondolas.Count; i++)
            {
                if (gondolas[i].State.Running && !LiftWorks.HasWorks(gondolas[i].Id) && prices.TryGetLift(gondolas[i].Type.Id, out var p))
                {
                    sum += p.RunningPerHourTaler * Mogul.Simulation.Lifts.Detachable.LiftSpeedFactors.RunningCost(gondolas[i]) * gondolas[i].Modifiers.RunningCostFactor;
                }
            }

            var cableCars = Lifts.CableCars;
            for (var i = 0; i < cableCars.Count; i++)
            {
                if (cableCars[i].State.Running && !LiftWorks.HasWorks(cableCars[i].Id) && prices.TryGetLift(cableCars[i].Type.Id, out var p))
                {
                    sum += p.RunningPerHourTaler * Mogul.Simulation.Lifts.Detachable.LiftSpeedFactors.RunningCost(cableCars[i]) * cableCars[i].Modifiers.RunningCostFactor;
                }
            }

            var apartments = Apartments.All;
            for (var i = 0; i < apartments.Count; i++)
            {
                if (prices.TryGetBuilding(apartments[i].DesignId, out var p))
                {
                    sum += p.RunningPerHourTaler;
                }

                sum += AccommodationOptions.RunningCostPerHourTaler(
                    new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Apartment, apartments[i].Id));
            }

            var hotels = Hotels.All;
            for (var i = 0; i < hotels.Count; i++)
            {
                if (prices.TryGetBuilding(hotels[i].DesignId, out var p))
                {
                    sum += p.RunningPerHourTaler;
                }

                sum += AccommodationOptions.RunningCostPerHourTaler(
                    new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Hotel, hotels[i].Id));
            }

            sum += ParkingLots.RunningCostPerHourTaler(prices);
            sum += RetailRunningCostPerHourTaler(prices);
            sum += LodgingRunningCostPerHourTaler(prices);

            for (var i = 0; i < _runningCostSources.Count; i++)
            {
                sum += _runningCostSources[i].RunningCostPerHourTaler(prices);
            }

            return sum;
        }

        /// <summary>Accrues one step's running costs over the <paramref name="gameSeconds"/> of calendar time it covered.</summary>
        private void AccrueRunningCosts(long gameSeconds)
        {
            if (gameSeconds > 0)
            {
                RunningCosts.Accrue(gameSeconds, RunningCostPerHourTaler(), Ledger);
            }
        }

        /// <summary>Whether the balance pays for <paramref name="quote"/> now.</summary>
        public Affordability CanAfford(Quote quote) => Ledger.CanAfford(quote);

        /// <summary>
        /// Charges a build: <paramref name="fresh"/> is the price computed again from the session at build time and
        /// <paramref name="shown"/> the quote the tool showed (null: none shown). A shown quote that no longer matches
        /// refuses the build; otherwise the fresh price is charged when affordable.
        /// </summary>
        /// <param name="itemId">The catalogue id being built; refused as <see cref="AffordabilityKind.Locked"/> when its research is not invented (research-locks).</param>
        internal Affordability ChargeBuild(Quote fresh, Quote shown, string itemId = null)
        {
            if (itemId != null && !IsUnlocked(itemId))
            {
                return new Affordability(AffordabilityKind.Locked, fresh.TotalTaler, BalanceTaler);
            }

            if (shown != null && !shown.Equals(fresh))
            {
                return new Affordability(AffordabilityKind.PriceChanged, fresh.TotalTaler, BalanceTaler);
            }

            return Ledger.Charge(fresh);
        }
    }
}
