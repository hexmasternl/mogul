using System.Globalization;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.SkiSchool;

namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>Seats in restaurants and bars, and how many of them are on the mountain.</summary>
    public readonly struct SeatSupply
    {
        public SeatSupply(int seats, int mountainSeats)
        {
            Seats = seats;
            MountainSeats = mountainSeats;
        }

        public int Seats { get; }

        public int MountainSeats { get; }
    }

    /// <summary>Where Food &amp; drink reads the seats; supplied once venues can be built.</summary>
    public interface ISeatSource
    {
        SeatSupply Seats();
    }

    /// <summary>
    /// Food &amp; drink (resort-value.md §3): ratio curve of seats ÷ (D × 0.35), +10 (max 100) when at least 30 % of
    /// the seats are on the mountain.
    /// </summary>
    public sealed class FoodAndDrinkProvider : IResortFactorProvider
    {
        private readonly ISeatSource _source;
        private SeatSupply _seats;
        private float _needed;
        private float _score;

        public FoodAndDrinkProvider(ISeatSource source) => _source = source;

        public ResortFactor Factor => ResortFactor.FoodAndDrink;

        public bool IsAvailable => _source != null;

        public void Prepare(in FactorContext context)
        {
            var t = context.Tuning;
            _seats = _source.Seats();
            _needed = context.PeakDemand * t.SeatsPerVisitor;
            var ratio = _needed > 0f ? _seats.Seats / _needed : _seats.Seats > 0 ? float.MaxValue : 0f;
            var score = PiecewiseLinear.Evaluate(t.RatioCurve, ratio);
            if (_seats.Seats > 0 && _seats.MountainSeats >= t.MountainSeatShare * _seats.Seats)
            {
                score += t.MountainSeatBonus;
            }

            _score = PiecewiseLinear.ClampScore(score);
        }

        public float Score(in VisitorSegment segment) => _score;

        public string Describe() => string.Format(CultureInfo.InvariantCulture,
            "{0} seats ({1} on the mountain) for an expected {2:0} guests eating at the peak. More seats, and some on the mountain, raise the score.",
            _seats.Seats, _seats.MountainSeats, _needed);
    }

    /// <summary>
    /// The services checklist (resort-value.md §3). An item whose game system does not exist yet is left out of the
    /// mean (its <c>…Exists</c> flag is false).
    /// </summary>
    public readonly struct ServiceChecklist
    {
        public ServiceChecklist(int skiSchools, int instructors, bool firstAid, bool rentalExists = false, bool rental = false,
            bool parkingExists = false, int parkingSpaces = 0)
        {
            SkiSchools = skiSchools;
            Instructors = instructors;
            FirstAid = firstAid;
            RentalExists = rentalExists;
            Rental = rental;
            ParkingExists = parkingExists;
            ParkingSpaces = parkingSpaces;
        }

        public int SkiSchools { get; }

        public int Instructors { get; }

        /// <summary>A medical centre or rescue station is built.</summary>
        public bool FirstAid { get; }

        public bool RentalExists { get; }

        public bool Rental { get; }

        public bool ParkingExists { get; }

        public int ParkingSpaces { get; }
    }

    /// <summary>Where Services reads its checklist.</summary>
    public interface IServiceSource
    {
        ServiceChecklist Checklist();
    }

    /// <summary>The session's ski schools (and instructors) and first-aid buildings (medical centre, rescue station).</summary>
    public sealed class SessionServiceSource : IServiceSource
    {
        private readonly SkiSchoolRegistry _schools;
        private readonly ServiceBuildingRegistry _buildings;

        public SessionServiceSource(SkiSchoolRegistry schools, ServiceBuildingRegistry buildings)
        {
            _schools = schools;
            _buildings = buildings;
        }

        public ServiceChecklist Checklist()
        {
            var instructors = 0;
            foreach (var school in _schools.All)
            {
                instructors += school.Instructors;
            }

            var firstAid = false;
            foreach (var building in _buildings.All)
            {
                var kind = building.Design.Kind;
                firstAid |= kind == ServiceBuildingKind.MedicalCentre || kind == ServiceBuildingKind.RescueStation;
            }

            return new ServiceChecklist(_schools.Count, instructors, firstAid);
        }
    }

    /// <summary>
    /// Services (resort-value.md §3): the mean of the checklist items whose systems exist. Ski school 100 with
    /// instructors, 50 without, 0 when none is built; first aid 100 when built; rental 100 when present; parking as
    /// the ratio curve of spaces ÷ D.
    /// </summary>
    public sealed class ServicesProvider : IResortFactorProvider
    {
        private readonly IServiceSource _source;
        private ServiceChecklist _list;
        private float _score;

        public ServicesProvider(IServiceSource source) => _source = source;

        public ResortFactor Factor => ResortFactor.Services;

        public bool IsAvailable => _source != null;

        public void Prepare(in FactorContext context)
        {
            _list = _source.Checklist();
            var sum = _list.SkiSchools == 0 ? 0f : _list.Instructors > 0 ? 100f : 50f;
            sum += _list.FirstAid ? 100f : 0f;
            var items = 2;
            if (_list.RentalExists)
            {
                sum += _list.Rental ? 100f : 0f;
                items++;
            }

            if (_list.ParkingExists)
            {
                var demand = context.PeakDemand;
                sum += PiecewiseLinear.Score(context.Tuning.RatioCurve, demand > 0f ? _list.ParkingSpaces / demand : 0f);
                items++;
            }

            _score = PiecewiseLinear.ClampScore(sum / items);
        }

        public float Score(in VisitorSegment segment) => _score;

        public string Describe() => string.Format(CultureInfo.InvariantCulture,
            "Ski school: {0}. First aid: {1}. Beginners and novices care most. Build a ski school with instructors and a medical centre or rescue station to raise the score.",
            _list.SkiSchools == 0 ? "none" : _list.Instructors > 0 ? "open with " + _list.Instructors + " instructor(s)" : "built, no instructors",
            _list.FirstAid ? "yes" : "none");
    }
}
