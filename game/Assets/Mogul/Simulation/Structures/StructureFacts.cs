using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Session;

namespace Mogul.Simulation.Structures
{
    /// <summary>
    /// Where a structure's revenue comes from (game-play-structure-details design §2). Visitor spending will implement
    /// it; until then <see cref="NoRevenue"/> answers 0 for everything.
    /// </summary>
    public interface IRevenueSource
    {
        long RevenueTodayTaler(StructureRef structure);

        long RevenueSeasonTaler(StructureRef structure);
    }

    /// <summary>
    /// Several revenue sources as one (game-play-food-drink-catalogue-expansion design §4): the first source that knows
    /// a structure's kind answers; Tl 0 when none does.
    /// </summary>
    public sealed class CompositeRevenue : IRevenueSource
    {
        private readonly IKindRevenueSource[] _sources;

        public CompositeRevenue(params IKindRevenueSource[] sources) => _sources = sources ?? System.Array.Empty<IKindRevenueSource>();

        public long RevenueTodayTaler(StructureRef structure) => Find(structure)?.RevenueTodayTaler(structure) ?? 0;

        public long RevenueSeasonTaler(StructureRef structure) => Find(structure)?.RevenueSeasonTaler(structure) ?? 0;

        private IKindRevenueSource Find(StructureRef structure)
        {
            foreach (var s in _sources)
            {
                if (s.Answers(structure.Kind))
                {
                    return s;
                }
            }

            return null;
        }
    }

    /// <summary>A revenue source for some structure kinds only.</summary>
    public interface IKindRevenueSource : IRevenueSource
    {
        bool Answers(StructureKind kind);
    }

    /// <summary>Venue revenue from the visitors' Food &amp; drink income (game-play-food-drink-catalogue-expansion design §4).</summary>
    public sealed class VenueRevenue : IKindRevenueSource
    {
        private readonly Mogul.Simulation.Visitors.VisitorIncome _income;

        public VenueRevenue(Mogul.Simulation.Visitors.VisitorIncome income) => _income = income ?? throw new System.ArgumentNullException(nameof(income));

        public bool Answers(StructureKind kind) => kind == StructureKind.Venue;

        public long RevenueTodayTaler(StructureRef structure) => _income.ByVenueToday.TryGetValue(structure, out var t) ? t : 0;

        public long RevenueSeasonTaler(StructureRef structure) => _income.ByVenueSeason.TryGetValue(structure, out var s) ? s : 0;
    }

    /// <summary>The revenue source of a resort without visitor spending: Tl 0 today and this season.</summary>
    public sealed class NoRevenue : IRevenueSource
    {
        public static readonly NoRevenue Instance = new NoRevenue();

        public long RevenueTodayTaler(StructureRef structure) => 0;

        public long RevenueSeasonTaler(StructureRef structure) => 0;
    }

    /// <summary>The common facts every structure's details panel shows (structure-details spec "Common facts").</summary>
    public interface IStructureFacts
    {
        StructureRef Structure { get; }

        string Name { get; }

        string TypeName { get; }

        /// <summary>Calendar game seconds of the build; null: built before build dates were recorded.</summary>
        long? BuiltOnGameSeconds { get; }

        /// <summary>What the structure costs per game hour right now (options, speed and wages included).</summary>
        double RunningCostPerHourTaler { get; }

        long RevenueTodayTaler { get; }

        long RevenueSeasonTaler { get; }
    }

    /// <summary>A snapshot of <see cref="IStructureFacts"/>, taken by <see cref="StructureFactsQuery"/>.</summary>
    public sealed class StructureFacts : IStructureFacts
    {
        public StructureFacts(StructureRef structure, string name, string typeName, long? builtOn, double runningCost, long revenueToday,
            long revenueSeason)
        {
            Structure = structure;
            Name = name;
            TypeName = typeName;
            BuiltOnGameSeconds = builtOn;
            RunningCostPerHourTaler = runningCost;
            RevenueTodayTaler = revenueToday;
            RevenueSeasonTaler = revenueSeason;
        }

        public StructureRef Structure { get; }

        public string Name { get; }

        public string TypeName { get; }

        public long? BuiltOnGameSeconds { get; }

        public double RunningCostPerHourTaler { get; }

        public long RevenueTodayTaler { get; }

        public long RevenueSeasonTaler { get; }
    }

    /// <summary>
    /// Builds a structure's <see cref="IStructureFacts"/> from the session (game-play-structure-details design §2): the
    /// build date from <see cref="GameSession.BuildDates"/>, the running cost from
    /// <see cref="GameSession.RunningCostPerHourTaler(StructureRef)"/> and the revenue from <see cref="GameSession.Revenue"/>.
    /// </summary>
    public sealed class StructureFactsQuery
    {
        private readonly GameSession _session;

        public StructureFactsQuery(GameSession session) => _session = session ?? throw new System.ArgumentNullException(nameof(session));

        /// <summary>The facts of <paramref name="structure"/>; null when no such structure stands.</summary>
        public IStructureFacts For(StructureRef structure)
        {
            if (!TryName(structure, out var name, out var typeName))
            {
                return null;
            }

            var revenue = _session.Revenue ?? NoRevenue.Instance;
            return new StructureFacts(structure, name, typeName, _session.BuildDates.Of(structure), _session.RunningCostPerHourTaler(structure),
                revenue.RevenueTodayTaler(structure), revenue.RevenueSeasonTaler(structure));
        }

        private bool TryName(StructureRef s, out string name, out string typeName)
        {
            name = typeName = null;
            switch (s.Kind)
            {
                case StructureKind.Lift:
                    var tow = _session.Lifts.Find(s.Id);
                    var chair = tow == null ? _session.Lifts.FindChairLift(s.Id) : null;
                    var detachable = tow == null && chair == null ? _session.Lifts.FindDetachableLift(s.Id) : null;
                    var gondola = tow == null && chair == null && detachable == null ? _session.Lifts.FindGondolaLift(s.Id) : null;
                    typeName = tow != null ? tow.Type.DisplayName : chair != null ? chair.Type.DisplayName
                        : detachable != null ? detachable.Type.DisplayName : gondola?.Type.DisplayName;
                    name = typeName == null ? null : _session.Lifts.NameOf(s.Id) ?? typeName + " " + s.Id;
                    break;
                case StructureKind.Apartment:
                    var apartment = _session.Apartments.Find(s.Id);
                    if (apartment != null)
                    {
                        typeName = NameOf(apartment.Design);
                        name = typeName + " " + s.Id;
                    }

                    break;
                case StructureKind.Lodging:
                    var lodging = _session.Lodging.Find(s.Id);
                    if (lodging != null)
                    {
                        typeName = NameOf(lodging.Design);
                        name = typeName + " " + s.Id;
                    }

                    break;
                case StructureKind.Hotel:
                    var hotel = _session.Hotels.Find(s.Id);
                    if (hotel != null)
                    {
                        typeName = NameOf(hotel.Design);
                        name = typeName + " " + s.Id;
                    }

                    break;
                case StructureKind.Venue:
                    var venue = _session.Venues.Find(s.Id);
                    if (venue != null)
                    {
                        name = venue.Design.Name;
                        typeName = venue.Design.Kind.ToString();
                    }

                    break;
                case StructureKind.ServiceBuilding:
                    var building = _session.ServiceBuildings.Find(s.Id);
                    if (building != null)
                    {
                        name = building.Design.Name;
                        typeName = "Service building";
                    }

                    break;
                case StructureKind.SkiSchool:
                    if (_session.SkiSchools.Find(s.Id) != null)
                    {
                        name = typeName = "Ski school";
                    }

                    break;
                case StructureKind.Retail:
                    var retail = _session.Retail.Find(s.Id);
                    if (retail != null)
                    {
                        name = retail.Design.Name;
                        typeName = retail.Design.Kind == Mogul.Simulation.Services.Retail.RetailKind.Rental ? "Rental" : "Shop";
                    }

                    break;
                case StructureKind.Amenity:
                    var amenity = _session.Amenities.Find(s.Id);
                    if (amenity != null)
                    {
                        name = amenity.Design.Name;
                        typeName = "Amenity";
                    }

                    break;
                case StructureKind.ParkingLot:
                    var lot = _session.ParkingLots.Find(s.Id);
                    if (lot != null)
                    {
                        typeName = lot.Type.Name;
                        name = typeName + " " + s.Id;
                    }

                    break;
                case StructureKind.Slope:
                    if (_session.SlopeNetwork.FindSlope(s.Id) != null)
                    {
                        name = "Slope " + s.Id;
                        typeName = "Slope";
                    }

                    break;
                case StructureKind.SkiGarden:
                    if (_session.SkiGardens.Find(s.Id) != null)
                    {
                        name = typeName = "Ski garden";
                    }

                    break;
            }

            return name != null;
        }

        /// <summary><c>Small Regular apartment</c>.</summary>
        public static string NameOf(in ApartmentDesign design) => design.Size + " " + design.Variant + " apartment";

        /// <summary><c>Small chalet</c>, <c>Medium guesthouse</c>, <c>Large hostel</c>.</summary>
        public static string NameOf(in Mogul.Simulation.Accommodation.Lodging.LodgingDesign design) =>
            design.Size + " " + design.Type.ToString().ToLowerInvariant();

        /// <summary><c>Small Regular hotel</c>.</summary>
        public static string NameOf(in HotelDesign design) => design.Size + " " + design.Variant + " hotel";
    }
}
