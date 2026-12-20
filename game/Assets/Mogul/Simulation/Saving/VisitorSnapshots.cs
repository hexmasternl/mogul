using System.Collections.Generic;

namespace Mogul.Simulation.Saving
{
    /// <summary>A parking lot (format 10, game-play-visitor-spawning).</summary>
    public sealed class ParkingLotSnapshot
    {
        public int Id;
        public Vec2 Centre = new Vec2();
        public float YawDegrees;

        /// <summary>Side lengths (format 35); null in older saves, which load as 40 × 25 m.</summary>
        public Vec2 Size;

        /// <summary>
        /// The lot type id (format 37, game-play-parking-lot-upgrade); null in older saves, which load as a Large parking lot
        /// when a side is over 60 m, otherwise as a Parking lot.
        /// </summary>
        public string Type;
    }

    /// <summary>
    /// The visitor simulation (format 10): visitors, groups, queues, the price book, refusal rings, income and the
    /// stuck places. Its two random streams go in <see cref="RandomSnapshot.Streams"/> as "visitor-generator" and
    /// "visitor-agents". Network node and edge indices are kept: the network is rebuilt the same way from the saved
    /// lifts, slopes and buildings.
    /// </summary>
    public sealed class VisitorsSnapshot
    {
        public long NextNotificationId = 2_000_000;

        /// <summary>Rentals and shops (format 18, game-play-ski-rental-and-shop); defaults in older saves.</summary>
        public RetailVisitsSnapshot Retail = new RetailVisitsSnapshot();

        /// <summary>Lessons (format 26, game-play-ski-school-lessons); null in an older save (default prices, no sessions).</summary>
        public LessonsSnapshot Lessons;

        /// <summary>Pass lines, toilets and lockers (format 27, game-play-guest-amenities); null in an older save.</summary>
        public AmenityVisitsSnapshot Amenities;

        /// <summary>The guest reviews in write order, oldest first (format 28, game-play-guest-reviews); empty in an older save.</summary>
        public List<ReviewSnapshot> Reviews = new List<ReviewSnapshot>();
        public int StuckToday;

        /// <summary>Today's minor and moderate injuries (format 46, game-play-ski-patrol-rescue); 0 in an older save.</summary>
        public int MinorInjuriesToday;
        public int ModerateInjuriesToday;
        public long StatsDay = -1;

        /// <summary>Day visitors turned away today (cars that found no bay; format 36, game-play-main-road-cars).</summary>
        public int TurnedAwayToday;

        /// <summary>The day <see cref="TurnedAwayToday"/> counts (-1: none yet).</summary>
        public long TurnedAwayDay = -1;

        /// <summary>Motion seconds moved so far (format 13): the clock of carriers on lifts without a model.</summary>
        public double MotionSeconds;
        public List<VisitorGroupSnapshot> Groups = new List<VisitorGroupSnapshot>();
        public List<VisitorSnapshot> Visitors = new List<VisitorSnapshot>();
        public List<LiftQueueSnapshot> Queues = new List<LiftQueueSnapshot>();
        public List<NightlyPriceSnapshot> Prices = new List<NightlyPriceSnapshot>();
        public List<RefusalSnapshot> Refusals = new List<RefusalSnapshot>();
        public VisitorIncomeSnapshot Income = new VisitorIncomeSnapshot();
        public List<StuckPlaceSnapshot> Stuck = new List<StuckPlaceSnapshot>();

        /// <summary>The season opening (format 11); from format 12 an older save gets one by migration when it was open.</summary>
        public SeasonOpeningSnapshot Opening;

        /// <summary>Whether the player has opened the resort to the public (format 12, game-play-open-to-public).</summary>
        public bool OpenToPublic;

        /// <summary>The local day index of the last generation run, -1 before the first (format 12).</summary>
        public long LastGeneratedDay = -1;

        /// <summary>The lifts' wait statistics (format 14, game-play-lift-queues); null in an older save (empty statistics).</summary>
        public LiftQueueStatsSnapshot QueueStats;
    }

    /// <summary>Peak waits, long-queue timers and warnings per lift, and the day's measured waits (format 14).</summary>
    public sealed class LiftQueueStatsSnapshot
    {
        public double TodayWaitSeconds;
        public int TodayBoardings;
        public double YesterdayWaitSeconds;
        public int YesterdayBoardings;
        public bool HasYesterday;
        public List<LiftWaitSnapshot> Lifts = new List<LiftWaitSnapshot>();
    }

    public sealed class LiftWaitSnapshot
    {
        public int LiftId;
        public int PeakToday;

        /// <summary>Game time the current long-queue spell began; NaN outside a spell.</summary>
        public double SpellStart = double.NaN;
        public bool Warned;
    }

    /// <summary>When the resort opened for the season (format 11, game-play-resort-opening).</summary>
    public sealed class SeasonOpeningSnapshot
    {
        public int SeasonYear;
        public bool Open;
        public long OpeningDay = -1;
        public int GuaranteeDaysLeft;
        public bool Announced = true;
    }

    public sealed class VisitorGroupSnapshot
    {
        public int Id;
        public string Kind = "";
        public string HomeKind = "";
        public int HomeId;
        public long StayStartDay;
        public int StayDays;
        public double ArriveAt;
        public double GoOutAt;
        public double LeaveAt;
        public int NightlyPriceTaler;

        /// <summary>
        /// The stay group's budget (format 21, game-play-chalets-guesthouses-hostels); empty for day visitors and in older
        /// saves, whose stay groups get it from their home's mix and group id on load.
        /// </summary>
        public string Budget = "";

        public float Tolerance;
        public bool HasArrived;
        public long EveningPlannedDay;

        /// <summary>A member was moderately injured: the stay ends early (format 46).</summary>
        public bool EndsStayEarly;

        /// <summary>The last day a day group decided about a venue stop (format 40); −1 when none.</summary>
        public long VenueStopDay = -1;
        public long MorningPlannedDay;
    }

    public sealed class VisitorSnapshot
    {
        public int Id;
        public int GroupId;
        public string Sex = "";
        public string Sport = "";
        public string Skill = "";
        public ulong AppearanceSeed;
        public bool Rental;
        public int[] Passes = new int[0];
        public long PassesPaidTaler;
        public string State = "";
        public Vec2 Position = new Vec2();
        public int Node;
        public int Edge;
        public float Along;

        /// <summary>The rider's lift and carrier (format 13, game-play-real-time-motion); −1 when not on a carrier.</summary>
        public int LiftId = -1;
        public int Carrier = -1;
        public float Offset;
        public Vec2 WalkTarget = new Vec2();
        public int WalkPurpose;
        public int[] Route = new int[0];
        public double WaitUntil;

        /// <summary>The motion clock when the visitor joined their lift queue (format 14, game-play-lift-queues).</summary>
        public double QueuedAt;
        public double NoWaySince;
        public int VenuesLeft;
        public int VenueId;

        /// <summary>Venue stop kind, visits today, last lunch day and the slope a stop left (format 40, game-play-food-drink-catalogue-expansion).</summary>
        public int VenueStop;
        public int VenueVisitsToday;
        public long LunchDay = -1;
        public int StopSlopeId = -1;

        /// <summary>Retail visit (format 18, game-play-ski-rental-and-shop): building, phase, line join time, rented-until and went-without days.</summary>
        public int RetailId = -1;
        public int RetailPhase;
        public double RetailSince;
        public long RentedUntilDay = -1;
        public long WentWithoutDay = -1;
        public long ShopDay = -1;
        public int ShopSale;

        /// <summary>Mood, patience, the latest thoughts and spending (format 25, game-play-visitor-inspect); −1 in an older save (the start mood and a patience drawn from the visitor id).</summary>
        public int Patience = -1;
        public float Mood = -1f;
        public List<ThoughtSnapshot> Thoughts = new List<ThoughtSnapshot>();
        public long SpentToday;
        public long SpentStay;

        /// <summary>Skill points and lesson state (format 26, game-play-ski-school-lessons); −1 / "" in an older save (the band's middle, a drawn type).</summary>
        public int SkillPoints = -1;
        public string Lesson = "";
        public bool LessonsRefused;
        public long LessonDay = -1;
        public long LessonFullDay = -1;
        public int LessonSchool = -1;
        public int LessonSlot;
        public string LessonPhase = "";

        /// <summary>
        /// Passes, comfort, toilets and lockers (format 27, game-play-guest-amenities). <see cref="PassUntilDay"/> is
        /// <see cref="long.MinValue"/> in an older save: the visitor paid on arrival, so their passes cover their stay.
        /// </summary>
        public long PassUntilDay = long.MinValue;
        public long WentWithoutPassDay = -1;

        /// <summary>A local season-pass holder (format 33, game-play-lift-pass-types-periods; older saves: false).</summary>
        public bool IsSeasonHolder;
        public string SalesKind = "";
        public int SalesId;
        public int SalesPhase;
        public double SalesSince;
        public float Comfort = -1f;
        public float ComfortDropPerHour;
        public string ToiletKind = "";
        public int ToiletId;
        public int ToiletPhase;
        public double ToiletSince;
        public long DayEndedDay = -1;

        /// <summary>The injury, the pending one and its point, the slope lain on, the medical centre and the treatment end (format 46).</summary>
        public string Injury = "";
        public string PendingInjury = "";
        public float InjuryAt = -1f;
        public int InjurySlopeId = -1;
        public int ClinicId = -1;
        public double TreatmentUntil;
        public int LockerRoom = -1;
        public long LockerDay = -1;

        /// <summary>Day ratings of this visit, oldest first (format 28, game-play-guest-reviews); empty in an older save.</summary>
        public List<float> DayRatings = new List<float>();

        public long LastRatedDay = -1;

        /// <summary>The visit tally: one entry per topic with a moment (format 28).</summary>
        public List<TallySnapshot> Tally = new List<TallySnapshot>();
    }

    /// <summary>One topic of a visitor's visit tally (format 28).</summary>
    public sealed class TallySnapshot
    {
        public string Topic = "";
        public float PosSum;
        public float NegSum;
        public int Count;
        public string PlaceKind = "";
        public long PlaceId;
        public float PlaceAbs;
    }

    /// <summary>One guest review (format 28, game-play-guest-reviews).</summary>
    public sealed class ReviewSnapshot
    {
        public string WriterName = "";
        public string Skill = "";
        public string Budget = "";
        public string Kind = "";
        public int Days;
        public int Stars;
        public double Rating;
        public string Text = "";
        public bool HasTopic;
        public string Topic = "";
        public string PlaceKind = "";
        public long PlaceId;
        public string PlaceName = "";
        public long Time;
    }

    /// <summary>The visitors' amenity state (format 27): pass lines and figures, toilet lines and visits, the locker price.</summary>
    public sealed class AmenityVisitsSnapshot
    {
        public long PassDay = -1;
        public List<AmenityLineSnapshot> PassLines = new List<AmenityLineSnapshot>();
        public List<PassFiguresSnapshot> PassFigures = new List<PassFiguresSnapshot>();
        public long ToiletDay = -1;
        public List<AmenityLineSnapshot> ToiletLines = new List<AmenityLineSnapshot>();
        public List<RetailCountSnapshot> ToiletVisits = new List<RetailCountSnapshot>();
        public int LockerPrice = 5;

        /// <summary>Passes sold per pass type today and this season (format 33; older saves: null, no counts).</summary>
        public PassCountsSnapshot PassCounts;

        /// <summary>This season's season pass sale (format 33; older saves: null, the sale still to come).</summary>
        public SeasonPassesSnapshot SeasonPasses;
    }

    /// <summary>A line at a sales point or toilet: its structure, serving credit and visitors in order.</summary>
    public sealed class AmenityLineSnapshot
    {
        public string Kind = "";
        public int Id;
        public double Credit;
        public int[] Visitors = new int[0];
    }

    /// <summary>One sales point's figures and the day its queue warning was last raised (−1: never).</summary>
    public sealed class PassFiguresSnapshot
    {
        public string Kind = "";
        public int Id;
        public int ServedToday;
        public int GaveUpToday;
        public double WaitSecondsToday;
        public int ServedSeason;
        public long TalerSeason;
        public long WarnedDay = -1;
    }

    /// <summary>Income of one structure today and this season (format 27: lift passes per sales point, lockers per room).</summary>
    public sealed class StructureIncomeSnapshot
    {
        public string Kind = "";
        public int Id;
        public long Today;
        public long Season;

        /// <summary>Venues only (format 40): paid visits today.</summary>
        public int Guests;
    }

    /// <summary>Lessons (format 26, game-play-ski-school-lessons design §9): prices, today's sessions, figures and warning records.</summary>
    public sealed class LessonsSnapshot
    {
        public int KidsGroupPrice = 45;
        public int AdultGroupPrice = 55;
        public int PrivatePrice = 160;
        public long LessonDay = -1;
        public List<LessonSessionSnapshot> Sessions = new List<LessonSessionSnapshot>();
        public List<LessonFiguresSnapshot> Figures = new List<LessonFiguresSnapshot>();
        public List<LessonRecordSnapshot> Records = new List<LessonRecordSnapshot>();
        public long PriceWarnedDay = -1;
        public long FullWarnedDay = -1;
    }

    public sealed class LessonSessionSnapshot
    {
        public int SchoolId;
        public long Day;
        public int Slot;
        public bool Started;
        public bool Ended;
        public List<LessonGroupSnapshot> Groups = new List<LessonGroupSnapshot>();
    }

    public sealed class LessonGroupSnapshot
    {
        public int Instructor;
        public string Type = "";
        public int[] Pupils = new int[0];
        public int LoopLift = -1;
        public string Hardest = "";
        public string Pace = "";
        public bool Started;
        public int LeadNode = -1;
        public int LeadEdge = -1;
    }

    public sealed class LessonFiguresSnapshot
    {
        public int SchoolId;
        public int Pupils;
        public int RefusedPrice;
        public int RefusedFull;
        public long IncomeTaler;
    }

    public sealed class LessonRecordSnapshot
    {
        public long Day;
        public int SchoolId;

        /// <summary>"" booked, otherwise the refusal reason.</summary>
        public string Refusal = "";
    }

    public sealed class ThoughtSnapshot
    {
        public long Time;
        public string Kind = "";
        public string SubjectKind = "";
        public long SubjectId;
        public int Value;
        public bool Positive;
    }

    public sealed class LiftQueueSnapshot
    {
        public int LiftId;
        public int[] Visitors = new int[0];
    }

    public sealed class NightlyPriceSnapshot
    {
        public string Kind = "";
        public int Id;
        public int PriceTaler;
    }

    public sealed class RefusalSnapshot
    {
        public string Kind = "";
        public int Id;
        public long[] Days = new long[0];
        public long WarnedDay;
        public int WarnedPrice;
    }

    public sealed class VisitorIncomeSnapshot
    {
        public long Day = -1;
        public long AccommodationToday;
        public long AccommodationSeason;
        public long LiftPassToday;
        public long LiftPassSeason;
        public List<StructureTalerSnapshot> ByAccommodationToday = new List<StructureTalerSnapshot>();
        public List<StructureTalerSnapshot> ByAccommodationSeason = new List<StructureTalerSnapshot>();

        /// <summary>Rental and shop income (format 18, game-play-ski-rental-and-shop); 0 in older saves.</summary>
        public long RentalToday;
        public long RentalSeason;
        public long ShopToday;
        public long ShopSeason;

        /// <summary>Income per retail building: Taler is today, Season this season.</summary>
        public List<RetailIncomeSnapshot> ByRetail = new List<RetailIncomeSnapshot>();

        /// <summary>Lesson income (format 26, game-play-ski-school-lessons) in total and per ski school; 0 in older saves.</summary>
        public long SkiSchoolToday;
        public long SkiSchoolSeason;
        public List<RetailIncomeSnapshot> BySchool = new List<RetailIncomeSnapshot>();

        /// <summary>Lift passes per sales point and locker income (format 27, game-play-guest-amenities); empty / 0 in older saves.</summary>
        public List<StructureIncomeSnapshot> BySalesPoint = new List<StructureIncomeSnapshot>();
        public long LockersToday;
        public long LockersSeason;
        public List<StructureIncomeSnapshot> ByLockerRoom = new List<StructureIncomeSnapshot>();

        /// <summary>Food and drink income in total and per venue (format 40, game-play-food-drink-catalogue-expansion); 0 / empty in older saves.</summary>
        public long FoodAndDrinkToday;
        public long FoodAndDrinkSeason;
        public List<StructureIncomeSnapshot> ByVenue = new List<StructureIncomeSnapshot>();
    }

    public sealed class StructureTalerSnapshot
    {
        public string Kind = "";
        public int Id;
        public long Taler;
    }

    /// <summary>One retail building's income today and this season (format 18).</summary>
    public sealed class RetailIncomeSnapshot
    {
        public int Id;
        public long Today;
        public long Season;
    }

    public sealed class StuckPlaceSnapshot
    {
        public long Key;
        public int Count;
    }
}

namespace Mogul.Simulation.Saving
{
    /// <summary>The visitors' retail state (format 18): rental price, lines, served counts and the price warning.</summary>
    public sealed class RetailVisitsSnapshot
    {
        public int RentalPrice = 25;
        public long ServedDay = -1;
        public List<RentalLineSnapshot> Lines = new List<RentalLineSnapshot>();
        public List<RetailCountSnapshot> ServedToday = new List<RetailCountSnapshot>();
        public List<RentalRecordSnapshot> WarningRecords = new List<RentalRecordSnapshot>();
        public long WarnedDay = -1;
        public int WarnedPrice = -1;
    }

    public sealed class RentalLineSnapshot
    {
        public int RentalId;
        public double Credit;
        public int[] Visitors = new int[0];
    }

    public sealed class RetailCountSnapshot
    {
        public int Id;
        public int Count;

        /// <summary>Shop sales today (visits that ended in a sale); 0 for rentals.</summary>
        public int Sales;
    }

    public sealed class RentalRecordSnapshot
    {
        public long Day;
        public int RentalId;
        public bool Refused;
    }
}

namespace Mogul.Simulation.Saving
{
    /// <summary>Passes sold per pass id today and this season, with the day and season they belong to (format 33).</summary>
    public sealed class PassCountsSnapshot
    {
        public long Day = -1;
        public int SeasonYear = -1;
        public System.Collections.Generic.SortedDictionary<string, int> Today = new System.Collections.Generic.SortedDictionary<string, int>(System.StringComparer.Ordinal);
        public System.Collections.Generic.SortedDictionary<string, int> Season = new System.Collections.Generic.SortedDictionary<string, int>(System.StringComparer.Ordinal);
    }

    /// <summary>The season pass sale: the season (−1: none yet), its day, the passes sold and their price (format 33).</summary>
    public sealed class SeasonPassesSnapshot
    {
        public int SeasonYear = -1;
        public long SaleDay = -1;
        public int Sold;
        public int PriceTaler;
    }
}
