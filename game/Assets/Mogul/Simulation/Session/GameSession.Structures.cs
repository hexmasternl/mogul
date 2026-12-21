using System;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Build dates, hotels, venues and the per-structure facts of the details panel (game-play-structure-details
    /// design §2).
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>When each lift and building was built.</summary>
        public BuildDateBook BuildDates { get; } = new BuildDateBook();

        /// <summary>What each lift, building and parking lot was built for, without clearing (game-play-demolish-move-structures design §2).</summary>
        public BuildValueBook BuildValues { get; } = new BuildValueBook();

        /// <summary>
        /// The build value of <paramref name="structure"/>: the recorded one, else today's price-list price of the same design,
        /// line or size without clearing (structure-demolition "Older save"). Slopes have none (they refund nothing).
        /// </summary>
        public long BuildValueOf(StructureRef structure) =>
            structure.Kind == StructureKind.Slope ? 0 : BuildValues.Of(structure) ?? FallbackBuildValue(structure);

        /// <summary>Today's price-list price of a structure without clearing: <see cref="ListPriceOf"/> plus ski gardens and parking lots.</summary>
        private long FallbackBuildValue(StructureRef structure)
        {
            switch (structure.Kind)
            {
                case StructureKind.SkiGarden:
                    return SkiGardens.Find(structure.Id) != null && Prices.TryGetBuilding(Mogul.Simulation.Services.SkiSchool.SkiSchoolCatalogue.SkiGardenId, out var g)
                        ? g.BuildTaler
                        : 0;
                case StructureKind.ParkingLot:
                    var lot = ParkingLots.Find(structure.Id);
                    return lot == null ? 0 : Prices.Parking.Type(lot.TypeId).BuildTaler(Mogul.Simulation.Visitors.ParkingLotDesign.SpacesOf(lot.SizeM));
                default:
                    return ListPriceOf(structure);
            }
        }

        /// <summary>The hotels in this game, built with <see cref="Mogul.Simulation.Accommodation.Hotels.BuildHotelCommand"/>.</summary>
        public HotelRegistry Hotels { get; } = new HotelRegistry();

        /// <summary>The restaurants, bars and dancings in this game (no venue build tool yet: <see cref="AddVenue"/>).</summary>
        public VenueRegistry Venues { get; } = new VenueRegistry();

        [Mogul.Simulation.Saving.NotSaved("A cache of the party slopes, rebuilt from the slopes and venues.")]
        private VenuePartySlopes _partySlopes;

        /// <summary>
        /// The party slopes of the slopeside venues (game-play-food-drink-catalogue-expansion design §6), cached and
        /// recomputed when slopes or venues change.
        /// </summary>
        public VenuePartySlopes PartySlopes => _partySlopes ??= new VenuePartySlopes(() => SlopeNetwork, () => Regions, Venues);

        /// <summary>
        /// Where structure revenue comes from: a composite that answers venues from the visitors' Food &amp; drink income
        /// (game-play-food-drink-catalogue-expansion design §4) and Tl 0 for the rest. Set it to plug in another source.
        /// </summary>
        public IRevenueSource Revenue
        {
            get => _revenue ??= new CompositeRevenue(new VenueRevenue(Visitors.Income));
            set => _revenue = value;
        }

        [Mogul.Simulation.Saving.NotSaved("A view over the visitors' saved income; it holds no state of its own.")]
        private IRevenueSource _revenue;

        /// <summary>The common facts of any structure, for the details panel.</summary>
        public StructureFactsQuery Facts => new StructureFactsQuery(this);

        /// <summary>Raised after a hotel is added.</summary>
        public event Action<BuiltHotel> HotelBuilt;

        /// <summary>Raised after a venue is added.</summary>
        public event Action<BuiltVenue> VenueBuilt;

        /// <summary>
        /// Adds a hotel of <paramref name="designId"/> with <paramref name="rooms"/> rooms and records its build date.
        /// No check and no price (profilers and tests): the hotel gets the Straight layout derived from its rooms (design D2).
        /// </summary>
        public BuiltHotel AddHotel(string designId, int rooms, Unity.Mathematics.float2? position = null)
        {
            var hotel = Hotels.Add(designId, rooms);
            hotel.Position = position;
            Hotels.RebuildFootprints();
            RecordBuilt(StructureKind.Hotel, hotel.Id);
            HotelBuilt?.Invoke(hotel);
            return hotel;
        }

        /// <summary>
        /// Adds a venue of <paramref name="designId"/> and records its build date. No placement or price yet: the venue
        /// build tool (a later change) will check and charge before calling it.
        /// </summary>
        public BuiltVenue AddVenue(string designId, Unity.Mathematics.float2? position = null)
        {
            var venue = Venues.Add(designId);
            venue.Position = position;
            RecordBuilt(StructureKind.Venue, venue.Id);
            VenueBuilt?.Invoke(venue);
            return venue;
        }

        /// <summary>Records that structure <paramref name="id"/> of <paramref name="kind"/> was built now.</summary>
        internal void RecordBuilt(StructureKind kind, int id)
        {
            BuildDates.Record(new StructureRef(kind, id), Calendar.GameSeconds);
            if (_pendingBuildValueTaler != 0)
            {
                BuildValues.Record(new StructureRef(kind, id), _pendingBuildValueTaler);
                _pendingBuildValueTaler = 0;
            }

            if (_pendingBuildCostTaler != 0)
            {
                Finance.AssignBuildCost(new StructureRef(kind, id), _pendingBuildCostTaler);
                Bank.Collateral.AssignBuildCost(new StructureRef(kind, id), _pendingBuildCostTaler);
                _pendingBuildCostTaler = 0;
            }

            if (kind == StructureKind.Lift)
            {
                CheckSummit();
            }
        }

        /// <summary>
        /// What <paramref name="structure"/> costs per game hour right now: a lift its price-list running cost while its
        /// drive is on (a detachable lift scaled by its set speed), a building its price-list running cost plus its
        /// options, a maintenance garage also its mechanics' wages. Unknown or unpriced structures cost 0.
        /// </summary>
        public double RunningCostPerHourTaler(StructureRef structure)
        {
            var prices = Prices;
            switch (structure.Kind)
            {
                case StructureKind.Lift:
                    if (LiftWorks.HasWorks(structure.Id))
                    {
                        return 0; // nothing runs during works (lift-works "Nothing runs during works")
                    }

                    var tow = Lifts.Find(structure.Id);
                    if (tow != null)
                    {
                        return tow.State.Running && prices.TryGetLift(tow.Type.Id, out var tp) ? tp.RunningPerHourTaler * tow.Modifiers.RunningCostFactor : 0;
                    }

                    var chair = Lifts.FindChairLift(structure.Id);
                    if (chair != null)
                    {
                        return chair.State.Running && prices.TryGetLift(chair.Type.Id, out var cp) ? cp.RunningPerHourTaler * chair.Modifiers.RunningCostFactor : 0;
                    }

                    var detachable = Lifts.FindDetachableLift(structure.Id);
                    if (detachable != null)
                    {
                        return DetachableRunningCost(detachable, prices);
                    }

                    var gondola = Lifts.FindGondolaLift(structure.Id);
                    if (gondola != null)
                    {
                        return gondola.State.Running && prices.TryGetLift(gondola.Type.Id, out var gp)
                            ? gp.RunningPerHourTaler * Mogul.Simulation.Lifts.Detachable.LiftSpeedFactors.RunningCost(gondola) * gondola.Modifiers.RunningCostFactor
                            : 0;
                    }

                    var cableCar = Lifts.FindCableCar(structure.Id);
                    return cableCar != null && cableCar.State.Running && prices.TryGetLift(cableCar.Type.Id, out var ccp)
                        ? ccp.RunningPerHourTaler * Mogul.Simulation.Lifts.Detachable.LiftSpeedFactors.RunningCost(cableCar) * cableCar.Modifiers.RunningCostFactor
                        : 0;
                case StructureKind.Apartment:
                    var apartment = Apartments.Find(structure.Id);
                    return apartment == null ? 0 : BuildingRunningCost(apartment.DesignId, prices) + OptionsRunningCost(structure);
                case StructureKind.Hotel:
                    var hotel = Hotels.Find(structure.Id);
                    return hotel == null ? 0
                        : BuildingRunningCost(hotel.DesignId, prices) * HotelPricing.Factor(hotel.Design, hotel.Rooms) + OptionsRunningCost(structure);
                case StructureKind.Lodging:
                    var lodging = Lodging.Find(structure.Id);
                    return lodging == null ? 0 : BuildingRunningCost(lodging.DesignId, prices) + OptionsRunningCost(structure);
                case StructureKind.Venue:
                    var venue = Venues.Find(structure.Id);
                    return venue == null ? 0 : BuildingRunningCost(venue.DesignId, prices);
                case StructureKind.ServiceBuilding:
                    var building = ServiceBuildings.Find(structure.Id);
                    return building == null ? 0 : BuildingRunningCost(building.DesignId, prices) + WagesPerHourAt(building.Id);
                case StructureKind.Retail:
                    var retail = Retail.Find(structure.Id);
                    return retail == null ? 0 : BuildingRunningCost(retail.DesignId, prices);
                case StructureKind.Amenity:
                    var amenity = Amenities.Find(structure.Id);
                    return amenity == null ? 0 : BuildingRunningCost(amenity.DesignId, prices);
                case StructureKind.SkiSchool:
                    var school = SkiSchools.Find(structure.Id);
                    return school == null ? 0 : BuildingRunningCost(Mogul.Simulation.Services.SkiSchool.SkiSchoolCatalogue.SkiSchoolId, prices) + InstructorWagesPerHour(school);
                default:
                    return 0;
            }
        }

        private static double BuildingRunningCost(string designId, Mogul.Simulation.Economy.PriceList prices) =>
            prices.TryGetBuilding(designId, out var p) ? p.RunningPerHourTaler : 0;

        private static double DetachableRunningCost(Mogul.Simulation.Lifts.Detachable.DetachableLift lift, Mogul.Simulation.Economy.PriceList prices) =>
            lift.State.Running && prices.TryGetLift(lift.Type.Id, out var p)
                ? p.RunningPerHourTaler * Mogul.Simulation.Lifts.Detachable.LiftSpeedFactors.RunningCost(lift) * lift.Modifiers.RunningCostFactor
                : 0;

        /// <summary>The running cost of an accommodation's enabled options per game hour.</summary>
        private double OptionsRunningCost(StructureRef structure) => AccommodationOptions.RunningCostPerHourTaler(structure);

        /// <summary>
        /// The instructors' wages of <paramref name="school"/> per game hour: their day wage spread over the day on a season
        /// day (game-play-ski-school-lessons design §6), nothing outside the season.
        /// </summary>
        private double InstructorWagesPerHour(Mogul.Simulation.Services.SkiSchool.BuiltSkiSchool school) =>
            Mogul.Simulation.Visitors.VisitorSystem.IsSeasonDay(Mogul.Simulation.Visitors.VisitorSystem.DayOf(Calendar.GameSeconds))
                ? school.Instructors * (double)Balance.Staff.InstructorWagePerDayTaler / 24.0
                : 0;

        /// <summary>The wages per game hour of the mechanics based at garage <paramref name="garageId"/>.</summary>
        private double WagesPerHourAt(int garageId)
        {
            var count = 0;
            foreach (var m in Maintenance.State.Mechanics)
            {
                if (m.GarageId == garageId)
                {
                    count++;
                }
            }

            return count * Balance.Staff.MechanicWagePerDayTaler / 24.0;
        }
    }
}
