using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>An apartment, hotel, lodging building or parking lot as the visitor simulation sees it.</summary>
    public readonly struct VisitorHome
    {
        public VisitorHome(VisitorHomeKind kind, int id, float2 position, int capacity, double nightlyValue, string name,
            BudgetMix budgets = default)
        {
            Kind = kind;
            Id = id;
            Position = position;
            Capacity = capacity;
            NightlyValue = nightlyValue;
            Name = name;
            Budgets = budgets;
        }

        /// <summary>
        /// The budgets of the groups that book here (game-play-chalets-guesthouses-hostels design §5); <c>default</c>
        /// (unset) counts as <see cref="BudgetMix.Regular"/>.
        /// </summary>
        public BudgetMix Budgets { get; }

        public VisitorHomeKind Kind { get; }
        public int Id { get; }
        public float2 Position { get; }

        /// <summary>Beds (accommodation) or day visitors a day (parking lot).</summary>
        public int Capacity { get; }

        public double NightlyValue { get; }
        public string Name { get; }

        public StructureRef Structure => VisitorHomeKinds.StructureOf(Kind, Id);

        public NetworkPlaceKind PlaceKind => VisitorHomeKinds.PlaceKindOf(Kind);
    }

    /// <summary>
    /// A bar, restaurant or dancing as the visitor simulation sees it (game-play-food-drink-catalogue-expansion design §3–§6):
    /// its design (class, kind, seats), the spend per visit and, for a slopeside venue, whether it has a slope to the
    /// valley and which party slopes it uses. A venue made without a design (older tests) is always open, has no seat
    /// limit and costs nothing.
    /// </summary>
    public readonly struct VisitorVenue
    {
        public VisitorVenue(int id, float2 position, string name)
            : this(id, position, name, default, 0)
        {
        }

        public VisitorVenue(int id, float2 position, string name, Mogul.Simulation.Services.FoodAndDrink.VenueDesign design, long spendTaler,
            bool connected = true, IReadOnlyList<int> partySlopes = null, float yawDegrees = 0f)
        {
            Id = id;
            Position = position;
            Name = name;
            Design = design;
            SpendTaler = spendTaler;
            Connected = connected;
            PartySlopes = partySlopes ?? System.Array.Empty<int>();
            YawDegrees = yawDegrees;
        }

        public int Id { get; }

        /// <summary>The footprint centre (map x, z).</summary>
        public float2 Position { get; }

        public string Name { get; }

        /// <summary>The venue's design; <c>default</c> (no id) for a plain venue.</summary>
        public Mogul.Simulation.Services.FoodAndDrink.VenueDesign Design { get; }

        public bool HasDesign => !string.IsNullOrEmpty(Design.Id);

        /// <summary>What one guest pays on arrival.</summary>
        public long SpendTaler { get; }

        /// <summary>A slopeside venue has a slope to the valley (always true for other classes).</summary>
        public bool Connected { get; }

        /// <summary>The ids of the slopes a slopeside venue's partygoers ski down.</summary>
        public IReadOnlyList<int> PartySlopes { get; }

        public float YawDegrees { get; }

        /// <summary>The seats (indoor plus terrace), unlimited for a plain venue.</summary>
        public int Seats => HasDesign ? Design.Capacity : int.MaxValue;

        public bool IsValley => !HasDesign || Design.PlacementClass == Mogul.Simulation.Services.FoodAndDrink.VenuePlacementClass.Valley;

        public bool IsSlopeside => HasDesign && Design.PlacementClass == Mogul.Simulation.Services.FoodAndDrink.VenuePlacementClass.Slopeside;

        /// <summary>A restaurant (dinner first in the evening); plain venues count as bars.</summary>
        public bool IsRestaurant => HasDesign && Design.Kind == Mogul.Simulation.Services.FoodAndDrink.VenueKind.Restaurant;
    }

    /// <summary>
    /// Everything the visitor simulation reads from the resort, so its rules can be tested with a fake world (design
    /// Goals). <see cref="Session.GameSession"/> provides the real one.
    /// </summary>
    public interface IVisitorWorld
    {
        /// <summary>The current network; a new instance whenever lifts, slopes or buildings changed.</summary>
        ResortNetwork Network { get; }

        IReadOnlyList<VisitorHome> Accommodations { get; }

        IReadOnlyList<VisitorHome> ParkingLots { get; }

        IReadOnlyList<VisitorVenue> Venues { get; }

        /// <summary>The built ski rentals and sports shops (game-play-ski-rental-and-shop), in id order.</summary>
        IReadOnlyList<VisitorRetail> Retail { get; }

        /// <summary>The reputation (0–100) and its arrival factor (0.3 … 1.5).</summary>
        float Reputation { get; }

        float ReputationFactor(float reputation);

        /// <summary>The effective 1-, 3-, 5- and 7-day pass prices on <paramref name="date"/> (base × that date's period percentage).</summary>
        int[] PassPricesOn(System.DateTime date);

        /// <summary>Books income on the balance in <paramref name="category"/>, for <paramref name="structure"/> when it belongs to one.</summary>
        void Receive(long taler, Mogul.Simulation.Economy.Finance.FinanceCategory category, StructureRef? structure = null);

        /// <summary>The resort's name, for the opening notification.</summary>
        string ResortName { get; }

        /// <summary>
        /// The carriers of lift <paramref name="liftId"/> (game-play-real-time-motion design §2), or null when the world
        /// has no model of that lift (the visitor system then runs a <see cref="VirtualLiftCarriers"/> line).
        /// </summary>
        ILiftCarriers Carriers(int liftId);
    }

    /// <summary>A world built from plain lists, for tests and tools.</summary>
    public sealed class FixedVisitorWorld : IVisitorWorld, ILessonWorld, IAmenityWorld, ISeasonPassWorld, IClinicWorld
    {
        /// <summary>The built medical centres (game-play-ski-patrol-rescue); none by default.</summary>
        public List<VisitorClinic> ClinicList { get; } = new List<VisitorClinic>();

        public IReadOnlyList<VisitorClinic> MedicalCentres => ClinicList;

        /// <summary>The built amenities (game-play-guest-amenities).</summary>
        public List<VisitorAmenity> AmenityList { get; } = new List<VisitorAmenity>();

        public IReadOnlyList<VisitorAmenity> Amenities => AmenityList;

        /// <summary>Off by default so the older visitor tests keep paying on arrival; the pass sale tests turn it on.</summary>
        public bool SellsPassesAtSalesPoints { get; set; }

        /// <summary>The ski schools (game-play-ski-school-lessons).</summary>
        public List<LessonSchool> SchoolList { get; } = new List<LessonSchool>();

        public IReadOnlyList<LessonSchool> SkiSchools => SchoolList;

        /// <summary>Instructor wages booked, per school.</summary>
        public Dictionary<int, long> WagesPaid { get; } = new Dictionary<int, long>();

        public void PayInstructorWages(int schoolId, long taler)
        {
            WagesPaid.TryGetValue(schoolId, out var paid);
            WagesPaid[schoolId] = paid + taler;
        }

        public ResortNetwork Network { get; set; } = ResortNetwork.Empty;

        public List<VisitorHome> AccommodationList { get; } = new List<VisitorHome>();

        public List<VisitorHome> ParkingLotList { get; } = new List<VisitorHome>();

        public List<VisitorVenue> VenueList { get; } = new List<VisitorVenue>();

        public IReadOnlyList<VisitorHome> Accommodations => AccommodationList;

        public IReadOnlyList<VisitorHome> ParkingLots => ParkingLotList;

        public IReadOnlyList<VisitorVenue> Venues => VenueList;

        public List<VisitorRetail> RetailList { get; } = new List<VisitorRetail>();

        public IReadOnlyList<VisitorRetail> Retail => RetailList;

        public float Reputation { get; set; } = 50f;

        public float ReputationFactor(float reputation) => 0.3f + 1.2f * math.clamp(reputation, 0f, 100f) / 100f;

        public int[] PassPrices { get; set; } = { 45, 120, 190, 250 };

        /// <summary>When set, pass prices come from it with its price periods; otherwise <see cref="PassPrices"/> applies every day.</summary>
        public Mogul.Simulation.Economy.PassPrices PriceBook { get; set; }

        public int[] PassPricesOn(System.DateTime date) => PriceBook != null ? PriceBook.DayPassPricesOn(date) : PassPrices;

        /// <summary>Off unless a test turns the season pass sale on.</summary>
        public bool SellsSeasonPasses { get; set; }

        public int SeasonPassTaler { get; set; } = 450;

        public int SeasonPassPrice => PriceBook?.Get(Mogul.Simulation.Economy.PassPrices.SeasonId) ?? SeasonPassTaler;

        public int StandardDayPassPrice => PriceBook?.EffectivePrice(Mogul.Simulation.Economy.PassPrices.OneDayId, Mogul.Simulation.Economy.PricePeriod.Standard) ?? PassPrices[0];

        public long Received { get; private set; }

        public void Receive(long taler, Mogul.Simulation.Economy.Finance.FinanceCategory category, StructureRef? structure = null) => Received += taler;

        public string ResortName { get; set; } = "Alpenrose";

        /// <summary>Lift models by id (tests); a lift without one rides on a virtual line.</summary>
        public Dictionary<int, ILiftCarriers> LiftCarriers { get; } = new Dictionary<int, ILiftCarriers>();

        public ILiftCarriers Carriers(int liftId) => LiftCarriers.TryGetValue(liftId, out var c) ? c : null;
    }
}
