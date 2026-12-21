using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using Mogul.Simulation.Terrain.Generation;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// One running game (engine.md §6, minimal for tow lifts design §5): the terrain the lift tools read, the
    /// trees removed so far, the built lifts and the fixed-step clock. Created per game, never a static
    /// singleton; a <c>SimulationRunner</c> in the scene advances it. Later changes extend this object.
    /// </summary>
    public sealed partial class GameSession
    {
        private readonly ISet<int> _removedTrees;

        /// <param name="towTerrain">Terrain for the tow line solver.</param>
        /// <param name="removedTrees">The removed-tree set <paramref name="towTerrain"/> reads, so cleared trees drop out of later checks.</param>
        /// <param name="field">The map's heights for buildings; defaults to the tow terrain's when it is a <see cref="MapTowTerrain"/>.</param>
        /// <param name="trees">The map's trees for buildings; none when null.</param>
        /// <param name="cover">The map's cover (shacks and rocks for terrain edits); none when null.</param>
        /// <param name="removedRocks">The removed-rock set <paramref name="towTerrain"/> reads; a new set when null.</param>
        /// <param name="balance">The economic values of this game; the shipped balance file when null.</param>
        public GameSession(ITowTerrain towTerrain, ISet<int> removedTrees, HeightField field = null, TreeGridIndex trees = null,
            MapCover cover = null, ISet<int> removedRocks = null, Mogul.Simulation.Economy.BalanceParameters balance = null,
            MapProfile profile = null, Mogul.Simulation.Setup.GameSetup setup = null)
        {
            Profile = profile ?? MapProfile.Base;
            Weather = new Mogul.Simulation.Weather.WeatherService(Mogul.Simulation.Weather.WeatherService.LegacySeed, Profile.Climate);
            Balance = balance ?? Mogul.Simulation.Economy.BalanceCatalogue.Shipped;
            UseSetup(setup); // the price list with the construction factor (game-play-new-game-setup design §2)
            Ledger = new Mogul.Simulation.Economy.Ledger(StartingBalanceTaler(Balance, Setup));
            TowTerrain = towTerrain ?? throw new ArgumentNullException(nameof(towTerrain));
            _removedTrees = removedTrees ?? throw new ArgumentNullException(nameof(removedTrees));
            _removedRocks = removedRocks ?? new HashSet<int>();
            Field = field ?? (towTerrain as MapTowTerrain)?.Field;
            Trees = trees ?? new TreeGridIndex(null);
            Cover = cover;
            RunningCosts.Restore(0, Calendar.GameSeconds % Mogul.Simulation.Economy.RunningCosts.SecondsPerHour);
            Finance = new Mogul.Simulation.Economy.Finance.FinanceRecords(Ledger, () => Calendar.LocalDateTime);
            InitBanking(); // after Finance: the bank reads the records and its collateral listens to the ledger
            Visitors.Money = Balance.Visitors; // visitor money numbers from this game's balance (game-economy-balance-parameters 3.4)
            Visitors.SeasonPassTuning = Balance.SeasonPasses; // the season pass sale and holder rates (game-play-lift-pass-types-periods)
            Visitors.InstructorWagePerDayTaler = Balance.Staff.InstructorWagePerDayTaler;
            Visitors.LiftRide += id => Finance.RecordRide(id);
            Visitors.DayRated += rating => ResortValue.RecordDayRating(rating); // visitor day ratings feed tonight's reputation update
            Visitors.GroupArrived += RecordArrivals; // arrivals per kind and skill (game-play-statistics-panel)
            Visitors.DayRated += rating => Statistics.RecordDayRating(rating); // the day rating sum and count of today
            Visitors.LiftRide += id => Statistics.RecordRide(id); // the same per-lift ride count the finance records use
            Visitors.LiftBoardedAfter += (id, waited) => Statistics.RecordBoarding(id, waited);
            Visitors.SlopeRunFinished += id => Statistics.RecordRun(id);
            Lifts.ModifiersFor = LiftUpgrades.ModifiersOf; // a lift is built with its fitted upgrades (game-play-lift-upgrades)
            Lifts.NameFor = LiftUpgrades.NameOf; // a replaced lift keeps its name
            Visitors.LiftClosed = IsQueueClosed; // nobody queues for a lift under works or closed by the player
            Visitors.LiftOperatingStateOf = id => OperatingStateOf(LiftOfNetworkId(id)); // the lift hours (game-play-lift-opening-hours)
            Visitors.SlopeClosed = IsSlopeClosing; // nobody starts a slope closing for demolition (game-play-demolish-move-structures design §5)
            Visitors.WaitForBus = (v, line, from, to) => Shuttle.Wait(v, line, from, to); // visitors queue at stops (game-play-parking-roads-shuttle)
            InitProgression();
            InitMilestones();
            InitAchievements();
            ApplySandbox(); // unlimited money, everything open (game-play-new-game-setup design §5); nothing in other modes
        }

        /// <summary>A session on a base map's height field and cover.</summary>
        /// <param name="balance">The economic values of this game; the shipped balance file when null.</param>
        /// <param name="profile">The altitude profile of the map; the base map's when null.</param>
        /// <param name="setup">The game's mode and difficulty; Career, Normal when null.</param>
        public static GameSession FromMap(HeightField field, MapCover cover, Mogul.Simulation.Economy.BalanceParameters balance = null,
            MapProfile profile = null, Mogul.Simulation.Setup.GameSetup setup = null)
        {
            var removed = new HashSet<int>();
            var removedRocks = new HashSet<int>();
            return new GameSession(new MapTowTerrain(field, cover, removed, removedRocks), removed, field, TreeGridIndex.FromCover(cover),
                cover, removedRocks, balance, profile, setup);
        }

        private readonly ISet<int> _removedRocks;
        private readonly List<FlattenOperation> _flattens = new List<FlattenOperation>();

        /// <summary>The map's cover (a reference to the loaded one); null in sessions without a map.</summary>
        public MapCover Cover { get; }

        /// <summary>
        /// The altitude profile of the map this game was started on (game-play-map-selection design §1): every
        /// altitude rule (treeline, summit band, world Y) reads it from here. The base map's in sessions made without one.
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("The map's own profile, from the map the save names.")]
        public MapProfile Profile { get; }

        /// <summary>Indices into <c>MapCover.Rocks</c> removed by terrain edits.</summary>
        public IEnumerable<int> RemovedRocks => _removedRocks;

        /// <summary>The flattens applied so far, in order (game-play-terrain-editor design §8): replayed on load by a future save.</summary>
        public IReadOnlyList<FlattenOperation> Flattens => _flattens;

        /// <summary>The flatten limits (sizes, band, depth).</summary>
        [Mogul.Simulation.Saving.NotSaved("A rule of the game, the same in every game; not player state.")]
        public FlattenLimits FlattenLimits { get; set; } = FlattenLimits.Default;

        /// <summary>Raised with the sample region a terrain edit changed in <see cref="Field"/>.</summary>
        public event Action<SampleRect> TerrainEdited;

        /// <summary>Raised with the rock indices (ascending) a terrain edit removed.</summary>
        public event Action<int[]> RocksCleared;

        /// <summary>
        /// What a lift station levelling must keep clear of (lift-station-levelling): built lifts, buildings and parking
        /// lots, built slopes and the revealed play area, with this session's flatten limits.
        /// </summary>
        public LevellingSite LevellingSite() => new LevellingSite
        {
            Lifts = Lifts,
            Buildings = BuildingFootprints(),
            InPlayArea = InPlayArea,
            OnSlope = rect => SlopeInTheWay(rect, 0f),
            Limits = FlattenLimits,
        };

        /// <summary>Plans a flatten on the current ground; changes nothing.</summary>
        public FlattenPlan PlanFlatten(Unity.Mathematics.float2 centre, float side) => TerrainFlatten.Plan(RequireField(), centre, side, FlattenLimits);

        /// <summary>The reasons a planned flatten cannot be applied (empty when it can).</summary>
        public IReadOnlyList<FlattenIssue> CheckFlatten(FlattenPlan plan) =>
            FlattenCheck.Issues(plan, new SessionFlattenObstacles(Lifts, ShackPositions(), BuildingFootprints()), InPlayArea, FlattenLimits);

        /// <summary>
        /// Applies a flatten (design §3): plans it again on the current ground and checks it; when valid, writes the
        /// height field, removes the trees and rocks in the square and band, records the operation and raises
        /// <see cref="TerrainEdited"/>, <see cref="TreesCleared"/> and <see cref="RocksCleared"/>. It is priced again and
        /// charged first (game-play-economy design §3); an invalid, unaffordable or re-priced one changes nothing.
        /// </summary>
        /// <param name="quote">The price the tool showed; the flatten is refused when it no longer matches. Null: charge the price at apply time.</param>
        public FlattenResult Flatten(FlattenPlan plan, Mogul.Simulation.Economy.Quote quote = null)
        {
            var fresh = PlanFlatten(plan.Centre, plan.Side);
            var issues = CheckFlatten(fresh);
            if (issues.Count > 0)
            {
                return new FlattenResult(fresh, issues, false);
            }

            var (trees, rocks) = CoverToClear(fresh);
            var price = Costs.QuoteFlatten(fresh, trees.Length, rocks.Length);
            var paid = ChargeBuild(price, quote);
            if (!paid.IsOk)
            {
                return new FlattenResult(fresh, issues, false, price, paid);
            }

            RememberBase(fresh.Region);
            fresh.ApplyTo(Field);
            RoundToCentimetres(fresh.Region);
            foreach (var t in trees)
            {
                _removedTrees.Add(t);
            }

            foreach (var r in rocks)
            {
                _removedRocks.Add(r);
            }

            _flattens.Add(new FlattenOperation(fresh.Centre, fresh.Side));
            TerrainEdited?.Invoke(fresh.Region);
            if (trees.Length > 0)
            {
                TreesCleared?.Invoke(trees);
            }

            if (rocks.Length > 0)
            {
                RocksCleared?.Invoke(rocks);
            }

            return new FlattenResult(fresh, issues, true, price, paid);
        }

        /// <summary>
        /// The standing cover trees and rocks (cover indices, ascending) inside <paramref name="plan"/>'s square and
        /// band: what applying it would remove. The preview highlights exactly these.
        /// </summary>
        public (int[] Trees, int[] Rocks) CoverToClear(FlattenPlan plan)
        {
            plan.Bounds(out var min, out var max);
            var trees = new List<int>();
            if (Trees != null)
            {
                var candidates = new List<int>();
                Trees.Query(min, max, candidates);
                foreach (var i in candidates)
                {
                    if (!_removedTrees.Contains(i) && plan.Affects(Trees.Position(i)))
                    {
                        trees.Add(i);
                    }
                }
            }

            var rocks = new List<int>();
            if (Cover != null)
            {
                for (var i = 0; i < Cover.Rocks.Count; i++)
                {
                    if (!_removedRocks.Contains(i) && plan.Affects(Cover.Rocks[i].Position))
                    {
                        rocks.Add(i);
                    }
                }
            }

            trees.Sort();
            return (trees.ToArray(), rocks.ToArray());
        }

        private HeightField RequireField() =>
            Field ?? throw new InvalidOperationException("This session has no height field to edit.");

        private List<Unity.Mathematics.float2> ShackPositions()
        {
            var shacks = new List<Unity.Mathematics.float2>();
            if (Cover != null)
            {
                foreach (var shack in Cover.Shacks)
                {
                    shacks.Add(shack.Position);
                }
            }

            return shacks;
        }

        public ITowTerrain TowTerrain { get; }

        /// <summary>The map's height field (a reference to the loaded one, not a copy); null in sessions without a map.</summary>
        public HeightField Field { get; }

        /// <summary>The map's tree trunks, indexed for placement checks.</summary>
        public TreeGridIndex Trees { get; }

        /// <summary>The apartments built in this game (game-play-build-appartments).</summary>
        public ApartmentRegistry Apartments { get; } = new ApartmentRegistry();

        /// <summary>Raised after an apartment is added to <see cref="Apartments"/> (after <see cref="TreesCleared"/>).</summary>
        public event Action<BuiltApartment> ApartmentBuilt;

        /// <summary>
        /// Checks an apartment placement against the terrain, the built apartments and service buildings and the standing trees, without
        /// changing anything (for previews; design §1).
        /// </summary>
        public ApartmentPlacementResult CheckApartment(in ApartmentDesign design, Unity.Mathematics.float2 centre, float yawDegrees)
        {
            if (Field == null)
            {
                throw new InvalidOperationException("This session has no height field to place buildings on.");
            }

            var result = ApartmentPlacement.Evaluate(Field, design, centre, yawDegrees, BuildingFootprints(), Trees, _removedTrees);
            var footprint = new Mogul.Simulation.Buildings.BuildingFootprint(centre, yawDegrees, design.FootprintM);
            if (result.IsValid && !InPlayArea4(footprint))
            {
                return result.WithIssue(PlacementIssue.OutsidePlayArea);
            }

            return result.IsValid && OnSlope(footprint)
                ? result.WithIssue(PlacementIssue.OnSlope)
                : result;
        }

        /// <summary>Indices into <c>MapCover.Trees</c> removed by building, in no particular order.</summary>
        public IEnumerable<int> RemovedTrees => _removedTrees;

        public LiftRegistry Lifts { get; } = new LiftRegistry();

        public FixedStepClock Clock { get; private set; } = new FixedStepClock();

        /// <summary>
        /// Gives this session a clock of another fixed step size before its first step (headless balance runs,
        /// game-economy-early-game-balance design D3): fewer, longer steps run a season faster, and the same step size
        /// always gives the same results. Play keeps the default step.
        /// </summary>
        public void UseStepSeconds(float stepSeconds)
        {
            if (Clock.Steps != 0)
            {
                throw new InvalidOperationException("The step size can only change before the first step.");
            }

            Clock = new FixedStepClock(stepSeconds);
        }

        /// <summary>
        /// The player's game speed (game-hud-time-controls design §1). Every session starts paused, so a new game and a
        /// loaded save both wait for the player; the runner advances by real time × <see cref="GameSpeedControl.Factor"/>.
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("The game always starts paused (game-hud-time-controls).")]
        public GameSpeedControl Speed { get; } = new GameSpeedControl(GameSpeed.Paused);

        /// <summary>
        /// The game date and time of day (game-hud-time-of-day design §1–§3), advanced once per fixed step. Calendar
        /// time runs at GameClockSettings.DayRate (15) game seconds per simulation second by day (faster at night); physical motion (lifts,
        /// cabins, tows) keeps using the step's simulation seconds (<see cref="FixedStepClock.StepSeconds"/>).
        /// </summary>
        public Mogul.Simulation.Time.GameCalendar Calendar { get; } = new Mogul.Simulation.Time.GameCalendar();

        /// <summary>Read-only view of <see cref="Calendar"/> for presentation and UI.</summary>
        public Mogul.Simulation.Time.IGameClockView ClockView => Calendar;

        /// <summary>Raised with the tree indices (ascending) a build removed.</summary>
        public event Action<int[]> TreesCleared;

        /// <summary>Raised after a lift is added to <see cref="Lifts"/>.</summary>
        public event Action<TowLift> TowLiftBuilt;

        /// <summary>The resort's name and file-safe slug (resort-identity spec). "New Resort" until set or renamed.</summary>
        public ResortIdentity Resort { get; private set; } = ResortIdentity.NewGame(Array.Empty<string>());

        /// <summary>Raised when <see cref="Rename"/> changed the name or the slug.</summary>
        public event Action<ResortRenamed> ResortRenamed;

        /// <summary>
        /// Sets the identity without raising <see cref="ResortRenamed"/>: for a new game (made unique against the saved
        /// resorts) and when a saved game is restored.
        /// </summary>
        public void SetResort(ResortIdentity identity) => Resort = identity ?? throw new ArgumentNullException(nameof(identity));

        /// <summary>
        /// Renames the resort (design §1, §4): normalises and validates the name, re-derives the slug and makes it
        /// unique among <paramref name="takenSlugs"/> (the resort's own slug never counts as taken). An invalid name
        /// changes nothing; a rename that changes neither the name nor the slug raises nothing.
        /// </summary>
        public ResortRenameResult Rename(string name, IReadOnlyCollection<string> takenSlugs)
        {
            var issue = ResortName.Validate(name);
            if (issue != ResortNameIssue.Ok)
            {
                return ResortRenameResult.Invalid(issue);
            }

            var normalised = ResortName.Normalise(name);
            var slug = ResortSlug.MakeUnique(ResortSlug.From(normalised), takenSlugs, Resort.Slug);
            var next = new ResortIdentity(normalised, slug);
            if (next.Equals(Resort))
            {
                return ResortRenameResult.Unchanged;
            }

            var previous = Resort;
            Resort = next;
            ResortRenamed?.Invoke(new ResortRenamed(previous, next));
            return ResortRenameResult.Renamed;
        }

        /// <summary>Solves a line against this session's terrain and built lifts without changing anything (for previews).</summary>
        public TowLinePlan PlanTowLine(in TowLiftType type, Unity.Mathematics.float2 basePosition, Unity.Mathematics.float2 topPosition)
        {
            var plan = TowLineSolver.Solve(new TowLineRequest(type, basePosition, topPosition), TowTerrain, Lifts, LevellingSite());
            if (!InPlayArea4(plan.BaseFootprint))
            {
                plan.Issues.Add(new TowLineIssue(TowLineIssueKind.OutsidePlayArea, basePosition, 0f));
            }
            else if (!InPlayArea4(plan.TopFootprint))
            {
                plan.Issues.Add(new TowLineIssue(TowLineIssueKind.OutsidePlayArea, topPosition, plan.HorizontalLength));
            }
            else
            {
                foreach (var pole in plan.Poles)
                {
                    if (!InPlayArea(pole.Position))
                    {
                        plan.Issues.Add(new TowLineIssue(TowLineIssueKind.OutsidePlayArea, pole.Position, 0f));
                        break;
                    }
                }
            }

            AddTowSlopeIssue(plan, basePosition, topPosition);
            return plan;
        }

        /// <summary>Advances by <paramref name="gameSeconds"/> of game time in whole fixed steps; returns the steps made.</summary>
        public int Advance(double gameSeconds)
        {
            var steps = Clock.Advance(gameSeconds);
            for (var i = 0; i < steps; i++)
            {
                Step();
            }

            return steps;
        }

        /// <summary>
        /// One fixed simulation step: the calendar moves on in calendar time, running costs accrue over that calendar
        /// time (so bookings follow the HUD clock's game hours; game-play-economy), the lifts move in simulation seconds.
        /// </summary>
        public void Step()
        {
            var before = Calendar.GameSeconds;
            Calendar.Advance(Clock.StepSeconds);
            if (Mogul.Simulation.Time.GameCalendar.DayIndexAt(before) != Mogul.Simulation.Time.GameCalendar.DayIndexAt(Calendar.GameSeconds))
            {
                var closing = Ledger.BalanceTaler;
                Finance.OnDayChanged(Calendar.LocalDateTime, closing, LiftRiseMetres);
                Bank.NotificationTime = Calendar.GameSeconds;
                Bank.OnDayChanged(Calendar.LocalDateTime, closing); // after the records: payments and debt rules book into the new day
            }

            AccrueRunningCosts(Calendar.GameSeconds - before);
            StepLiftHours(before, Calendar.GameSeconds); // before the lifts move: lifts run only when open or emptying (lift-opening-hours)
            StepWeather(before, Calendar.GameSeconds);
            StepResearch(before, Calendar.GameSeconds);
            TowLiftSystem.Step(Lifts.TowLifts, Clock.StepSeconds);
            Mogul.Simulation.Lifts.Chair.ChairLiftSystem.Step(Lifts.ChairLifts, Clock.StepSeconds);
            Mogul.Simulation.Lifts.Detachable.DetachableLiftSystem.Step(Lifts.DetachableLifts, Clock.StepSeconds);
            Mogul.Simulation.Lifts.Gondola.GondolaLiftSystem.Step(Lifts.GondolaLifts, Clock.StepSeconds);
            Mogul.Simulation.Lifts.CableCar.CableCarSystem.Step(Lifts.CableCars, Clock.StepSeconds);
            Maintenance.Step(before, Calendar.GameSeconds);
            Inspections.Step(before, Calendar.GameSeconds);
            Grooming.Step(before, Calendar.GameSeconds);
            ResortValue.Step(before, Calendar.GameSeconds);
            StepStatistics(before, Calendar.GameSeconds); // closes the day entry after the night's reputation update
            Rescue.Step(before, Calendar.GameSeconds); // before the visitors: an alarm in their step is claimed at its time (game-play-ski-patrol-rescue)
            StepVisitors(before, Calendar.GameSeconds);
            SampleStatistics(before, Calendar.GameSeconds); // visitors present and lift minutes, after the visitors moved
            StepLiftWorks(before, Calendar.GameSeconds);
            StepDemolitions(); // slopes closing for demolition go once their last skier is off
            StepProgression(before, Calendar.GameSeconds);
            StepMilestones(before, Calendar.GameSeconds); // after the night's reputation update and the visitor day count
            StepAchievements(before, Calendar.GameSeconds); // after the milestones (game-play-achievements design §4)
            CheckSummitIfLiftsChanged();
        }

        internal TowLift AddTowLift(TowLinePlan plan)
        {
            var lift = Lifts.Add(plan);
            RecordBuilt(Mogul.Simulation.Structures.StructureKind.Lift, lift.Id);
            foreach (var tree in plan.ClearedTrees)
            {
                _removedTrees.Add(tree);
            }

            ConnectSlopeZones();
            TowLiftBuilt?.Invoke(lift);
            if (plan.ClearedTrees.Length > 0)
            {
                TreesCleared?.Invoke(plan.ClearedTrees);
            }

            return lift;
        }

        internal BuiltApartment AddApartment(string designId, Unity.Mathematics.float2 centre, float yawDegrees, in ApartmentPlacementResult placement)
        {
            var apartment = Apartments.Add(designId, centre, yawDegrees, placement);
            RecordBuilt(Mogul.Simulation.Structures.StructureKind.Apartment, apartment.Id);
            foreach (var tree in placement.Trees)
            {
                _removedTrees.Add(tree);
            }

            if (placement.Trees.Length > 0)
            {
                TreesCleared?.Invoke(placement.Trees);
            }

            ApartmentBuilt?.Invoke(apartment);
            return apartment;
        }
    }
}
