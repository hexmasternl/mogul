using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Economy
{
    /// <summary>The start section (game-economy-balance-parameters design §1): the money a new game starts with.</summary>
    public sealed class BalanceStart
    {
        public BalanceStart(long balanceTaler) => BalanceTaler = balanceTaler;

        /// <summary>The balance of a new game before anything is built.</summary>
        public long BalanceTaler { get; }
    }

    /// <summary>One price rounding step: amounts from <see cref="FromTaler"/> up round to a multiple of <see cref="StepTaler"/>.</summary>
    public readonly struct RoundingStep
    {
        public RoundingStep(long fromTaler, long stepTaler)
        {
            FromTaler = fromTaler;
            StepTaler = stepTaler;
        }

        public long FromTaler { get; }

        public long StepTaler { get; }

        public override string ToString() => $"from {FromTaler}: {StepTaler}";
    }

    /// <summary>The clearing, earthworks and slope unit prices (build-costs "One price list for everything buildable").</summary>
    public sealed class TerrainPrices
    {
        public TerrainPrices(long perTreeTaler, long perRockTaler, long perCubicMetreTaler, long perSquareMetreTaler, long perSlopeMetreTaler)
        {
            PerTreeTaler = perTreeTaler;
            PerRockTaler = perRockTaler;
            PerCubicMetreTaler = perCubicMetreTaler;
            PerSquareMetreTaler = perSquareMetreTaler;
            PerSlopeMetreTaler = perSlopeMetreTaler;
        }

        public long PerTreeTaler { get; }

        public long PerRockTaler { get; }

        public long PerCubicMetreTaler { get; }

        public long PerSquareMetreTaler { get; }

        public long PerSlopeMetreTaler { get; }
    }

    /// <summary>One accommodation option's purchase price and running cost per game day.</summary>
    public readonly struct OptionBalance
    {
        public OptionBalance(long buildTaler, long runningPerDayTaler)
        {
            BuildTaler = buildTaler;
            RunningPerDayTaler = runningPerDayTaler;
        }

        public long BuildTaler { get; }

        public long RunningPerDayTaler { get; }
    }

    /// <summary>The research money (research-budget spec): the monthly preset amounts and the Taler per research point.</summary>
    public sealed class ResearchMoney
    {
        public ResearchMoney(long noneTaler, long lowTaler, long mediumTaler, long highTaler, double talerPerPoint)
        {
            NoneTaler = noneTaler;
            LowTaler = lowTaler;
            MediumTaler = mediumTaler;
            HighTaler = highTaler;
            TalerPerPoint = talerPerPoint;
        }

        public long NoneTaler { get; }

        public long LowTaler { get; }

        public long MediumTaler { get; }

        public long HighTaler { get; }

        public double TalerPerPoint { get; }
    }

    /// <summary>Staff wages per game day.</summary>
    public sealed class StaffMoney
    {
        public StaffMoney(long mechanicWagePerDayTaler, long instructorWagePerDayTaler, long winchGroomerConversionTaler)
        {
            MechanicWagePerDayTaler = mechanicWagePerDayTaler;
            InstructorWagePerDayTaler = instructorWagePerDayTaler;
            WinchGroomerConversionTaler = winchGroomerConversionTaler;
        }

        public long MechanicWagePerDayTaler { get; }

        /// <summary>Ski instructor wage per instructor per season day.</summary>
        public long InstructorWagePerDayTaler { get; }

        /// <summary>One-off price of converting a standard groomer to a winch groomer (slope-grooming).</summary>
        public long WinchGroomerConversionTaler { get; }
    }

    /// <summary>The money numbers of visitors: price tolerance, the rental price they expect and shop sales.</summary>
    public sealed class VisitorMoney
    {
        public VisitorMoney(float toleranceMin, float toleranceMax, int rentalExpectedTaler, float shopSaleChance, int shopSaleMinTaler,
            int shopSaleMaxTaler, float shopMargin, int lockerExpectedTaler, int kidsGroupLessonValueTaler, int adultGroupLessonValueTaler,
            int privateLessonValueTaler, float priceReputationWeight, float[] dayGroupSizeWeights = null)
        {
            LockerExpectedTaler = lockerExpectedTaler;
            KidsGroupLessonValueTaler = kidsGroupLessonValueTaler;
            AdultGroupLessonValueTaler = adultGroupLessonValueTaler;
            PrivateLessonValueTaler = privateLessonValueTaler;
            DayGroupSizeWeights = dayGroupSizeWeights;
            PriceReputationWeight = priceReputationWeight;
            ToleranceMin = toleranceMin;
            ToleranceMax = toleranceMax;
            RentalExpectedTaler = rentalExpectedTaler;
            ShopSaleChance = shopSaleChance;
            ShopSaleMinTaler = shopSaleMinTaler;
            ShopSaleMaxTaler = shopSaleMaxTaler;
            ShopMargin = shopMargin;
        }

        /// <summary>Range of a group's price tolerance.</summary>
        public float ToleranceMin { get; }

        public float ToleranceMax { get; }

        /// <summary>What a visitor expects to pay for rental per ski day before tolerance.</summary>
        public int RentalExpectedTaler { get; }

        /// <summary>Chance a shop visit ends in a sale, and the sale's range (Tl).</summary>
        public float ShopSaleChance { get; }

        public int ShopSaleMinTaler { get; }

        public int ShopSaleMaxTaler { get; }

        /// <summary>Share of a sale booked as income.</summary>
        public float ShopMargin { get; }

        /// <summary>What a visitor expects to pay for a locker per day, before tolerance.</summary>
        public int LockerExpectedTaler { get; }

        /// <summary>What a lesson is worth before tolerance (Tl per lesson day), per type.</summary>
        public int KidsGroupLessonValueTaler { get; }

        public int AdultGroupLessonValueTaler { get; }

        public int PrivateLessonValueTaler { get; }

        /// <summary>
        /// How strongly reputation moves what a stay guest will pay (0 = not at all, 1 = the full reputation factor ratio;
        /// game-economy-accommodation-income design D2).
        /// </summary>
        public float PriceReputationWeight { get; }

        /// <summary>Weights of day visitor group sizes 1 to 8 (game-play-main-road-cars design D5); null keeps the visitor tuning's.</summary>
        public float[] DayGroupSizeWeights { get; }

        /// <summary>The lesson value of <paramref name="type"/> before tolerance.</summary>
        public int LessonValueTaler(Mogul.Simulation.Visitors.LessonType type) => type switch
        {
            Mogul.Simulation.Visitors.LessonType.KidsGroup => KidsGroupLessonValueTaler,
            Mogul.Simulation.Visitors.LessonType.AdultGroup => AdultGroupLessonValueTaler,
            Mogul.Simulation.Visitors.LessonType.Private => PrivateLessonValueTaler,
            _ => 0,
        };
    }

    /// <summary>The limits of a price the player types in, and its default when it has one.</summary>
    public readonly struct PlayerPriceRange
    {
        public PlayerPriceRange(int defaultTaler, int minTaler, int maxTaler)
        {
            DefaultTaler = defaultTaler;
            MinTaler = minTaler;
            MaxTaler = maxTaler;
        }

        public int DefaultTaler { get; }

        public int MinTaler { get; }

        public int MaxTaler { get; }

        public int Clamp(int taler) => Math.Min(MaxTaler, Math.Max(MinTaler, taler));
    }

    /// <summary>The defaults and limits of the prices the player sets: lift passes, rental and nightly prices.</summary>
    public sealed class PlayerPrices
    {
        private readonly Dictionary<string, int> _liftPasses;

        public PlayerPrices(IDictionary<string, int> liftPassDefaults, int liftPassMin, int liftPassMax, PlayerPriceRange rental, int nightlyMin,
            int nightlyMax, PlayerPriceRange lockers, PlayerPriceRange kidsGroupLesson, PlayerPriceRange adultGroupLesson, PlayerPriceRange privateLesson,
            PlayerPriceRange pricePeriodPercent, int pricePeriodStep)
        {
            Lockers = lockers;
            PricePeriodPercent = pricePeriodPercent;
            PricePeriodStep = pricePeriodStep;
            KidsGroupLesson = kidsGroupLesson;
            AdultGroupLesson = adultGroupLesson;
            PrivateLesson = privateLesson;
            _liftPasses = new Dictionary<string, int>(liftPassDefaults ?? throw new ArgumentNullException(nameof(liftPassDefaults)), StringComparer.Ordinal);
            LiftPassMin = liftPassMin;
            LiftPassMax = liftPassMax;
            Rental = rental;
            NightlyMin = nightlyMin;
            NightlyMax = nightlyMax;
        }

        /// <summary>The default price of every lift pass, by pass id (<c>pass-1d</c> …).</summary>
        public IReadOnlyDictionary<string, int> LiftPassDefaults => _liftPasses;

        public int LiftPassMin { get; }

        public int LiftPassMax { get; }

        /// <summary>The rental price per ski day: default and limits.</summary>
        public PlayerPriceRange Rental { get; }

        public int NightlyMin { get; }

        public int NightlyMax { get; }

        /// <summary>The locker price per day: default and limits.</summary>
        public PlayerPriceRange Lockers { get; }

        /// <summary>The lesson prices per type: default and limits.</summary>
        public PlayerPriceRange KidsGroupLesson { get; }

        public PlayerPriceRange AdultGroupLesson { get; }

        public PlayerPriceRange PrivateLesson { get; }

        /// <summary>The percentage of each lift-pass price period (game-play-lift-pass-types-periods): default and limits.</summary>
        public PlayerPriceRange PricePeriodPercent { get; }

        /// <summary>The step a price period percentage moves in (5).</summary>
        public int PricePeriodStep { get; }

        /// <summary>The default price of lift pass <paramref name="passId"/>.</summary>
        public int LiftPassDefault(string passId) =>
            passId != null && _liftPasses.TryGetValue(passId, out var p) ? p : throw new KeyNotFoundException($"No balance default for lift pass '{passId}'.");
    }

    /// <summary>
    /// Every economic value of the game (balance-parameters spec "One balance file holds every economic value"), parsed
    /// from <c>Content/Resources/Economy/balance.json</c> by <see cref="BalanceFile"/>. Immutable; a rule of the game,
    /// never saved. The <see cref="Prices"/> list is built from it.
    /// </summary>
    public sealed class BalanceParameters
    {
        private readonly Dictionary<string, LiftPrice> _lifts;
        private readonly Dictionary<string, BuildingPrice> _buildings;
        private readonly Dictionary<string, OptionBalance> _options;
        private readonly Dictionary<string, long> _areas;
        private readonly Dictionary<string, long> _inspections;
        private PriceList _prices;
        private PriceRounding _rounding;
        private readonly ParkingBalance _parking;
        private readonly DemolitionBalance _demolition;
        private readonly Dictionary<string, long> _venueSpend;

        public BalanceParameters(int version, BalanceStart start, IReadOnlyList<RoundingStep> roundingSteps, IDictionary<string, LiftPrice> lifts,
            IDictionary<string, BuildingPrice> buildings, IDictionary<string, OptionBalance> options, TerrainPrices terrain,
            IDictionary<string, long> areaLandTaler, ResearchMoney research, StaffMoney staff, VisitorMoney visitors, PlayerPrices playerPrices, IDictionary<string, long> inspectionFeeTaler,
            SeasonPassBalance seasonPasses, NightlyValueTables nightlyValues, Banking.BankTuning bank = null, InfrastructurePrices infrastructure = null,
            ParkingBalance parking = null, DemolitionBalance demolition = null, SnowBalance snow = null,
            IDictionary<string, long> venueSpendPerVisitTaler = null, RescueBalance rescue = null)
        {
            _venueSpend = new Dictionary<string, long>(venueSpendPerVisitTaler ?? new Dictionary<string, long>(), StringComparer.Ordinal);
            Infrastructure = infrastructure ?? InfrastructurePrices.Default;
            _parking = parking;
            _demolition = demolition;
            Snow = snow ?? SnowBalance.Default;
            Rescue = rescue ?? RescueBalance.Default;
            Bank = bank ?? Banking.BankTuning.Default;
            _inspections = new Dictionary<string, long>(inspectionFeeTaler ?? throw new ArgumentNullException(nameof(inspectionFeeTaler)), StringComparer.Ordinal);
            Version = version;
            Start = start ?? throw new ArgumentNullException(nameof(start));
            RoundingSteps = roundingSteps ?? throw new ArgumentNullException(nameof(roundingSteps));
            _lifts = new Dictionary<string, LiftPrice>(lifts ?? throw new ArgumentNullException(nameof(lifts)), StringComparer.Ordinal);
            _buildings = new Dictionary<string, BuildingPrice>(buildings ?? throw new ArgumentNullException(nameof(buildings)), StringComparer.Ordinal);
            _options = new Dictionary<string, OptionBalance>(options ?? throw new ArgumentNullException(nameof(options)), StringComparer.Ordinal);
            Terrain = terrain ?? throw new ArgumentNullException(nameof(terrain));
            _areas = new Dictionary<string, long>(areaLandTaler ?? throw new ArgumentNullException(nameof(areaLandTaler)), StringComparer.Ordinal);
            Research = research ?? throw new ArgumentNullException(nameof(research));
            Staff = staff ?? throw new ArgumentNullException(nameof(staff));
            Visitors = visitors ?? throw new ArgumentNullException(nameof(visitors));
            PlayerPrices = playerPrices ?? throw new ArgumentNullException(nameof(playerPrices));
            SeasonPasses = seasonPasses ?? throw new ArgumentNullException(nameof(seasonPasses));
            NightlyValues = nightlyValues ?? throw new ArgumentNullException(nameof(nightlyValues));
        }

        public int Version { get; }

        /// <summary>Road, parking, bus stop and bus prices (game-play-parking-roads-shuttle).</summary>
        public InfrastructurePrices Infrastructure { get; }

        /// <summary>Parking lot type prices, the parking fee, willingness and warning (section <c>parking</c>; the shipped file when absent).</summary>
        public ParkingBalance Parking => _parking ?? BalanceCatalogue.Shipped.Parking;

        /// <summary>The lift demolition fee (section <c>demolition</c>; the shipped file when absent).</summary>
        public DemolitionBalance Demolition => _demolition ?? BalanceCatalogue.Shipped.Demolition;

        /// <summary>The snow depth melt and settling rates (section <c>snow</c>; <see cref="SnowBalance.Default"/> when absent).</summary>
        public SnowBalance Snow { get; }

        /// <summary>The ski patrol wage and treatment fees (section <c>rescue</c>; <see cref="RescueBalance.Default"/> when absent).</summary>
        public RescueBalance Rescue { get; }

        public BalanceStart Start { get; }

        /// <summary>The price rounding steps in file order (descending <c>from</c> once valid).</summary>
        public IReadOnlyList<RoundingStep> RoundingSteps { get; }

        /// <summary>Lift prices by lift type id.</summary>
        public IReadOnlyDictionary<string, LiftPrice> Lifts => _lifts;

        /// <summary>
        /// What a guest pays per visit to a food and drink venue, by design id (section <c>venues</c>,
        /// game-play-food-drink-catalogue-expansion design §2).
        /// </summary>
        public IReadOnlyDictionary<string, long> VenueSpendPerVisitTaler => _venueSpend;

        /// <summary>Building prices by design id.</summary>
        public IReadOnlyDictionary<string, BuildingPrice> Buildings => _buildings;

        /// <summary>Accommodation option prices by option key (<c>swimming-pool</c> …).</summary>
        public IReadOnlyDictionary<string, OptionBalance> Options => _options;

        public TerrainPrices Terrain { get; }

        /// <summary>Land and permit price per area id.</summary>
        public IReadOnlyDictionary<string, long> AreaLandTaler => _areas;

        public ResearchMoney Research { get; }

        public StaffMoney Staff { get; }

        public VisitorMoney Visitors { get; }

        public PlayerPrices PlayerPrices { get; }

        /// <summary>The season pass sale to local skiers and the holders' visit rates (game-play-lift-pass-types-periods).</summary>
        public SeasonPassBalance SeasonPasses { get; }

        /// <summary>The nightly value per guest by accommodation type, chalet size and stars (section <c>accommodation</c>).</summary>
        public NightlyValueTables NightlyValues { get; }

        /// <summary>The bank's numbers: credit limit, loans, overdraft and debt rules (game-play-bank-loans design §8).</summary>
        public Banking.BankTuning Bank { get; }

        /// <summary>The lift inspection fee per lift kind key (<c>button-lift</c>, <c>t-bar</c> …; the acceptance inspection is free).</summary>
        public IReadOnlyDictionary<string, long> InspectionFeeTaler => _inspections;

        /// <summary>The price rounding rule built from the rounding steps.</summary>
        public PriceRounding Rounding => _rounding ??= new PriceRounding(RoundingSteps);

        /// <summary>The price list built from the lifts, buildings and terrain sections.</summary>
        public PriceList Prices => _prices ??= new PriceList(_lifts, _buildings, Terrain.PerTreeTaler, Terrain.PerRockTaler, Terrain.PerCubicMetreTaler,
            Terrain.PerSquareMetreTaler, Terrain.PerSlopeMetreTaler, Rounding) { Infrastructure = Infrastructure, Parking = _parking, VenueSpend = _venueSpend };

        /// <summary>The option with <paramref name="key"/>.</summary>
        public OptionBalance Option(string key) =>
            key != null && _options.TryGetValue(key, out var o) ? o : throw new KeyNotFoundException($"No balance entry for option '{key}'.");

        /// <summary>The land price of <paramref name="areaId"/>; false when the file has none.</summary>
        public bool TryGetLandTaler(string areaId, out long taler)
        {
            taler = 0;
            return areaId != null && _areas.TryGetValue(areaId, out taler);
        }
    }
}
