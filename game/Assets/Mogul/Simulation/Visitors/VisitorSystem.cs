using System;
using System.Collections.Generic;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Time;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors.Appearance;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// The visitor simulation (game-play-visitor-spawning): the daily generator (VisitorSystem.Generator.cs), the agents
    /// (VisitorSystem.Agents.cs), prices, refusals, income and the stuck monitor. It is plain C#, stepped by the session
    /// with the calendar time before and after each step (schedules) and the step's motion seconds (movement), and draws from two saved random streams: one for the
    /// generator and one for agent decisions (simulator.md §13).
    /// </summary>
    public sealed partial class VisitorSystem : INotificationFeed
    {
        public const uint DefaultGeneratorSeed = 0x6D6F6775u; // "mogu"
        public const uint DefaultAgentSeed = 0x6C766973u;

        private Unity.Mathematics.Random _generatorRandom = new Unity.Mathematics.Random(DefaultGeneratorSeed);
        private Unity.Mathematics.Random _agentRandom = new Unity.Mathematics.Random(DefaultAgentSeed);
        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the saved lifts, slopes and buildings on the first step.")]
        private ResortNetwork _network = ResortNetwork.Empty;
        private long _nextNotificationId = 2_000_000;

        public VisitorSystem(VisitorTuning tuning = null)
        {
            Tuning = tuning ?? VisitorTuning.CreateDefault();
            LessonPrices.Changed += _ => LessonSettingsChanged();
        }

        [Mogul.Simulation.Saving.NotSaved("The session's tuning, mapped from the settings asset each step.")]
        public VisitorTuning Tuning { get; set; }

        /// <summary>
        /// The game's visitor demand (game-difficulty "Visitor demand"): multiplies the stay guests and day visitors
        /// generated each day, on top of the season phase, day of the week and reputation factor. 1 on Normal (skipped).
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("Set from the game setup, which is saved (Setup.VisitorDemand).")]
        public float DemandFactor { get; set; } = 1f;

        /// <summary>The money numbers of visitors (price tolerance, shop sales) from the balance file; the session sets its own.</summary>
        [Mogul.Simulation.Saving.NotSaved("A rule of the game (balance.json), set from the session's balance; not player state.")]
        public Mogul.Simulation.Economy.VisitorMoney Money { get; set; } = Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Visitors;

        /// <summary>Ski instructor wage per instructor per season day (Tl), from the balance file; the session sets its own.</summary>
        [Mogul.Simulation.Saving.NotSaved("A rule of the game (balance.json), set from the session's balance; not player state.")]
        public long InstructorWagePerDayTaler { get; set; } = Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Staff.InstructorWagePerDayTaler;

        public VisitorRegistry Registry { get; } = new VisitorRegistry();

        /// <summary>The distinct visitors in the resort per game day (game-play-milestones task 1.3).</summary>
        public DailyVisitorCount DailyVisitors { get; } = new DailyVisitorCount();

        /// <summary>Closes the visitor day at the nightly tick: the next day starts with the visitors still in the resort.</summary>
        public void CloseVisitorDay()
        {
            var present = new List<int>();
            foreach (var g in Registry.Groups)
            {
                if (g.HasArrived)
                {
                    present.AddRange(g.Members);
                }
            }

            DailyVisitors.CloseDay(present);
        }

        public PriceBook Prices { get; } = new PriceBook();

        public RefusalMonitor Refusals { get; } = new RefusalMonitor();

        public VisitorIncome Income { get; } = new VisitorIncome();

        public StuckMonitor Stuck { get; } = new StuckMonitor();

        /// <summary>The queue of each lift, front first (visitor ids).</summary>
        public SortedDictionary<int, List<int>> Queues { get; } = new SortedDictionary<int, List<int>>();

        /// <summary>Wait now, peaks, the long-queue warnings and the day's measured waits of every lift (game-play-lift-queues).</summary>
        public LiftQueueStats QueueStats { get; } = new LiftQueueStats();

        /// <summary>
        /// Motion seconds moved so far (game-play-real-time-motion): the clock the carriers of lifts without a model
        /// (<see cref="VirtualLiftCarriers"/>) follow.
        /// </summary>
        public double MotionSeconds { get; internal set; }

        /// <summary>The network the agents last saw.</summary>
        public ResortNetwork Network => _network;

        /// <summary>Visitors moved home at 18:00 still stuck, today (the day's statistics).</summary>
        public int StuckToday { get; internal set; }

        /// <summary>The day <see cref="StuckToday"/> counts for.</summary>
        public long StatsDay { get; internal set; } = -1;

        public uint GeneratorState
        {
            get => _generatorRandom.state;
            internal set => _generatorRandom.state = value == 0 ? DefaultGeneratorSeed : value;
        }

        public uint AgentState
        {
            get => _agentRandom.state;
            internal set => _agentRandom.state = value == 0 ? DefaultAgentSeed : value;
        }

        /// <summary>Notifications for the HUD (refused prices, stuck visitors).</summary>
        public event Action<Notification> Raised;

        /// <summary>Told the id of every visitor who boards a lift (the daily skier record, game-play-area-unlocks).</summary>
        public event Action<int> LiftBoarded;

        /// <summary>Raised with the lift id when a visitor boards a lift (finance records: rides per lift).</summary>
        public event Action<int> LiftRide;

        /// <summary>Raised with the lift id and the seconds waited in its queue when a visitor boards (statistics: boardings and waits).</summary>
        public event Action<int, double> LiftBoardedAfter;

        /// <summary>Raised with the slope id when a visitor reaches the end of a slope while skiing it (statistics: runs per slope).</summary>
        public event Action<int> SlopeRunFinished;

        /// <summary>Told the id of every visitor who finishes a run down a slope (game-play-game-speeds 4.1: runs per visitor).</summary>
        public event Action<int> RunFinished;

        /// <summary>A visitor arrived (appeared in their accommodation or at their parking lot).</summary>
        public event Action<VisitorGroup> GroupArrived;

        // --- time helpers ----------------------------------------------------------------------------------------

        /// <summary>The local day index of <paramref name="gameSeconds"/>.</summary>
        public static long DayOf(long gameSeconds) => FloorDiv(GameCalendar.LocalSeconds(gameSeconds), GameCalendar.SecondsPerDay);

        /// <summary>The local hour (fractional) of <paramref name="gameSeconds"/>.</summary>
        public static double HourOf(long gameSeconds)
        {
            var local = GameCalendar.LocalSeconds(gameSeconds);
            return (local - FloorDiv(local, GameCalendar.SecondsPerDay) * GameCalendar.SecondsPerDay) / 3600.0;
        }

        /// <summary>The game seconds of <paramref name="hour"/> local time on local day <paramref name="day"/>.</summary>
        public static long At(long day, double hour)
        {
            var local = day * GameCalendar.SecondsPerDay + (long)Math.Round(hour * 3600.0);
            var guess = local;
            return GameCalendar.LocalSeconds(guess) == local ? guess : local - 3600L;
        }

        private static long FloorDiv(long a, long b) => a >= 0 ? a / b : -((-a + b - 1) / b);

        // --- stepping --------------------------------------------------------------------------------------------

        /// <summary>
        /// Moves the simulation from <paramref name="before"/> to <paramref name="now"/> (game seconds) with
        /// <paramref name="motionSeconds"/> of movement (simulation seconds; real time at Play, game-play-real-time-motion
        /// design §1): fires the day's fixed times crossed (06:00 generator, 07:00 departures, 16:00 home, 18:00 stuck
        /// return, 21:00 night), then arrivals and going out, then movement once over the motion seconds.
        /// </summary>
        public void Step(IVisitorWorld world, long before, long now, double motionSeconds)
        {
            if (now <= before || world == null)
            {
                return;
            }

            _world = world;
            SyncNetwork(world, now);
            CheckOpening(world, before);
            FireFixedTimes(world, before, now);
            UpdateGroups(world, now);
            StepTreatments(world, now); // before moving: a hand-over this step is treated from now on (game-play-ski-patrol-rescue)
            StepVenues(world, now);
            Move(world, now, motionSeconds);
            StepRentals(world, before, now);
            StepPasses(world, before, now);
            StepComfort(world, before, now);
            StepLockers();
            StepShops(world, now);
            StepLessons(world, now);
            UpdateQueueStats(world, now);
        }

        /// <summary>
        /// Steps over a calendar interval with the motion seconds the day rate gives it (GameClockSettings.DayRate game seconds per simulation
        /// second): for tests and tools that step the visitors without a session.
        /// </summary>
        public void Step(IVisitorWorld world, long before, long now) =>
            Step(world, before, now, (now - before) / (double)GameClockSettings.DayRate);

        private void FireFixedTimes(IVisitorWorld world, long before, long now)
        {
            var events = new List<(long Time, int Kind)>();
            for (var day = DayOf(before); day <= DayOf(now); day++)
            {
                void Add(double hour, int kind)
                {
                    var t = At(day, hour);
                    if (t > before && t <= now)
                    {
                        events.Add((t, kind));
                    }
                }

                Add(Tuning.GenerateHour, 0);
                Add(Tuning.DepartureHour, 1);
                Add(Tuning.LiftHours.CloseHour, 2);
                Add(Tuning.StuckReturnHour, 3);
                Add(Tuning.NightHour, 4);
                Add(Tuning.LiftHours.OpenHour, 5);
            }

            events.Sort((a, b) => a.Time != b.Time ? a.Time.CompareTo(b.Time) : a.Kind.CompareTo(b.Kind));
            foreach (var (time, kind) in events)
            {
                switch (kind)
                {
                    case 0:
                        Generate(world, time);
                        break;
                    case 1:
                        Depart(time);
                        break;
                    case 2:
                        Homeward(world, time);
                        break;
                    case 3:
                        ReturnStuck(world, time);
                        break;
                    case 4:
                        Night(world, time);
                        break;
                    default:
                        QueueStats.OpenLifts();
                        OpenInjuryDay(); // today's injury counts start at lift opening (visitor-injuries "Injury statistics")
                        CountWaitsFromOpening(); // waiting before opening does not count (lift-queues, visitor-mood)
                        break;
                }
            }
        }

        private void Raise(Notification notification)
        {
            if (notification != null)
            {
                Raised?.Invoke(notification);
            }
        }

        private long NextNotificationId() => _nextNotificationId++;

        /// <summary>Raises a notification for another part of the simulation through this feed (game-play-parking-roads-shuttle 7.2).</summary>
        internal void RaiseFor(NotificationSeverity severity, string title, string message, double time, Unity.Mathematics.float2? at,
            string actionLabel = null, string actionId = null) =>
            Raise(new Notification(NextNotificationId(), severity, title, message, time, at, actionLabel, actionId));

        internal long NotificationCounter
        {
            get => _nextNotificationId;
            set => _nextNotificationId = value;
        }

        /// <summary>Clears every visitor and record (a new game or a load).</summary>
        internal void Reset()
        {
            Registry.Clear();
            DailyVisitors.Clear();
            Prices.Clear();
            Refusals.Clear();
            Income.Clear();
            Stuck.Clear();
            Queues.Clear();
            QueueStats.Clear();
            _stoppedLifts.Clear();
            Feed.Clear();
            Reviews.Clear();
            _boardingLifts.Clear();
            _boardingSeen = false;
            ResetRetail();
            ResetPasses();
            ResetComfort();
            ResetLockers();
            ResetLessons();
            _headingFresh = false;
            MotionSeconds = 0.0;
            _virtualCarriers.Clear();
            _ridersCounted = false;
            StuckToday = 0;
            StatsDay = -1;
            Opening = new SeasonOpening();
            OpenToPublic = false;
            LastGeneratedDay = -1;
            _generatorRandom = new Unity.Mathematics.Random(DefaultGeneratorSeed);
            _agentRandom = new Unity.Mathematics.Random(DefaultAgentSeed);
            _injuryRandom = new Unity.Mathematics.Random(DefaultInjurySeed);
            MinorInjuriesToday = 0;
            ModerateInjuriesToday = 0;
            _network = ResortNetwork.Empty;
            _previousNetwork = null;
        }

        // --- beds ------------------------------------------------------------------------------------------------

        /// <summary>Guests booked into <paramref name="home"/> for the night of <paramref name="day"/>.</summary>
        public int GuestsOn(VisitorHomeKind kind, int homeId, long day)
        {
            var n = 0;
            foreach (var g in Registry.Groups)
            {
                if (g.Kind == VisitorKind.StayGuest && g.HomeKind == kind && g.HomeId == homeId && day >= g.StayStartDay && day < g.StayStartDay + g.StayDays)
                {
                    n += g.Members.Count;
                }
            }

            return n;
        }

        /// <summary>The beds free in <paramref name="home"/> on every night from <paramref name="day"/> for <paramref name="nights"/> nights.</summary>
        public int FreeBeds(in VisitorHome home, long day, int nights)
        {
            var free = home.Capacity;
            for (var d = day; d < day + math.max(1, nights); d++)
            {
                free = math.min(free, home.Capacity - GuestsOn(home.Kind, home.Id, d));
            }

            return math.max(0, free);
        }

        /// <summary>Day visitors assigned to lot <paramref name="lotId"/> for <paramref name="day"/>.</summary>
        public int DayVisitorsAt(int lotId, long day)
        {
            var n = 0;
            foreach (var g in Registry.Groups)
            {
                if (g.Kind == VisitorKind.DayVisitor && g.HomeId == lotId && g.StayStartDay == day)
                {
                    n += g.Members.Count;
                }
            }

            return n;
        }

        // --- payments --------------------------------------------------------------------------------------------

        /// <summary>Whether <paramref name="world"/> sells passes at sales points instead of on arrival.</summary>
        private static bool SellsAtSalesPoints(IVisitorWorld world) => (world as IAmenityWorld)?.SellsPassesAtSalesPoints == true;

        /// <summary>
        /// A group arrives: stay guests pay price × guests × nights. In a world without sales points they also buy their
        /// passes here (day visitors a 1-day pass); otherwise passes are bought at a sales point before the first lift.
        /// </summary>
        private void Pay(IVisitorWorld world, VisitorGroup group, long now)
        {
            Income.StartDay(DayOf(now));
            var prices = world.PassPricesOn(GameCalendar.LocalDateTimeAt(now).Date) ?? new[] { 45, 120, 190, 250 };
            if (group.Kind == VisitorKind.StayGuest)
            {
                var stay = (long)group.NightlyPriceTaler * group.Members.Count * group.StayDays;
                if (stay > 0)
                {
                    world.Receive(stay, Economy.Finance.FinanceCategory.Accommodation, VisitorHomeKinds.StructureOf(group.HomeKind, group.HomeId));
                    Income.Accommodation(VisitorHomeKinds.StructureOf(group.HomeKind, group.HomeId), stay);
                    var share = stay / group.Members.Count; // nights are split equally over the members
                    foreach (var memberId in group.Members)
                    {
                        Spend(Registry.Find(memberId), share);
                    }
                }
            }

            if (SellsAtSalesPoints(world))
            {
                return; // passes are bought at a sales point before the first lift (game-play-guest-amenities design §3)
            }

            foreach (var id in group.Members)
            {
                var v = Registry.Find(id);
                if (v.IsSeasonHolder)
                {
                    continue; // a season-pass holder buys nothing (game-play-lift-pass-types-periods design §4)
                }

                v.PassUntilDay = group.Kind == VisitorKind.StayGuest ? group.StayStartDay + group.StayDays - 1 : group.StayStartDay;
                var (passes, total) = group.Kind == VisitorKind.StayGuest ? PassPlanner.Cheapest(group.StayDays, prices) : (new[] { 1 }, (long)prices[0]);
                v.Passes = passes;
                v.PassesPaidTaler = total;
                CountPasses(passes, now);
                Spend(v, total);
                if (total > 0)
                {
                    world.Receive(total, Economy.Finance.FinanceCategory.LiftPasses);
                    Income.LiftPass(total);
                }
            }
        }

        // --- members ---------------------------------------------------------------------------------------------

        private static readonly float[] SkillShares = { 0.1f, 0.2f, 0.4f, 0.22f, 0.08f };

        private Visitor NewMember(ref Unity.Mathematics.Random random)
        {
            var roll = random.NextFloat();
            var skill = VisitorSkill.Expert;
            var acc = 0f;
            for (var i = 0; i < SkillShares.Length; i++)
            {
                acc += SkillShares[i];
                if (roll < acc)
                {
                    skill = (VisitorSkill)i;
                    break;
                }
            }

            return new Visitor
            {
                Sex = random.NextFloat() < 0.5f ? VisitorSex.Female : VisitorSex.Male,
                Sport = random.NextFloat() < 0.75f ? VisitorSport.Ski : VisitorSport.Snowboard,
                Skill = skill,
                Rental = skill == VisitorSkill.Beginner && random.NextFloat() < 0.5f,
                AppearanceSeed = ((ulong)random.NextUInt() << 32) | random.NextUInt(),
                Offset = random.NextFloat(-1f, 1f),
                State = VisitorState.Expected,
            };
        }

        private int GroupSize(ref Unity.Mathematics.Random random) =>
            DrawSize(Tuning.GroupSizeWeights ?? new[] { 15f, 35f, 20f, 30f }, ref random);

        /// <summary>A day visitor group's size, 1 to 8 (game-play-main-road-cars design D5).</summary>
        private int DayGroupSize(ref Unity.Mathematics.Random random) =>
            DrawSize(Money?.DayGroupSizeWeights ?? Tuning.DayGroupSizeWeights ?? new[] { 15f, 35f, 20f, 30f, 4f, 3f, 2f, 1f }, ref random);

        private static int DrawSize(float[] w, ref Unity.Mathematics.Random random)
        {
            var total = 0f;
            foreach (var x in w)
            {
                total += x;
            }

            var roll = random.NextFloat() * total;
            for (var i = 0; i < w.Length; i++)
            {
                roll -= w[i];
                if (roll < 0f)
                {
                    return i + 1;
                }
            }

            return w.Length;
        }

        /// <summary>A stay length: 3 + round(11 × Beta(a, b)) with a = 1 + 3r, b = 1 + 3(1 − r), r = reputation / 100.</summary>
        public int StayLength(float reputation, ref Unity.Mathematics.Random random)
        {
            var r = math.saturate(reputation / 100f);
            var beta = Beta(1f + 3f * r, 1f + 3f * (1f - r), ref random);
            return Tuning.StayMinDays + (int)math.round(Tuning.StaySpanDays * beta);
        }

        /// <summary>Beta(a, b) from two gamma draws (Marsaglia–Tsang, valid for a, b ≥ 1).</summary>
        private static float Beta(float a, float b, ref Unity.Mathematics.Random random)
        {
            var x = Gamma(a, ref random);
            var y = Gamma(b, ref random);
            return x + y > 0f ? x / (x + y) : 0.5f;
        }

        private static float Gamma(float shape, ref Unity.Mathematics.Random random)
        {
            var d = shape - 1f / 3f;
            var c = 1f / math.sqrt(9f * d);
            while (true)
            {
                float x, v;
                do
                {
                    // Box–Muller normal
                    var u1 = math.max(1e-7f, random.NextFloat());
                    var u2 = random.NextFloat();
                    x = math.sqrt(-2f * math.log(u1)) * math.cos(2f * math.PI * u2);
                    v = 1f + c * x;
                }
                while (v <= 0f);

                v = v * v * v;
                var u = math.max(1e-7f, random.NextFloat());
                if (math.log(u) < 0.5f * x * x + d - d * v + d * math.log(v))
                {
                    return d * v;
                }
            }
        }
    }

    /// <summary>
    /// Groups stuck visitors by place (design §4): one Urgent notification per place when the first visitor there gets
    /// stuck, its count kept in the message, and the place re-armed once nobody is stuck there.
    /// </summary>
    public sealed class StuckMonitor
    {
        public sealed class Place
        {
            public int Count;
            public Notification Notification;
        }

        private readonly SortedDictionary<long, Place> _places = new SortedDictionary<long, Place>();

        /// <summary>Places (stable node keys, <see cref="VisitorSystem.KeyOf"/>) with stuck visitors.</summary>
        public IReadOnlyDictionary<long, Place> Places => _places;

        public static string Title(string place) => "Visitors are stuck at " + place;

        public static string Message(int count, string place) =>
            (count == 1 ? "1 visitor is" : count + " visitors are") + " stuck at " + place
            + ": there is no lift, slope or walk they can take. Build a lift or a slope from there.";

        /// <summary>A visitor got stuck at <paramref name="node"/>; returns a notification to raise for a newly stuck place.</summary>
        public Notification Add(long node, string name, float2 location, double gameTime, Func<long> nextId)
        {
            if (!_places.TryGetValue(node, out var place))
            {
                _places[node] = place = new Place();
            }

            place.Count++;
            if (place.Notification == null)
            {
                place.Notification = new Notification(nextId(), NotificationSeverity.Urgent, Title(name), Message(place.Count, name), gameTime, location);
                return place.Notification;
            }

            place.Notification.Retext(Message(place.Count, name));
            return null;
        }

        /// <summary>A visitor at <paramref name="node"/> is no longer stuck; the place re-arms at 0.</summary>
        public void Remove(long node, string name)
        {
            if (!_places.TryGetValue(node, out var place))
            {
                return;
            }

            place.Count--;
            if (place.Count <= 0)
            {
                _places.Remove(node);
            }
            else
            {
                place.Notification?.Retext(Message(place.Count, name));
            }
        }

        /// <summary>Puts a saved place back (its notification is not restored: the HUD feed starts empty after a load).</summary>
        internal void Restore(long key, int count) => _places[key] = new Place { Count = count };

        internal void Clear() => _places.Clear();
    }
}
