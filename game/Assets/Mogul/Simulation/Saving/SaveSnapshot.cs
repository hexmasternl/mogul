using System.Collections.Generic;

namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// Everything a save holds (game-save-game design §1): a tree of plain records with public fields, so the JSON
    /// writer serialises them in declaration order without attributes on simulation types, and migrations work on
    /// data, not on live objects. <see cref="Session.GameSession.Capture"/> fills it; Presentation adds the snow and
    /// the camera view, which live outside the session.
    /// </summary>
    public sealed class SaveSnapshot
    {
        public MapRef Map = new MapRef();
        public ResortSnapshot Resort = new ResortSnapshot();
        public ClockSnapshot Clock = new ClockSnapshot();

        /// <summary>Format 4 (game-hud-time-of-day): the game date and time; the partial step is in <see cref="Clock"/>.</summary>
        public CalendarSnapshot Calendar = new CalendarSnapshot();
        public EconomySnapshot Economy = new EconomySnapshot();

        /// <summary>The next lift id the registry hands out (ids stay stable across a save and load).</summary>
        public int NextLiftId = 1;

        public List<TowLiftSnapshot> TowLifts = new List<TowLiftSnapshot>();
        public List<ChairLiftSnapshot> ChairLifts = new List<ChairLiftSnapshot>();
        public List<DetachableLiftSnapshot> DetachableLifts = new List<DetachableLiftSnapshot>();

        /// <summary>Built gondolas (format version 19; empty in older saves).</summary>
        public List<GondolaLiftSnapshot> GondolaLifts = new List<GondolaLiftSnapshot>();

        /// <summary>Built cable cars (format version 20; empty in older saves).</summary>
        public List<CableCarSnapshot> CableCars = new List<CableCarSnapshot>();

        /// <summary>Whether a summit lift was ever built in this game, so the first-summit-lift event is not raised again (format 20).</summary>
        public bool SummitReached;

        /// <summary>
        /// Each lift's fitted upgrades and the name a replaced lift keeps (format 22, game-play-lift-upgrades; older
        /// saves: none, except Weather covers on detachables that had covers).
        /// </summary>
        public List<LiftUpgradeSnapshot> LiftUpgrades = new List<LiftUpgradeSnapshot>();

        /// <summary>Lift works in progress, with a replacement's plan (format 22; older saves: none).</summary>
        public List<LiftWorksSnapshot> LiftWorks = new List<LiftWorksSnapshot>();

        /// <summary>
        /// The lift certificates, inspection bookings and history and the inspection stream's reminder year (format 23,
        /// game-play-lift-inspections; older saves: empty, and every lift is certified until the next 31 October on load).
        /// </summary>
        public InspectionSnapshot Inspections = new InspectionSnapshot();

        /// <summary>The finance records (format 24, game-play-finance-panel); null in older saves: empty records.</summary>
        public FinanceSnapshot Finance;

        /// <summary>The statistics history (format 38, game-play-statistics-panel); null in older saves: empty history.</summary>
        public StatisticsSnapshot Statistics;

        /// <summary>Build values, slopes emptying for demolition and the next ids (format 39, game-play-demolish-move-structures); null in older saves: no build values (price-list fallback), nothing emptying.</summary>
        public DemolitionSnapshot Demolition;

        /// <summary>The lifts emptying after closing or on a late restart, by id (format 41, game-play-lift-opening-hours); null in older saves: none emptying, the lift hours decide.</summary>
        public List<int> EmptyingLifts;

        /// <summary>The lifts closed by the player, by id (format 44, game-play-close-lift); null in older saves: no lift closed.</summary>
        public List<int> ClosedLifts;

        public List<ApartmentSnapshot> Apartments = new List<ApartmentSnapshot>();

        /// <summary>Built service buildings with their vehicles (format version 2; empty in a version-1 save).</summary>
        public List<ServiceBuildingSnapshot> ServiceBuildings = new List<ServiceBuildingSnapshot>();

        /// <summary>Built ski gardens (format version 3; empty in older saves).</summary>
        public List<SkiGardenSnapshot> SkiGardens = new List<SkiGardenSnapshot>();

        /// <summary>Built ski schools with their instructor counts (format version 3; empty in older saves).</summary>
        public List<SkiSchoolSnapshot> SkiSchools = new List<SkiSchoolSnapshot>();

        /// <summary>Built ski rentals and sports shops (format version 18; empty in older saves).</summary>
        public List<RetailSnapshot> Retail = new List<RetailSnapshot>();

        /// <summary>Built pass offices, locker rooms and toilet blocks (format version 27; empty in older saves).</summary>
        public List<AmenitySnapshot> Amenities = new List<AmenitySnapshot>();

        /// <summary>Built chalets, guesthouses and hostels (format version 21; empty in older saves).</summary>
        public List<LodgingSnapshot> Lodging = new List<LodgingSnapshot>();

        /// <summary>Each lift's condition, status and claim (format 6, game-play-lift-maintenance; empty in older saves: every lift at 100%).</summary>
        public List<LiftConditionSnapshot> LiftConditions = new List<LiftConditionSnapshot>();

        /// <summary>The employed mechanics (format 6; none in older saves).</summary>
        public List<MechanicSnapshot> Mechanics = new List<MechanicSnapshot>();

        /// <summary>Maintenance bookkeeping (format 6).</summary>
        public MaintenanceSnapshot Maintenance = new MaintenanceSnapshot();

        /// <summary>Reputation, its 7-night ring and the low-appeal counters (format 7, game-resort-value; older saves: 20, empty, zeros).</summary>
        public ResortValueSnapshot ResortValue = new ResortValueSnapshot();

        /// <summary>When each structure was built (format 8; older saves: none, shown as "Before records").</summary>
        public List<BuildDateSnapshot> BuildDates = new List<BuildDateSnapshot>();

        /// <summary>Hotels (format 8; layout and rotation from format 47).</summary>
        public List<HotelSnapshot> Hotels = new List<HotelSnapshot>();

        /// <summary>Restaurants, bars and dancings (format 8; there is no venue build tool yet).</summary>
        public List<VenueSnapshot> Venues = new List<VenueSnapshot>();

        /// <summary>Enabled options per apartment and hotel (format 8; older saves: none).</summary>
        public List<AccommodationOptionsSnapshot> AccommodationOptions = new List<AccommodationOptionsSnapshot>();

        /// <summary>Slope zones (format 9, game-play-slope-creator; older saves: none). Lift connections are derived on load.</summary>
        public List<SlopeZoneSnapshot> SlopeZones = new List<SlopeZoneSnapshot>();

        /// <summary>Slopes with their centre-line points and width (format 9; older saves: none). Segments are derived on load.</summary>
        public List<SlopeSnapshot> Slopes = new List<SlopeSnapshot>();

        /// <summary>Parking lots (format 10, game-play-visitor-spawning; older saves: none).</summary>
        public List<ParkingLotSnapshot> ParkingLots = new List<ParkingLotSnapshot>();

        /// <summary>The visitor simulation (format 10; older saves: no visitors and default prices).</summary>
        public VisitorsSnapshot Visitors = new VisitorsSnapshot();

        /// <summary>Research: budget, projects, queue, inventions and spending (format 15, game-play-research-panel; older saves: empty).</summary>
        public ResearchSnapshot Research = new ResearchSnapshot();

        /// <summary>Revealed areas, the daily skier record and the sent unlock notifications (format 16, game-play-area-unlocks; older saves: the start area only).</summary>
        public ProgressionSnapshot Progression = new ProgressionSnapshot();

        /// <summary>Milestone states and the daily visitor count (format 31, game-play-milestones; older saves: nothing completed).</summary>
        public MilestonesSnapshot Milestones = new MilestonesSnapshot();

        /// <summary>Achievement eligibility and counters (format 48, game-play-achievements; older saves: eligible, zero counts).</summary>
        public AchievementsSnapshot Achievements = new AchievementsSnapshot();

        /// <summary>Mode, difficulty and scenario state (format 49, game-play-new-game-setup; older saves: Career, Normal).</summary>
        public SetupSnapshot Setup = new SetupSnapshot();

        /// <summary>Slope grooming, groomer kinds and the night run (format 32, game-play-piste-grooming; older saves: null, migrated on restore).</summary>
        public GroomingSnapshot Grooming;

        /// <summary>The ski patrol, its rescues and the medical centres' day (format 46, game-play-ski-patrol-rescue; older saves: null, no patrol).</summary>
        public RescueSnapshot Rescue;

        /// <summary>Loans, debt state and collateral (format 34, game-play-bank-loans; older saves: null, migrated on restore).</summary>
        public BankSnapshot Bank;

        /// <summary>Roads, bus stops, shuttle lines and cars (format 35, game-play-parking-roads-shuttle; null in older saves).</summary>
        public InfrastructureSnapshot Infrastructure;

        /// <summary>The weather seed and the Top and Valley snow depths (format 17, game-play-weather; older saves: fixed seed, 114/64 cm).</summary>
        public WeatherSnapshot Weather = new WeatherSnapshot();

        public TerrainSnapshot Terrain = new TerrainSnapshot();
        public CoverSnapshot Cover = new CoverSnapshot();
        public SnowSnapshot Snow = new SnowSnapshot();
        public RandomSnapshot Random = new RandomSnapshot();
        public ViewSnapshot View = new ViewSnapshot();
    }

    /// <summary>A slope zone: centre and diameter (format 9), and the host of a junction zone (format 43).</summary>
    public sealed class SlopeZoneSnapshot
    {
        public int Id;
        public Vec2 Centre = new Vec2();
        public float Diameter;

        /// <summary>The slope a junction zone lies on; 0 (or absent, before format 43) for an ordinary zone (game-play-slope-merging).</summary>
        public int HostSlopeId;

        /// <summary>Metres along the host's run, from its official start, of a junction zone.</summary>
        public float HostDistance;
    }

    /// <summary>A slope: its zones, control points (start, bends, end), width and the colour it had when saved (format 9).</summary>
    public sealed class SlopeSnapshot
    {
        public int Id;
        public int StartZoneId;
        public int EndZoneId;
        public List<Vec2> ControlPoints = new List<Vec2>();
        public float Width;
        public string Colour = "";
    }

    /// <summary>Which base map the save was made on: its id and the CRC32 of its height file.</summary>
    public sealed class MapRef
    {
        public string Id = "";
        public uint HeightsCrc;
    }

    public sealed class ResortSnapshot
    {
        public string Name = "";
        public string Slug = "";
    }

    public sealed class ClockSnapshot
    {
        public long Steps;
        public float StepSeconds;

        /// <summary>Game time carried towards the next step (s).</summary>
        public double Accumulated;
    }

    /// <summary>The game calendar (game-hud-time-of-day design §8).</summary>
    public sealed class CalendarSnapshot
    {
        /// <summary>Whole game seconds since 1 November 2026, 00:00 standard time.</summary>
        public long GameSeconds = Mogul.Simulation.Time.GameClockSettings.NewGameSeconds;

        /// <summary>Tenths of a game second carried between steps, 0-9 (format 29; older saves: 0).</summary>
        public int RemainderTenths;
    }

    public sealed class EconomySnapshot
    {
        public long BalanceTaler;

        /// <summary>Lift pass prices by stable pass id (game-play-economy, version 5).</summary>
        public SortedDictionary<string, int> PassPrices = new SortedDictionary<string, int>();

        /// <summary>
        /// The lift-pass price period percentages keyed "low", "standard", "peak" (format 33,
        /// game-play-lift-pass-types-periods; an older save has none and loads with 100 % everywhere).
        /// </summary>
        public SortedDictionary<string, int> PricePeriodPercents = new SortedDictionary<string, int>();

        /// <summary>Running costs accrued since the last hourly booking, with the rounding remainder (Taler).</summary>
        public double AccruedRunningCostTaler;

        /// <summary>Game seconds since the last hourly running-cost booking.</summary>
        public long SecondsIntoHour;
    }

    public sealed class Vec2
    {
        public float X;
        public float Y;
    }

    /// <summary>A lift cable's drive (<c>CableDrive</c>) and the previous step's offset, for interpolation.</summary>
    public sealed class CableDriveSnapshot
    {
        public double CableOffset;
        public float Speed;
        public float TargetSpeed;
        public bool Running;
        public double PreviousOffset;
    }

    public sealed class OrientedRectSnapshot
    {
        public Vec2 Centre = new Vec2();
        public Vec2 AxisZ = new Vec2();
        public float HalfLength;
        public float HalfWidth;
    }

    public sealed class TowPoleSnapshot
    {
        public float DistanceAlong;
        public Vec2 Position = new Vec2();
        public float GroundAltitude;
        public float Height;
    }

    /// <summary>A tow line plan as it was built: restored as-is, without running the solver again (design §1).</summary>
    public sealed class TowPlanSnapshot
    {
        public string TypeId = "";
        public Vec2 Base = new Vec2();
        public Vec2 Top = new Vec2();
        public float BaseAltitude;
        public float TopAltitude;
        public float Length;
        public float SteepestGradientDeg;
        public List<TowPoleSnapshot> Poles = new List<TowPoleSnapshot>();
        public float MinClearance;
        public float MaxClearance;
        public OrientedRectSnapshot BaseFootprint = new OrientedRectSnapshot();
        public OrientedRectSnapshot TopFootprint = new OrientedRectSnapshot();
        public OrientedRectSnapshot Corridor = new OrientedRectSnapshot();
        public int[] ClearedTrees = new int[0];
        public float LoopLength;
    }

    public sealed class TowLiftSnapshot
    {
        public int Id;
        public TowPlanSnapshot Plan = new TowPlanSnapshot();
        public CableDriveSnapshot Drive = new CableDriveSnapshot();

        /// <summary>Which carriers have a rider, one bit per carrier (packed).</summary>
        public byte[] Ridden = new byte[0];
    }

    public sealed class ChairTowerSnapshot
    {
        public float DistanceAlong;
        public int Height;
        public int Head;
    }

    /// <summary>A chairlift's build inputs (its line) and running state; the cable path is built again from the line.</summary>
    public sealed class ChairLiftSnapshot
    {
        public int Id;
        public string TypeId = "";
        public Vec2 BaseGround = new Vec2();
        public Vec2 TopGround = new Vec2();
        public List<ChairTowerSnapshot> Towers = new List<ChairTowerSnapshot>();
        public CableDriveSnapshot Drive = new CableDriveSnapshot();
        public byte[] Riders = new byte[0];
    }

    public sealed class DetachableLiftSnapshot
    {
        public int Id;
        public string TypeId = "";
        public Vec2 BaseGround = new Vec2();
        public Vec2 TopGround = new Vec2();
        public List<ChairTowerSnapshot> Towers = new List<ChairTowerSnapshot>();
        public CableDriveSnapshot Drive = new CableDriveSnapshot();
        public double CableTravel;
        public double PreviousCableTravel;

        /// <summary>Whether the chairs have weather covers fitted (a player choice).</summary>
        public bool HasCovers;

        public byte[] Riders = new byte[0];

        /// <summary>Which chairs want their cover down, one bit per chair (packed).</summary>
        public byte[] WantsCover = new byte[0];
    }

    /// <summary>
    /// A gondola (format 19, game-play-gondola-lift design §7): its line (type, stations, mid-station, towers), the ground
    /// it occupies, its running state, set speed, cabin colour and swing, and the riders per cabin.
    /// </summary>
    public sealed class GondolaLiftSnapshot
    {
        public int Id;
        public string TypeId = "";
        public Vec2 BaseGround = new Vec2();
        public Vec2 TopGround = new Vec2();

        /// <summary>Whether it has a mid-station, at <see cref="MidStationAlong"/> metres along the line.</summary>
        public bool HasMidStation;

        public float MidStationAlong;
        public List<ChairTowerSnapshot> Towers = new List<ChairTowerSnapshot>();

        /// <summary>The station footprints and corridor it occupies.</summary>
        public List<OrientedRectSnapshot> Occupied = new List<OrientedRectSnapshot>();

        public CableDriveSnapshot Drive = new CableDriveSnapshot();
        public double CableTravel;
        public double PreviousCableTravel;
        public int CabinColour;
        public float SwingTheta;
        public float SwingOmega;

        /// <summary>The riders of the cabins that carry any.</summary>
        public List<GondolaRiderSnapshot> Riders = new List<GondolaRiderSnapshot>();
    }

    /// <summary>
    /// A cable car (format 20, game-play-cable-car design §10): its line (type, platforms, towers), the ground it
    /// occupies, the running state, line and trip speed, the phase and time within its trip cycle, the stop ramp, the
    /// swing and the riders per cabin (the riders themselves are the visitors riding it, saved with the visitors).
    /// </summary>
    public sealed class CableCarSnapshot
    {
        public int Id;
        public string TypeId = "";
        public Vec2 Base = new Vec2();
        public Vec2 Top = new Vec2();
        public List<CableCarTowerSnapshot> Towers = new List<CableCarTowerSnapshot>();
        public List<OrientedRectSnapshot> Occupied = new List<OrientedRectSnapshot>();
        public bool Running = true;

        /// <summary>0 dwell, 1 travel.</summary>
        public int Phase;

        public long Trip;
        public double TimeInPhase;
        public float LineSpeed;
        public float TripSpeed;
        public double ProfileStart;
        public double Progress;
        public double Speed;
        public bool Halted;
        public float[] Swing = new float[2];
        public float[] SwingRate = new float[2];

        /// <summary>Riders per cabin (A, B).</summary>
        public int[] Riders = new int[2];
    }

    public sealed class CableCarTowerSnapshot
    {
        public float Along;
        public int Height;
    }

    public sealed class GondolaRiderSnapshot
    {
        public int Cabin;
        public int Visitor;
        public int Destination;
        public bool Up;
    }

    public sealed class PoleSnapshot
    {
        public Vec2 LocalPosition = new Vec2();
        public Vec2 WorldPosition = new Vec2();
        public float GroundAltitude;
        public float Length;
        public bool Hidden;
    }

    public sealed class ApartmentSnapshot
    {
        public int Id;
        public string DesignId = "";
        public Vec2 Centre = new Vec2();
        public float YawDegrees;
        public float FloorAltitude;
        public List<PoleSnapshot> Poles = new List<PoleSnapshot>();
    }

    /// <summary>
    /// A built chalet, guesthouse or hostel as it was placed (format 21, game-play-chalets-guesthouses-hostels design §8);
    /// restored without running the placement check again. Its build date, options, nightly price, refusals and guests
    /// are saved per structure with the others.
    /// </summary>
    public sealed class LodgingSnapshot
    {
        public int Id;
        public string DesignId = "";
        public Vec2 Centre = new Vec2();
        public float YawDegrees;
        public float FloorAltitude;
        public List<PoleSnapshot> Poles = new List<PoleSnapshot>();
    }

    /// <summary>A built service building as it was placed; restored without running the placement check again.</summary>
    public sealed class ServiceBuildingSnapshot
    {
        public int Id;
        public string DesignId = "";
        public Vec2 Centre = new Vec2();
        public float YawDegrees;
        public float FloorAltitude;
        public List<ServiceVehicleSnapshot> Vehicles = new List<ServiceVehicleSnapshot>();
    }

    /// <summary>A built retail building (ski rental or sports shop) as it was placed (format 18, game-play-ski-rental-and-shop).</summary>
    public sealed class RetailSnapshot
    {
        public int Id;
        public string DesignId = "";
        public Vec2 Centre = new Vec2();
        public float YawDegrees;
        public float FloorAltitude;
    }

    /// <summary>A built amenity as it was placed (format 27, game-play-guest-amenities); its build date is in the build dates.</summary>
    public sealed class AmenitySnapshot
    {
        public int Id;
        public string DesignId = "";
        public Vec2 Centre = new Vec2();
        public float YawDegrees;
        public float FloorAltitude;
    }

    /// <summary>A built ski garden as it was placed; its netting and conveyor are laid on the terrain again on load.</summary>
    public sealed class SkiGardenSnapshot
    {
        public int Id;
        public Vec2 Centre = new Vec2();
        public float YawDegrees;
    }

    /// <summary>A built ski school as it was placed, with its instructor count; restored without running the placement check again.</summary>
    public sealed class SkiSchoolSnapshot
    {
        public int Id;
        public Vec2 Centre = new Vec2();
        public float YawDegrees;
        public float FloorAltitude;
        public int Instructors;
    }

    /// <summary>A vehicle of a service building: its game-wide id, its kind's stable id and its parking spot index.</summary>
    public sealed class ServiceVehicleSnapshot
    {
        public int Id;
        public string Kind = "";
        public int ParkingSpot;
    }

    /// <summary>
    /// The height field as differences from the base map (design §4): the 64 × 64-sample blocks that differ, each as
    /// int16 centimetres, plus the list of flatten operations (for information; the heights come from the blocks).
    /// </summary>
    public sealed class TerrainSnapshot
    {
        public const int BlockSize = 64;

        public List<TerrainBlockSnapshot> Blocks = new List<TerrainBlockSnapshot>();
        public List<FlattenSnapshot> Flattens = new List<FlattenSnapshot>();
    }

    public sealed class TerrainBlockSnapshot
    {
        /// <summary>Block column and row (block = 64 samples).</summary>
        public int BX;
        public int BY;

        /// <summary>Height differences in centimetres, row by row over the block's samples (clipped at the map edge).</summary>
        public short[] DeltaCm = new short[0];
    }

    public sealed class FlattenSnapshot
    {
        public Vec2 Centre = new Vec2();
        public float Side;
    }

    /// <summary>Removed cover: tree and rock indices, ascending.</summary>
    public sealed class CoverSnapshot
    {
        public int[] RemovedTrees = new int[0];
        public int[] RemovedRocks = new int[0];
    }

    public sealed class SnowSnapshot
    {
        public float NewSnowCm;
    }

    /// <summary>One lift's maintenance record (game-play-lift-maintenance design §8).</summary>
    public sealed class LiftConditionSnapshot
    {
        public int LiftId;
        public double Percent = 100.0;

        /// <summary>The <c>LiftStatus</c> name: Running, BrokenDown or ClosedForSafety.</summary>
        public string Status = "Running";
        public int ClaimedBy;

        /// <summary>Calendar game seconds of the last completed service or repair; null: never (or a save before format 8).</summary>
        public long? LastServicedAt;
    }

    public sealed class Vec3
    {
        public float X;
        public float Y;
        public float Z;
    }

    /// <summary>One mechanic (design §8): the route is saved as its endpoints and rebuilt over the terrain on load.</summary>
    public sealed class MechanicSnapshot
    {
        public int Id;
        public int GarageId;
        public int SnowmobileVehicleId;

        /// <summary>The <c>MechanicActivity</c> name.</summary>
        public string Activity = "Idle";
        public int ClaimedLiftId;

        /// <summary>The <c>MechanicJob</c> name.</summary>
        public string Job = "None";
        public Vec3 Position = new Vec3();
        public float Heading;
        public Vec3 RouteStart = new Vec3();
        public Vec3 Target = new Vec3();
        public double RemainingSeconds;
    }

    /// <summary>The reputation state (resort-value.md §6); the value and factors are recomputed on load.</summary>
    public sealed class ResortValueSnapshot
    {
        public double Reputation = 20;

        /// <summary>The last nightly values, oldest first (at most 7).</summary>
        public double[] ReputationHistory = new double[0];

        /// <summary>Consecutive low-appeal nights per segment (21, by segment index).</summary>
        public int[] LowAppealNights = new int[0];

        /// <summary>The day ratings recorded since the last night: their sum and number (format 28, game-play-guest-reviews).</summary>
        public double RatingSum;

        public int RatedVisitors;
    }

    /// <summary>Maintenance bookkeeping (design §8).</summary>
    public sealed class MaintenanceSnapshot
    {
        public bool NoMechanicsWarned;
        public int NextMechanicId = 1;

        /// <summary>The game day wages were last paid for; -1: not yet (the next step starts counting).</summary>
        public long LastWageDay = -1;
        public long Minutes;
        public long SecondsIntoMinute;
    }

    /// <summary>The state of each named random stream by name (format 6: "lift-breakdowns").</summary>
    public sealed class RandomSnapshot
    {
        public SortedDictionary<string, ulong> Streams = new SortedDictionary<string, ulong>();
    }

    /// <summary>The camera view (pivot, heading, pitch, distance), filled by Presentation.</summary>
    public sealed class ViewSnapshot
    {
        public bool HasView;
        public Vec2 Focus = new Vec2();
        public float Heading;
        public float Pitch;
        public float Distance;
    }

    /// <summary>One structure's build date: its kind (a <c>StructureKind</c> name), id and calendar game seconds.</summary>
    public sealed class BuildDateSnapshot
    {
        public string Kind = "";
        public int Id;
        public long GameSeconds;
    }

    public sealed class HotelSnapshot
    {
        public int Id;
        public string DesignId = "";
        public int Rooms;

        /// <summary>The entrance on the map (format 10; null: no position).</summary>
        public Vec2 Position;

        /// <summary>Straight or Angled (format 47; null in an older save: the layout is derived from the rooms).</summary>
        public string Shape;

        /// <summary>Sections on the left and the right wing (format 47).</summary>
        public int LeftSections;
        public int RightSections;

        /// <summary>Rotation around the entrance block, clockwise from above (format 47; 0 in an older save).</summary>
        public float YawDegrees;

        /// <summary>The ground floor's altitude (format 47; 0 in an older save: the presenter places it again).</summary>
        public float FloorAltitude;
    }

    public sealed class VenueSnapshot
    {
        public int Id;
        public string DesignId = "";

        /// <summary>The centre of the full footprint on the map (format 10; null: no position).</summary>
        public Vec2 Position;

        /// <summary>Rotation in degrees, clockwise from above (format 40; 0 in older saves).</summary>
        public float YawDegrees;

        /// <summary>Floor (deck) height in metres (format 40; 0 in older saves: the view works it out from the terrain).</summary>
        public float FloorHeight;
    }

    /// <summary>
    /// One apartment's or hotel's enabled options: the building (a <c>StructureKind</c> name and id) and the price paid
    /// per enabled option, keyed by the <c>AccommodationOption</c> name.
    /// </summary>
    public sealed class AccommodationOptionsSnapshot
    {
        public string Kind = "";
        public int Id;
        public SortedDictionary<string, long> PaidTaler = new SortedDictionary<string, long>();
    }

    /// <summary>One lift's fitted upgrades by id, in the order they were fitted, and its kept name (format 22).</summary>
    public sealed class LiftUpgradeSnapshot
    {
        public int LiftId;
        public List<string> UpgradeIds = new List<string>();

        /// <summary>The name a replaced lift keeps; null when its name comes from its type and id.</summary>
        public string Name;
    }

    /// <summary>
    /// One lift's works (format 22): the kind ("Upgrade" or "Replacement"), the upgrade or the replacement plan, the
    /// phase ("Emptying", "Working" or "Reopening") and the work time in game seconds.
    /// </summary>
    public sealed class LiftWorksSnapshot
    {
        public int LiftId;
        public string Kind;
        public string UpgradeId;
        public LiftReplacePlanSnapshot Replace;
        public string Phase;
        public long TotalSeconds;
        public long SecondsLeft;
    }

    /// <summary>A confirmed replacement's plan, so loading does not solve the line again (format 22).</summary>
    public sealed class LiftReplacePlanSnapshot
    {
        public string TargetTypeId;
        public Vec2 Base = new Vec2();
        public Vec2 Top = new Vec2();
        public List<float> Towers = new List<float>();

        /// <summary>A gondola's mid-station distance along the line (m); null for none.</summary>
        public float? MidAlong;
        public long Price;
    }

    /// <summary>The inspections of a game (format 23): every lift's certificate and the season year of the last reminder.</summary>
    public sealed class InspectionSnapshot
    {
        public List<LiftCertificateSnapshot> Certificates = new List<LiftCertificateSnapshot>();

        /// <summary>The calendar year the 24 September reminder was last raised in; 0 before the first.</summary>
        public int ReminderYear;
    }

    /// <summary>
    /// One lift's certificate (format 23): state ("Valid", "Withdrawn", "Expired"), expiry, booking, findings and required work
    /// ("None", "FullService", "Repair") with its done flag, the last 5 inspections, the breakdown times of the last 90 game
    /// days and the incident state of the open breakdown. Times are calendar game seconds.
    /// </summary>
    public sealed class LiftCertificateSnapshot
    {
        public int LiftId;
        public string State;
        public long ExpiresAt;
        public long BuiltAt;
        public bool HasBooking;
        public string BookedKind;
        public long BookedAt;
        public List<string> Findings = new List<string>();
        public string Work;
        public bool WorkDone;
        public List<InspectionRecordSnapshot> History = new List<InspectionRecordSnapshot>();
        public List<long> BreakdownTimes = new List<long>();
        public long BreakdownStartedAt = -1;
        public bool IncidentChecked;
        public bool IncidentRaised;
    }

    /// <summary>One inspection in a lift's history (format 23): kind ("Acceptance", "Yearly", "Reinspection", "Incident").</summary>
    public sealed class InspectionRecordSnapshot
    {
        public long At;
        public string Kind;
        public bool Passed;
        public long FeeTaler;
    }
}
