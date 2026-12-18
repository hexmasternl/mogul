using System;
using System.Globalization;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Progression;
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
    /// the seats are on the mountain. When no venue that can stand on the mountain is available, any resort with
    /// seats gets the bonus (design §7).
    /// </summary>
    public sealed class FoodAndDrinkProvider : IResortFactorProvider
    {
        private readonly ISeatSource _source;
        private SeatSupply _seats;
        private float _needed;
        private float _score;

        private readonly IFeatureAvailability _features;
        private readonly Func<string, bool> _designUnlocked;

        /// <param name="features">The game's available features; null treats every feature as available.</param>
        /// <param name="designUnlocked">
        /// An extra check per venue design id (the session passes the research locks); null accepts every design of an
        /// available kind.
        /// </param>
        public FoodAndDrinkProvider(ISeatSource source, IFeatureAvailability features = null, Func<string, bool> designUnlocked = null)
        {
            _source = source;
            _features = features;
            _designUnlocked = designUnlocked;
        }

        /// <summary>Whether a venue design that can stand on the mountain is available, so the mountain bonus needs mountain seats.</summary>
        public bool MountainVenueAvailable
        {
            get
            {
                foreach (var design in VenueCatalogue.All)
                {
                    if (design.PlacementClass != VenuePlacementClass.Valley && design.IsBuildable && FeatureGate.Is(_features, FeatureOf(design.Kind))
                        && (_designUnlocked == null || _designUnlocked(design.Id)))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>The feature of a venue kind.</summary>
        public static string FeatureOf(VenueKind kind) => kind switch
        {
            VenueKind.Restaurant => Features.Restaurant,
            VenueKind.Bar => Features.Bar,
            _ => Features.Dancing,
        };

        public ResortFactor Factor => ResortFactor.FoodAndDrink;

        /// <summary>Whether the last calculation required mountain seats for the bonus (a mountain venue is available).</summary>
        public bool MountainSeatsExpected { get; private set; } = true;

        /// <summary>The venues exist and at least one food and drink feature is available.</summary>
        public bool IsAvailable => _source != null && FeatureGate.Any(_features, FeatureGroup.FoodAndDrink);

        public void Prepare(in FactorContext context)
        {
            var t = context.Tuning;
            _seats = _source.Seats();
            _needed = context.PeakDemand * t.SeatsPerVisitor;
            var ratio = _needed > 0f ? _seats.Seats / _needed : _seats.Seats > 0 ? float.MaxValue : 0f;
            var score = PiecewiseLinear.Evaluate(t.RatioCurve, ratio);
            MountainSeatsExpected = MountainVenueAvailable;
            if (_seats.Seats > 0 && (_seats.MountainSeats >= t.MountainSeatShare * _seats.Seats || !MountainSeatsExpected))
            {
                score += t.MountainSeatBonus;
            }

            _score = PiecewiseLinear.ClampScore(score);
        }

        public float Score(in VisitorSegment segment) => _score;

        public string Describe() => string.Format(CultureInfo.InvariantCulture,
            "{0} seats ({1} on the mountain) for an expected {2:0} guests eating at the peak. {3}",
            _seats.Seats, _seats.MountainSeats, _needed,
            MountainSeatsExpected ? "More seats, and some on the mountain, raise the score." : "More seats raise the score.");
    }

    /// <summary>
    /// The services checklist (resort-value.md §3). An item whose game system does not exist yet, or whose feature is
    /// not available (<see cref="Within"/>), is left out of the mean (its <c>…Exists</c> flag is false).
    /// </summary>
    public readonly struct ServiceChecklist
    {
        private readonly float? _rentalScore;

        public ServiceChecklist(int skiSchools, int instructors, bool firstAid, bool rentalExists = false, bool rental = false,
            bool parkingExists = false, int parkingSpaces = 0, float? rentalScore = null, bool skiSchoolExists = true, bool firstAidExists = true,
            bool toiletsExist = false, float toiletsScore = 0f, bool lockersExist = false, int lockers = 0, float dayVisitorPeak = 0f,
            float? liftAccess = null)
        {
            LiftAccess = liftAccess;
            ToiletsExist = toiletsExist;
            ToiletsScore = toiletsScore;
            LockersExist = lockersExist;
            Lockers = lockers;
            DayVisitorPeak = dayVisitorPeak;
            SkiSchoolExists = skiSchoolExists;
            FirstAidExists = firstAidExists;
            SkiSchools = skiSchools;
            Instructors = instructors;
            FirstAid = firstAid;
            RentalExists = rentalExists;
            Rental = rental;
            ParkingExists = parkingExists;
            ParkingSpaces = parkingSpaces;
            _rentalScore = rentalScore;
        }

        /// <summary>The ski school item is on the checklist.</summary>
        public bool SkiSchoolExists { get; }

        /// <summary>The first-aid item is on the checklist.</summary>
        public bool FirstAidExists { get; }

        public int SkiSchools { get; }

        public int Instructors { get; }

        /// <summary>A medical centre or rescue station is built.</summary>
        public bool FirstAid { get; }

        /// <summary>The rental item is part of the beginner and novice checklist (retail exists in the game).</summary>
        public bool RentalExists { get; }

        public bool Rental { get; }

        /// <summary>
        /// The rental item (game-play-ski-rental-and-shop design §6): 100 with a rental within 300 m of a ski school or
        /// ski garden (or any rental when there is neither), 50 with rentals none of which is near, 0 without a rental.
        /// </summary>
        public float RentalScore => _rentalScore ?? (Rental ? 100f : 0f);

        public bool ParkingExists { get; }

        public int ParkingSpaces { get; }

        /// <summary>The toilets item is on the checklist (game-play-guest-amenities design §8).</summary>
        public bool ToiletsExist { get; }

        /// <summary>100 × lift bases and slope end zones with a toilet or venue within 300 m ÷ all of them; 0 without any.</summary>
        public float ToiletsScore { get; }

        /// <summary>The lockers item is on the checklist (left out while <see cref="DayVisitorPeak"/> is 0).</summary>
        public bool LockersExist { get; }

        /// <summary>Lockers in every built locker room.</summary>
        public int Lockers { get; }

        /// <summary>The day-visitor peak the lockers are measured against (30 % of it should find a locker).</summary>
        public float DayVisitorPeak { get; }

        /// <summary>Whether the lockers item counts: it exists and there are day visitors to judge it by.</summary>
        /// <summary>
        /// The share (0–100) of beds and parking spaces near a lift base or a shuttle line to one (game-play-parking-roads-shuttle
        /// design D8); null leaves the item out (no beds and no spaces).
        /// </summary>
        public float? LiftAccess { get; }

        public bool LockersCount => LockersExist && DayVisitorPeak > 0f;

        /// <summary>The items on the checklist for every skill (ski school, first aid, parking); rental is extra for beginners and novices.</summary>
        public int CommonItems => (SkiSchoolExists ? 1 : 0) + (FirstAidExists ? 1 : 0) + (ParkingExists ? 1 : 0) + (ToiletsExist ? 1 : 0)
                                  + (LockersCount ? 1 : 0) + (LiftAccess.HasValue ? 1 : 0);

        /// <summary>
        /// This checklist with only the items whose feature is available (design §7): ski school (ski school), first aid
        /// (rescue station or medical centre), parking (parking lot) and rental (ski rental). Null keeps every item.
        /// </summary>
        public ServiceChecklist Within(IFeatureAvailability features) => features == null
            ? this
            : new ServiceChecklist(SkiSchools, Instructors, FirstAid,
                RentalExists && features.IsAvailable(Features.Rental), Rental,
                ParkingExists && features.IsAvailable(Features.ParkingLot), ParkingSpaces, _rentalScore,
                SkiSchoolExists && features.IsAvailable(Features.SkiSchool),
                FirstAidExists && features.AnyAvailable(Features.FirstAid),
                ToiletsExist && features.IsAvailable(Features.Toilets), ToiletsScore,
                LockersExist && features.IsAvailable(Features.Lockers), Lockers, DayVisitorPeak, LiftAccess);
    }

    /// <summary>The toilets and lockers items' inputs (game-play-guest-amenities design §8).</summary>
    public interface IAmenityChecklistSource
    {
        /// <summary>0–100: the share of lift bases and slope end zones with a toilet or venue within 300 m.</summary>
        float ToiletCoveragePercent { get; }

        /// <summary>Lockers in every built locker room.</summary>
        int Lockers { get; }

        /// <summary>The day-visitor peak (today's day visitors).</summary>
        float DayVisitorPeak { get; }
    }

    /// <summary>Where Services reads its checklist.</summary>
    public interface IServiceSource
    {
        ServiceChecklist Checklist();
    }

    /// <summary>
    /// The session's ski schools (and instructors), first-aid buildings (medical centre, rescue station), rentals and
    /// parking lots (their visitor capacity as the parking spaces; game-visitor-park-evaluation task 3.4).
    /// </summary>
    public sealed class SessionServiceSource : IServiceSource
    {
        /// <summary>How near a rental must stand to a ski school or ski garden to score 100 (metres, straight line).</summary>
        public const float RentalNearM = 300f;

        private readonly SkiSchoolRegistry _schools;
        private readonly ServiceBuildingRegistry _buildings;
        private readonly SkiGardenRegistry _gardens;
        private readonly Mogul.Simulation.Services.Retail.RetailRegistry _retail;
        private readonly Mogul.Simulation.Visitors.ParkingLotRegistry _parking;
        private readonly IAmenityChecklistSource _amenities;

        public SessionServiceSource(SkiSchoolRegistry schools, ServiceBuildingRegistry buildings, SkiGardenRegistry gardens = null,
            Mogul.Simulation.Services.Retail.RetailRegistry retail = null, Mogul.Simulation.Visitors.ParkingLotRegistry parking = null,
            IAmenityChecklistSource amenities = null)
        {
            _amenities = amenities;
            _schools = schools;
            _buildings = buildings;
            _gardens = gardens;
            _retail = retail;
            _parking = parking;
        }

        /// <summary>The Lift access item (null: left out), from the session.</summary>
        public System.Func<float?> LiftAccess { get; set; }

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

            var parkingExists = _parking != null;
            var spaces = _parking?.TotalCapacity ?? 0;
            var a = _amenities;
            if (_retail == null)
            {
                return new ServiceChecklist(_schools.Count, instructors, firstAid, parkingExists: parkingExists, parkingSpaces: spaces,
                    toiletsExist: a != null, toiletsScore: a?.ToiletCoveragePercent ?? 0f, lockersExist: a != null, lockers: a?.Lockers ?? 0,
                    dayVisitorPeak: a?.DayVisitorPeak ?? 0f, liftAccess: LiftAccess?.Invoke());
            }

            var rental = RentalScore();
            return new ServiceChecklist(_schools.Count, instructors, firstAid, true, rental >= 100f, parkingExists, spaces, rental,
                toiletsExist: a != null, toiletsScore: a?.ToiletCoveragePercent ?? 0f, lockersExist: a != null, lockers: a?.Lockers ?? 0,
                dayVisitorPeak: a?.DayVisitorPeak ?? 0f, liftAccess: LiftAccess?.Invoke());
        }

        private float RentalScore()
        {
            var rentals = 0;
            var near = false;
            var anchors = _schools.Count + (_gardens?.Count ?? 0);
            foreach (var r in _retail.All)
            {
                if (r.Design.Kind != Mogul.Simulation.Services.Retail.RetailKind.Rental)
                {
                    continue;
                }

                rentals++;
                foreach (var school in _schools.All)
                {
                    near |= Unity.Mathematics.math.distance(r.Centre, school.Centre) <= RentalNearM;
                }

                if (_gardens != null)
                {
                    foreach (var garden in _gardens.All)
                    {
                        near |= Unity.Mathematics.math.distance(r.Centre, garden.Centre) <= RentalNearM;
                    }
                }
            }

            return rentals == 0 ? 0f : near || anchors == 0 ? 100f : 50f;
        }
    }

    /// <summary>
    /// Services (resort-value.md §3): the mean of the checklist items whose systems exist and whose features are
    /// available (design §7). Ski school 100 with instructors, 50 without, 0 when none is built; first aid 100 when
    /// built; rental (beginners and novices only) 100 / 50 / 0; parking as the ratio curve of spaces ÷ D. Without any
    /// item, Services is not available.
    /// </summary>
    public sealed class ServicesProvider : IResortFactorProvider
    {
        private readonly IServiceSource _source;
        private ServiceChecklist _list;
        private float _score;
        private float _beginnerScore;
        private float _lowestOther;
        private float _parkingScore = 100f;
        private float _demand;

        private readonly IFeatureAvailability _features;

        /// <param name="features">The game's available features; null treats every feature as available.</param>
        public ServicesProvider(IServiceSource source, IFeatureAvailability features = null)
        {
            _source = source;
            _features = features;
        }

        public ResortFactor Factor => ResortFactor.Services;

        /// <summary>
        /// The services exist and the checklist has at least one item whose feature is available (ski school, first
        /// aid, parking, rental); a checklist with zero items leaves Services out.
        /// </summary>
        public bool IsAvailable
        {
            get
            {
                if (_source == null || !FeatureGate.Any(_features, Features.ServiceChecklist))
                {
                    return false;
                }

                var list = _source.Checklist().Within(_features);
                return list.CommonItems > 0 || list.RentalExists;
            }
        }

        /// <summary>The checklist of the last calculation, with only the available items.</summary>
        public ServiceChecklist Checklist => _list;

        public void Prepare(in FactorContext context)
        {
            _list = _source.Checklist().Within(_features);
            var sum = 0f;
            var items = 0;
            _lowestOther = 100f;
            if (_list.SkiSchoolExists)
            {
                var school = _list.SkiSchools == 0 ? 0f : _list.Instructors > 0 ? 100f : 50f;
                sum += school;
                items++;
                _lowestOther = System.Math.Min(_lowestOther, school);
            }

            if (_list.FirstAidExists)
            {
                var firstAid = _list.FirstAid ? 100f : 0f;
                sum += firstAid;
                items++;
                _lowestOther = System.Math.Min(_lowestOther, firstAid);
            }

            _demand = context.PeakDemand;
            _parkingScore = 100f;
            if (_list.ParkingExists)
            {
                var demand = context.PeakDemand;
                var parking = PiecewiseLinear.Score(context.Tuning.RatioCurve, demand > 0f ? _list.ParkingSpaces / demand : 0f);
                _parkingScore = parking;
                sum += parking;
                items++;
                _lowestOther = System.Math.Min(_lowestOther, parking);
            }

            _toiletsScore = _list.ToiletsScore;
            if (_list.ToiletsExist)
            {
                sum += _toiletsScore;
                items++;
            }

            _lockersScore = 100f;
            if (_list.LockersCount)
            {
                _lockersScore = PiecewiseLinear.Score(context.Tuning.RatioCurve, _list.Lockers / (_list.DayVisitorPeak * LockerShareOfPeak));
                sum += _lockersScore;
                items++;
            }

            _liftAccessScore = 100f;
            if (_list.LiftAccess.HasValue)
            {
                _liftAccessScore = _list.LiftAccess.Value;
                sum += _liftAccessScore;
                items++;
            }

            _beginnerScore = _list.RentalExists ? PiecewiseLinear.ClampScore((sum + _list.RentalScore) / (items + 1)) : items > 0 ? sum / items : 0f;

            // Only the rental is on the checklist (every other item locked): the other skills have nothing to judge by,
            // so they take the rental score as well rather than an arbitrary number.
            _score = items > 0 ? PiecewiseLinear.ClampScore(sum / items) : _beginnerScore;
        }

        public float Score(in VisitorSegment segment) => UsesRental(segment.Skill) ? _beginnerScore : _score;

        /// <summary>The share of the day-visitor peak that should find a locker.</summary>
        public const float LockerShareOfPeak = 0.3f;

        private float _toiletsScore = 100f;
        private float _lockersScore = 100f;

        /// <summary>The toilets item of the last calculation (100 when it is not on the checklist).</summary>
        public float ToiletsScore => _list.ToiletsExist ? _toiletsScore : 100f;

        /// <summary>The lockers item of the last calculation (100 when it is not on the checklist).</summary>
        public float LockersScore => _list.LockersCount ? _lockersScore : 100f;

        private float _liftAccessScore = 100f;

        /// <summary>The Lift access item (100 when it is left out).</summary>
        public float LiftAccessScore => _list.LiftAccess.HasValue ? _liftAccessScore : 100f;

        /// <summary>
        /// "No toilets near the slopes" or "Not enough lockers" when that item is below 100 and the lowest Services item
        /// of the segment (the rental counted for beginners and novices); null otherwise (design §8).
        /// </summary>
        public string AmenityReason(SkillProfile skill)
        {
            var others = _lowestOther;
            if (_list.RentalExists && UsesRental(skill))
            {
                others = System.Math.Min(others, _list.RentalScore);
            }

            var toilets = ToiletsScore;
            var lockers = LockersScore;
            var access = LiftAccessScore;
            if (access < 100f && access <= others && access <= toilets && access <= lockers)
            {
                return "Homes are far from the lifts";
            }
            if (toilets < 100f && toilets <= others && toilets <= lockers)
            {
                return "No toilets near the slopes";
            }

            return lockers < 100f && lockers <= others && lockers < toilets ? "Not enough lockers" : null;
        }

        /// <summary>Beginners and novices count the rental item; the other skills do not.</summary>
        public static bool UsesRental(SkillProfile skill) => skill == SkillProfile.Beginner || skill == SkillProfile.Novice;

        /// <summary>
        /// The reason text naming the rental when it is the lowest Services item of a beginner or novice segment; null
        /// otherwise (design §6).
        /// </summary>
        public string RentalReason(SkillProfile skill)
        {
            if (!_list.RentalExists || !UsesRental(skill) || _list.RentalScore >= 100f || _list.RentalScore >= _lowestOther)
            {
                return null;
            }

            return _list.RentalScore <= 0f ? "No ski rental for beginners" : "The ski rental is far from the ski school";
        }

        /// <summary>
        /// The available checklist items that are not fully met for <paramref name="skill"/>, such as "ski school, first
        /// aid"; every available item when none is missing. Locked items are never named (design §8).
        /// </summary>
        public string MissingItemsText(SkillProfile skill)
        {
            var missing = new System.Collections.Generic.List<string>(4);
            var all = new System.Collections.Generic.List<string>(4);
            if (_list.SkiSchoolExists)
            {
                all.Add("ski school");
                if (_list.SkiSchools == 0 || _list.Instructors == 0)
                {
                    missing.Add("ski school");
                }
            }

            if (_list.FirstAidExists)
            {
                all.Add("first aid");
                if (!_list.FirstAid)
                {
                    missing.Add("first aid");
                }
            }

            if (_list.ParkingExists)
            {
                all.Add("parking");
                if (_parkingScore < 100f)
                {
                    missing.Add("parking");
                }
            }

            if (_list.ToiletsExist)
            {
                all.Add("toilets");
                if (ToiletsScore < 100f)
                {
                    missing.Add("toilets");
                }
            }

            if (_list.LockersCount)
            {
                all.Add("lockers");
                if (LockersScore < 100f)
                {
                    missing.Add("lockers");
                }
            }

            if (_list.RentalExists && UsesRental(skill))
            {
                all.Add("ski rental");
                if (_list.RentalScore < 100f)
                {
                    missing.Add("ski rental");
                }
            }

            return string.Join(", ", missing.Count > 0 ? missing : all);
        }

        public string Describe()
        {
            var text = new System.Text.StringBuilder();
            var build = new System.Collections.Generic.List<string>(4);
            if (_list.SkiSchoolExists)
            {
                text.Append("Ski school: ").Append(_list.SkiSchools == 0 ? "none" : _list.Instructors > 0 ? "open with " + _list.Instructors + " instructor(s)" : "built, no instructors").Append(". ");
                if (_list.SkiSchools == 0 || _list.Instructors == 0)
                {
                    build.Add("a ski school with instructors");
                }
            }

            if (_list.FirstAidExists)
            {
                text.Append("First aid: ").Append(_list.FirstAid ? "yes" : "none").Append(". ");
                if (!_list.FirstAid)
                {
                    var rescue = FeatureGate.Is(_features, Features.RescueStation);
                    var medical = FeatureGate.Is(_features, Features.MedicalCentre);
                    build.Add(rescue && medical ? "a medical centre or rescue station" : medical ? "a medical centre" : "a rescue station");
                }
            }

            if (_list.ParkingExists)
            {
                text.Append(string.Format(CultureInfo.InvariantCulture, "Parking: {0} spaces for an expected {1:0} visitors. ", _list.ParkingSpaces, _demand));
                if (_parkingScore < 100f)
                {
                    build.Add("more parking lots");
                }
            }

            if (_list.RentalExists)
            {
                text.Append(_list.RentalScore >= 100f ? "Ski rental: near the ski school (beginners and novices). "
                    : _list.RentalScore > 0f ? "Ski rental: far from the ski school (beginners and novices). "
                    : "Ski rental: none (beginners and novices). ");
                if (_list.RentalScore < 100f)
                {
                    build.Add("a ski rental near the ski school");
                }
            }

            if (_list.ToiletsExist)
            {
                text.Append(string.Format(CultureInfo.InvariantCulture, "Toilets: {0:0} % of lift bases and slope ends have one within 300 m. ", _list.ToiletsScore));
                if (ToiletsScore < 100f)
                {
                    build.Add("toilet blocks near lift bases and slope ends");
                }
            }

            if (_list.LockersCount)
            {
                text.Append(string.Format(CultureInfo.InvariantCulture, "Lockers: {0} for an expected {1:0} day visitors. ", _list.Lockers, _list.DayVisitorPeak));
                if (LockersScore < 100f)
                {
                    build.Add("more locker rooms");
                }
            }

            text.Append("Beginners and novices care most.");
            if (build.Count > 0)
            {
                text.Append(" Build ").Append(Join(build)).Append(" to raise the score.");
            }

            return text.ToString();
        }

        /// <summary>"a, b and c".</summary>
        internal static string Join(System.Collections.Generic.IReadOnlyList<string> items) => items.Count <= 1
            ? (items.Count == 1 ? items[0] : string.Empty)
            : string.Join(", ", System.Linq.Enumerable.Take(items, items.Count - 1)) + " and " + items[items.Count - 1];
    }
}
