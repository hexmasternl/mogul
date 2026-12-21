using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Finance;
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
        /// <summary>
        /// Every economic value of this game (balance-parameters spec): the shipped balance file unless the session was
        /// created with other values. Read when the session is created and used for its whole life.
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("A rule of the game (balance.json), the same in every game; not player state. A loaded game uses the current file.")]
        public BalanceParameters Balance { get; }

        /// <summary>The price list builds and running costs are priced from: the balance's, unless replaced.</summary>
        [Mogul.Simulation.Saving.NotSaved("A rule of the game (balance.json), the same in every game; not player state.")]
        public PriceList Prices { get; set; }

        /// <summary>The resort's money; the only code that changes the balance. Starts at the balance file's starting balance.</summary>
        public Ledger Ledger { get; }

        /// <summary>Totals per category and structure, daily closing balances and monthly results (game-play-finance-panel).</summary>
        public FinanceRecords Finance { get; }

        [Mogul.Simulation.Saving.NotSaved("Carries the price of the build just charged to RecordBuilt within the same build call.")]
        private long _pendingBuildCostTaler;

        [Mogul.Simulation.Saving.NotSaved("Carries the build value (price without clearing) just charged to RecordBuilt within the same build call.")]
        private long _pendingBuildValueTaler;

        /// <summary>The resort's money (Taler), read from and written to <see cref="Ledger"/>.</summary>
        public long BalanceTaler
        {
            get => Ledger.BalanceTaler;
            set => Ledger.Set(value);
        }

        /// <summary>What purchases may spend: the balance, or unlimited in a Sandbox game (<see cref="Ledger.SpendableTaler"/>).</summary>
        public long SpendableTaler => Ledger.SpendableTaler;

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
        /// What the resort costs per game hour right now: every running lift (drive on) and every standing building at
        /// its price-list running cost, plus the registered sources. Types without a price list entry cost nothing.
        /// Allocates nothing (after the first call).
        /// </summary>
        public double RunningCostPerHourTaler()
        {
            var rates = _rateScratch;
            CollectRunningCostRates(rates);
            double sum = 0;
            for (var i = 0; i < rates.Count; i++)
            {
                sum += rates[i].PerHourTaler;
            }

            return sum;
        }

        [Mogul.Simulation.Saving.NotSaved("Scratch list reused every step; refilled from the structures.")]
        private readonly List<RunningCostRate> _rateScratch = new List<RunningCostRate>();

        /// <summary>
        /// Fills <paramref name="into"/> (cleared first) with the running cost per game hour of every running lift,
        /// every standing building with its options, and the parking lots and registered sources (resort-wide entries
        /// with no structure), one entry per structure (game-play-finance-panel design §3). Allocates nothing once
        /// the list has grown.
        /// </summary>
        public void CollectRunningCostRates(List<RunningCostRate> into)
        {
            into.Clear();
            var prices = Prices;
            var tows = Lifts.TowLifts;
            for (var i = 0; i < tows.Count; i++)
            {
                if (tows[i].State.Running && !LiftWorks.HasWorks(tows[i].Id) && prices.TryGetLift(tows[i].Type.Id, out var p))
                {
                    AddLiftRate(into, tows[i].Id, p.RunningPerHourTaler * tows[i].Modifiers.RunningCostFactor);
                }
            }

            var chairs = Lifts.ChairLifts;
            for (var i = 0; i < chairs.Count; i++)
            {
                if (chairs[i].State.Running && !LiftWorks.HasWorks(chairs[i].Id) && prices.TryGetLift(chairs[i].Type.Id, out var p))
                {
                    AddLiftRate(into, chairs[i].Id, p.RunningPerHourTaler * chairs[i].Modifiers.RunningCostFactor);
                }
            }

            var detachables = Lifts.DetachableLifts;
            for (var i = 0; i < detachables.Count; i++)
            {
                if (detachables[i].State.Running && !LiftWorks.HasWorks(detachables[i].Id) && prices.TryGetLift(detachables[i].Type.Id, out var p))
                {
                    AddLiftRate(into, detachables[i].Id, p.RunningPerHourTaler * Mogul.Simulation.Lifts.Detachable.LiftSpeedFactors.RunningCost(detachables[i]) * detachables[i].Modifiers.RunningCostFactor);
                }
            }

            var gondolas = Lifts.GondolaLifts;
            for (var i = 0; i < gondolas.Count; i++)
            {
                if (gondolas[i].State.Running && !LiftWorks.HasWorks(gondolas[i].Id) && prices.TryGetLift(gondolas[i].Type.Id, out var p))
                {
                    AddLiftRate(into, gondolas[i].Id, p.RunningPerHourTaler * Mogul.Simulation.Lifts.Detachable.LiftSpeedFactors.RunningCost(gondolas[i]) * gondolas[i].Modifiers.RunningCostFactor);
                }
            }

            var cableCars = Lifts.CableCars;
            for (var i = 0; i < cableCars.Count; i++)
            {
                if (cableCars[i].State.Running && !LiftWorks.HasWorks(cableCars[i].Id) && prices.TryGetLift(cableCars[i].Type.Id, out var p))
                {
                    AddLiftRate(into, cableCars[i].Id, p.RunningPerHourTaler * Mogul.Simulation.Lifts.Detachable.LiftSpeedFactors.RunningCost(cableCars[i]) * cableCars[i].Modifiers.RunningCostFactor);
                }
            }

            var apartments = Apartments.All;
            for (var i = 0; i < apartments.Count; i++)
            {
                AddBuildingRate(into, Mogul.Simulation.Structures.StructureKind.Apartment, apartments[i].Id, apartments[i].DesignId, prices);
            }

            var hotels = Hotels.All;
            for (var i = 0; i < hotels.Count; i++)
            {
                AddBuildingRate(into, Mogul.Simulation.Structures.StructureKind.Hotel, hotels[i].Id, hotels[i].DesignId, prices,
                    Mogul.Simulation.Accommodation.Hotels.HotelPricing.Factor(hotels[i].Design, hotels[i].Rooms));
            }

            var retail = Retail.All;
            for (var i = 0; i < retail.Count; i++)
            {
                if (prices.TryGetBuilding(retail[i].DesignId, out var p))
                {
                    AddRate(into, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Retail, retail[i].Id), p.RunningPerHourTaler);
                }
            }

            var lodging = Lodging.All;
            for (var i = 0; i < lodging.Count; i++)
            {
                AddBuildingRate(into, Mogul.Simulation.Structures.StructureKind.Lodging, lodging[i].Id, lodging[i].DesignId, prices);
            }

            var amenities = Amenities.All;
            for (var i = 0; i < amenities.Count; i++)
            {
                AddBuildingRate(into, Mogul.Simulation.Structures.StructureKind.Amenity, amenities[i].Id, amenities[i].DesignId, prices);
            }

            AddRate(into, null, ParkingLots.RunningCostPerHourTaler(prices));
            AddRate(into, null, InfrastructureRunningCostPerHourTaler(prices)); // roads, stops and buses: snow clearing and drivers
            for (var i = 0; i < _runningCostSources.Count; i++)
            {
                AddRate(into, null, _runningCostSources[i].RunningCostPerHourTaler(prices));
            }
        }

        private static void AddRate(List<RunningCostRate> into, Mogul.Simulation.Structures.StructureRef? structure, double perHour)
        {
            if (perHour != 0)
            {
                into.Add(new RunningCostRate(structure, FinanceCategory.RunningCosts, perHour));
            }
        }

        private static void AddLiftRate(List<RunningCostRate> into, int liftId, double perHour) =>
            AddRate(into, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Lift, liftId), perHour);

        /// <summary>A building's price-list running cost plus its enabled accommodation options, as one entry.</summary>
        private void AddBuildingRate(List<RunningCostRate> into, Mogul.Simulation.Structures.StructureKind kind, int id, string designId, PriceList prices,
            double factor = 1.0)
        {
            var structure = new Mogul.Simulation.Structures.StructureRef(kind, id);
            double perHour = prices.TryGetBuilding(designId, out var p) ? p.RunningPerHourTaler * factor : 0; // a hotel scales by its rooms (design D4)
            perHour += AccommodationOptions.RunningCostPerHourTaler(structure);
            AddRate(into, structure, perHour);
        }

        /// <summary>The vertical rise of lift <paramref name="liftId"/> (any kind) in whole metres, 0 when unknown.</summary>
        public int LiftRiseMetres(int liftId)
        {
            float rise = 0f;
            var tow = Lifts.Find(liftId);
            if (tow != null)
            {
                rise = tow.Plan.Rise;
            }
            else if (Lifts.FindChairLift(liftId) is { } chair)
            {
                rise = chair.Path.TopGroundAltitude - chair.Path.BaseGroundAltitude;
            }
            else if (Lifts.FindDetachableLift(liftId) is { } detachable)
            {
                rise = detachable.Path.TopGroundAltitude - detachable.Path.BaseGroundAltitude;
            }
            else if (Lifts.FindGondolaLift(liftId) is { } gondola)
            {
                rise = gondola.Path.TopGroundAltitude - gondola.Path.BaseGroundAltitude;
            }
            else if (Lifts.FindCableCar(liftId) is { } cableCar)
            {
                rise = cableCar.Path.TopGroundAltitude - cableCar.Path.BaseGroundAltitude;
            }

            return (int)System.Math.Round(rise);
        }

        /// <summary>Accrues one step's running costs over the <paramref name="gameSeconds"/> of calendar time it covered.</summary>
        private void AccrueRunningCosts(long gameSeconds)
        {
            if (gameSeconds > 0)
            {
                CollectRunningCostRates(_rateScratch);
                RunningCosts.Accrue(gameSeconds, _rateScratch, Ledger);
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

            var charged = Ledger.Charge(fresh, FinanceCategory.Construction);
            _pendingBuildCostTaler = charged.IsOk ? fresh.TotalTaler : 0;
            _pendingBuildValueTaler = charged.IsOk ? fresh.TotalTaler - fresh.PartTaler(QuotePartKind.Clearing) : 0;
            return charged;
        }
    }
}
